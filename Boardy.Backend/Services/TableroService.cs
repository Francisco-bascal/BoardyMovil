using Boardy.Backend.Autorizacion;
using Boardy.Backend.Comun;
using Boardy.Backend.Data;
using Boardy.Backend.DTOs;
using Boardy.Backend.Models;
using Microsoft.EntityFrameworkCore;

namespace Boardy.Backend.Services
{
    /// <summary>
    /// Lógica de negocio de los tableros. Los permisos (quién puede llamar a cada método) ya los validó
    /// el controlador con las políticas; acá se validan las reglas de negocio.
    ///
    /// Reglas que aplica:
    ///   - Propietario inicial: quien crea el tablero queda como miembro con rol Propietario.
    ///   - Estados base: todo tablero nace con Pendiente, En progreso y Finalizada.
    ///   - Esquema Kanban: arranca con una lista por estado base; el esquema no cambia después.
    ///   - Eliminación: borra listas, tareas, estados, miembros, etiquetas, invitaciones y auditoría.
    ///   - Transferencia: solo el propietario, solo a un miembro con rol Administrador; el anterior
    ///     propietario pasa a Administrador (el tablero nunca queda sin dueño).
    ///   - Toda acción queda registrada en la auditoría del tablero.
    /// </summary>
    public class TableroService : ITableroService
    {
        private readonly AppDbContext _context;
        private readonly IAuditoriaService _auditoria;

        public TableroService(AppDbContext context, IAuditoriaService auditoria)
        {
            _context = context;
            _auditoria = auditoria;
        }

        // Tableros de los que el usuario es miembro (con cualquier rol), por nombre. Pantalla "Mis tableros".
        public async Task<IReadOnlyList<TableroDto>> ListarDelUsuarioAsync(string usuarioId, CancellationToken cancellationToken = default)
        {
            return await _context.Tableros
                .AsNoTracking()
                .Where(t => t.Miembros.Any(m => m.UsuarioId == usuarioId))
                .OrderBy(t => t.Nombre)
                .Select(t => new TableroDto
                {
                    TableroId = t.TableroId,
                    Nombre = t.Nombre,
                    Descripcion = t.Descripcion,
                    FechaCreacion = t.FechaCreacion,
                    EsKanban = t.EsKanban == true
                })
                .ToListAsync(cancellationToken);
        }

        // Detalle del tablero con el rol del usuario que lo consulta (la app lo usa para mostrar u ocultar acciones).
        public async Task<ResultadoOperacion<TableroDetalleDto>> ObtenerDetalleAsync(int tableroId, string usuarioId, CancellationToken cancellationToken = default)
        {
            var tablero = await _context.Tableros
                .AsNoTracking()
                .Where(t => t.TableroId == tableroId)
                .Select(t => new TableroDetalleDto
                {
                    TableroId = t.TableroId,
                    Nombre = t.Nombre,
                    Descripcion = t.Descripcion,
                    PropietarioNombre = t.Propietario.Nombre + " " + t.Propietario.Apellido,
                    EsPropietario = t.PropietarioId == usuarioId,
                    EsKanban = t.EsKanban == true,
                    RolUsuario = t.Miembros
                        .Where(m => m.UsuarioId == usuarioId)
                        .SelectMany(m => m.Roles)
                        .Select(r => r.RolMiembro.Nombre)
                        .FirstOrDefault() ?? string.Empty
                })
                .FirstOrDefaultAsync(cancellationToken);

            return tablero is null
                ? ResultadoOperacion<TableroDetalleDto>.NoExiste("El tablero no existe.")
                : ResultadoOperacion<TableroDetalleDto>.Exitoso(tablero);
        }

        // Crea el tablero completo en una transacción: tablero + estados base + listas (si es Kanban)
        // + el creador como Propietario + el registro de auditoría.
        public async Task<ResultadoOperacion<TableroDto>> CrearAsync(CrearTableroDto dto, string usuarioId, CancellationToken cancellationToken = default)
        {
            var rolPropietarioId = await _context.RolMiembros
                .Where(r => r.Nombre == RolesTablero.Propietario)
                .Select(r => (int?)r.RolMiembroId)
                .FirstOrDefaultAsync(cancellationToken);

            // Regla de propietario inicial: quien crea el tablero es su Propietario, y el rol debe existir.
            if (rolPropietarioId is null)
            {
                return ResultadoOperacion<TableroDto>.Fallo("No está configurado el rol Propietario.");
            }

            var ahora = DateTime.UtcNow;
            var tablero = new Tablero
            {
                Nombre = dto.Nombre.Trim(),
                Descripcion = dto.Descripcion.Trim(),
                PropietarioId = usuarioId,
                EsKanban = dto.EsKanban
            };

            // Regla de estados base: todo tablero nace con Pendiente, En progreso y Finalizada.
            var estadosBase = EstadoTareaService.CrearEstadosBase();
            estadosBase.ForEach(tablero.Estados.Add);

            if (dto.EsKanban)
            {
                // Regla de esquema Kanban: arranca con una lista por cada estado base.
                var orden = 1;
                foreach (var estado in estadosBase)
                {
                    tablero.ListasTarea.Add(new ListaTarea { Nombre = estado.Nombre, Orden = orden++, EstadoTarea = estado });
                }
            }

            tablero.Miembros.Add(new TableroMiembro
            {
                UsuarioId = usuarioId,
                FechaAsignacion = ahora,
                Roles = new List<MiembrosPorRol>
                {
                    new() { RolMiembroId = rolPropietarioId.Value, FechaAsignacion = ahora }
                }
            });

            // Hacen falta dos SaveChanges (la auditoría necesita el TableroId, que la base asigna al guardar),
            // así que se envuelven en una transacción: si el segundo falla, no queda un tablero sin auditar.
            await using var transaccion = await _context.Database.BeginTransactionAsync(cancellationToken);
            _context.Tableros.Add(tablero);
            await _context.SaveChangesAsync(cancellationToken);

            _auditoria.Registrar(tablero.TableroId, $"Creó el tablero \"{tablero.Nombre}\".");
            await _context.SaveChangesAsync(cancellationToken);
            await transaccion.CommitAsync(cancellationToken);

            return ResultadoOperacion<TableroDto>.Exitoso(Mapear(tablero), "Tablero creado correctamente.");
        }

        // Edita nombre y descripción. El esquema (Kanban/libre) no se modifica.
        public async Task<ResultadoOperacion<TableroDto>> ActualizarAsync(int tableroId, ActualizarTableroDto dto, CancellationToken cancellationToken = default)
        {
            var tablero = await _context.Tableros.FirstOrDefaultAsync(t => t.TableroId == tableroId, cancellationToken);

            if (tablero is null)
            {
                return ResultadoOperacion<TableroDto>.NoExiste("El tablero no existe.");
            }

            tablero.Nombre = dto.Nombre.Trim();
            tablero.Descripcion = dto.Descripcion.Trim();
            _auditoria.Registrar(tableroId, $"Editó el tablero \"{tablero.Nombre}\".");
            await _context.SaveChangesAsync(cancellationToken);

            return ResultadoOperacion<TableroDto>.Exitoso(Mapear(tablero), "Tablero actualizado correctamente.");
        }

        // Elimina el tablero y todo su contenido, dentro de una transacción (todo o nada).
        public async Task<ResultadoOperacion> EliminarAsync(int tableroId, CancellationToken cancellationToken = default)
        {
            var tablero = await _context.Tableros.FirstOrDefaultAsync(t => t.TableroId == tableroId, cancellationToken);

            if (tablero is null)
            {
                return ResultadoOperacion.NoExiste("El tablero no existe.");
            }

            // Orden obligatorio por las FK: primero las listas (y en cascada sus tareas, comentarios, asignaciones
            // y etiquetas puestas), después los estados que esas tareas usaban (Estado → Tablero es NoAction) y
            // por último el tablero; miembros, etiquetas, invitaciones y auditoría caen en cascada con él.
            // ExecuteDeleteAsync borra directo en la base, sin cargar los registros en memoria.
            await using var transaccion = await _context.Database.BeginTransactionAsync(cancellationToken);
            await _context.ListaTareas.Where(l => l.TableroId == tableroId).ExecuteDeleteAsync(cancellationToken);
            await _context.EstadoTareas.Where(e => e.TableroId == tableroId).ExecuteDeleteAsync(cancellationToken);
            _context.Tableros.Remove(tablero);
            await _context.SaveChangesAsync(cancellationToken);
            await transaccion.CommitAsync(cancellationToken);

            return ResultadoOperacion.Exitoso("Tablero eliminado correctamente.");
        }

        // Cede la propiedad del tablero a otro miembro. Ver reglas en el resumen de la clase.
        public async Task<ResultadoOperacion> TransferirPropiedadAsync(int tableroId, int tableroMiembroDestinoId, string usuarioActualId, CancellationToken cancellationToken = default)
        {
            var tablero = await _context.Tableros.FirstOrDefaultAsync(t => t.TableroId == tableroId, cancellationToken);

            if (tablero is null)
            {
                return ResultadoOperacion.NoExiste("El tablero no existe.");
            }

            // Regla de transferencia: solo el propietario puede ceder la propiedad.
            if (tablero.PropietarioId != usuarioActualId)
            {
                return ResultadoOperacion.Prohibido("Solo el propietario puede transferir la propiedad del tablero.");
            }

            var destino = await _context.TableroMiembros
                .Include(m => m.Roles).ThenInclude(r => r.RolMiembro)
                .FirstOrDefaultAsync(m => m.TableroMiembroId == tableroMiembroDestinoId && m.TableroId == tableroId, cancellationToken);

            // Regla de destino miembro: debe pertenecer al tablero.
            if (destino is null)
            {
                return ResultadoOperacion.NoExiste("El miembro no pertenece al tablero.");
            }

            // Regla de destino distinto: no se transfiere a quien ya es el propietario.
            if (destino.UsuarioId == tablero.PropietarioId)
            {
                return ResultadoOperacion.Fallo("Ese usuario ya es el propietario del tablero.");
            }

            // Regla de destino Administrador: solo se transfiere a un miembro con ese rol.
            if (!destino.Roles.Any(r => r.RolMiembro.Nombre == RolesTablero.Administrador))
            {
                return ResultadoOperacion.Fallo("Solo se puede transferir la propiedad a un miembro con el rol Administrador.");
            }

            var rolPropietario = await _context.RolMiembros.FirstOrDefaultAsync(r => r.Nombre == RolesTablero.Propietario, cancellationToken);
            var rolAdministrador = await _context.RolMiembros.FirstOrDefaultAsync(r => r.Nombre == RolesTablero.Administrador, cancellationToken);

            if (rolPropietario is null || rolAdministrador is null)
            {
                return ResultadoOperacion.Fallo("No están configurados los roles Propietario y Administrador.");
            }

            var actual = await _context.TableroMiembros
                .Include(m => m.Roles)
                .FirstAsync(m => m.TableroId == tableroId && m.UsuarioId == usuarioActualId, cancellationToken);

            var ahora = DateTime.UtcNow;

            // Cada miembro tiene un único rol. Todo se persiste en un único SaveChanges, de modo que
            // nunca queda un tablero sin propietario: el nuevo propietario pasa a Propietario y el
            // anterior a Administrador.
            tablero.PropietarioId = destino.UsuarioId;

            _context.MiembrosPorRol.RemoveRange(destino.Roles);
            destino.Roles.Add(new MiembrosPorRol { RolMiembroId = rolPropietario.RolMiembroId, FechaAsignacion = ahora });

            _context.MiembrosPorRol.RemoveRange(actual.Roles);
            actual.Roles.Add(new MiembrosPorRol { RolMiembroId = rolAdministrador.RolMiembroId, FechaAsignacion = ahora });

            var nombreDestino = await _context.Users.Where(u => u.Id == destino.UsuarioId).Select(u => u.Nombre + " " + u.Apellido).FirstAsync(cancellationToken);
            _auditoria.Registrar(tableroId, $"Transfirió la propiedad del tablero a {nombreDestino}.");
            await _context.SaveChangesAsync(cancellationToken);

            return ResultadoOperacion.Exitoso("La propiedad del tablero fue transferida. Ahora tenés el rol Administrador.");
        }

        // Entidad → DTO de respuesta.
        private static TableroDto Mapear(Tablero tablero) => new()
        {
            TableroId = tablero.TableroId,
            Nombre = tablero.Nombre,
            Descripcion = tablero.Descripcion,
            FechaCreacion = tablero.FechaCreacion,
            EsKanban = tablero.EsKanban == true
        };
    }
}
