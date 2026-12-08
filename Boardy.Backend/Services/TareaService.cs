using System.Data;
using System.Linq.Expressions;
using Boardy.Backend.Comun;
using Boardy.Backend.Data;
using Boardy.Backend.DTOs;
using Boardy.Backend.Models;
using Microsoft.EntityFrameworkCore;

namespace Boardy.Backend.Services
{
    /// <summary>
    /// Lógica de negocio de las tareas.
    ///
    /// Reglas que aplica:
    ///   - El estado de una tarea tiene que ser del mismo tablero.
    ///   - Kanban: el estado de la tarea lo define su lista. Mover la tarea a otra lista le cambia el
    ///     estado, y cambiarle el estado la mueve a la lista de ese estado.
    ///   - Una tarea solo se mueve a listas del mismo tablero.
    ///   - Responsables: solo miembros del mismo tablero, sin repetir.
    ///   - El orden dentro de cada lista se renumera (1, 2, 3...) al crear, mover o borrar, dentro de una
    ///     transacción Serializable para que pedidos simultáneos no repitan posiciones.
    ///   - "Mis tareas": las asignadas al usuario que no están en estado Finalizada.
    ///   - Toda acción queda registrada en la auditoría del tablero.
    /// </summary>
    public class TareaService : ITareaService
    {
        private readonly AppDbContext _context;
        private readonly IAuditoriaService _auditoria;

        public TareaService(AppDbContext context, IAuditoriaService auditoria)
        {
            _context = context;
            _auditoria = auditoria;
        }

        // Todas las tareas del tablero, ordenadas por lista y por posición.
        public async Task<IReadOnlyList<TareaDto>> ListarPorTableroAsync(int tableroId, CancellationToken cancellationToken = default)
        {
            return await _context.Tareas
                .AsNoTracking()
                .Where(t => t.ListaTarea.TableroId == tableroId)
                .OrderBy(t => t.ListaTarea.Orden)
                .ThenBy(t => t.Orden)
                .Select(Proyectar())
                .ToListAsync(cancellationToken);
        }

        // "Mis tareas": tareas asignadas al usuario, sin finalizar, de todos sus tableros.
        // Orden: por tablero y por vencimiento (las que no tienen fecha, al final).
        public async Task<IReadOnlyList<TareaDto>> ListarAsignadasAsync(string usuarioId, CancellationToken cancellationToken = default)
        {
            return await _context.Tareas
                .AsNoTracking()
                .Where(t => t.MiembrosAsignados.Any(m => m.TableroMiembro.UsuarioId == usuarioId)
                    && t.EstadoTarea.Nombre != EstadosTareaSistema.Finalizada)
                .OrderBy(t => t.ListaTarea.Tablero.Nombre)
                .ThenBy(t => t.FechaVencimiento == null)
                .ThenBy(t => t.FechaVencimiento)
                .Select(Proyectar())
                .ToListAsync(cancellationToken);
        }

        // Una tarea con sus etiquetas y responsables.
        public async Task<ResultadoOperacion<TareaDto>> ObtenerAsync(int tareaId, CancellationToken cancellationToken = default)
        {
            var tarea = await ConsultarDto(tareaId, cancellationToken);

            return tarea is null
                ? ResultadoOperacion<TareaDto>.NoExiste("La tarea no existe.")
                : ResultadoOperacion<TareaDto>.Exitoso(tarea);
        }

        // Tablero al que pertenece la tarea: el controlador lo usa para evaluar el permiso. null si no existe.
        public async Task<int?> ObtenerTableroIdAsync(int tareaId, CancellationToken cancellationToken = default)
        {
            return await _context.Tareas
                .AsNoTracking()
                .Where(t => t.TareaId == tareaId)
                .Select(t => (int?)t.ListaTarea.TableroId)
                .FirstOrDefaultAsync(cancellationToken);
        }

        // Crea la tarea al final de la lista.
        public async Task<ResultadoOperacion<TareaDto>> CrearAsync(int listaTareaId, CrearTareaDto dto, CancellationToken cancellationToken = default)
        {
            var lista = await _context.ListaTareas
                .Where(l => l.ListaTareaId == listaTareaId)
                .Select(l => new { l.EstadoTareaId, l.TableroId })
                .FirstOrDefaultAsync(cancellationToken);

            if (lista is null)
            {
                return ResultadoOperacion<TareaDto>.NoExiste("La lista no existe.");
            }

            // Regla de estado Kanban: si la lista tiene estado, la tarea toma el de la lista y se ignora el del formulario.
            var estadoTareaId = lista.EstadoTareaId ?? dto.EstadoTareaId;

            // Regla de estado existente: el estado de la tarea debe pertenecer al mismo tablero.
            if (!await _context.EstadoTareas.AnyAsync(e => e.EstadoTareaId == estadoTareaId && e.TableroId == lista.TableroId, cancellationToken))
            {
                return ResultadoOperacion<TareaDto>.Fallo(nameof(dto.EstadoTareaId), "El estado seleccionado no existe en el tablero.");
            }

            // Serializable: el cálculo y la renumeración del orden no se pisan con otro pedido simultáneo.
            await using var transaccion = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
            var ultimoOrden = await _context.Tareas
                .Where(t => t.ListaTareaId == listaTareaId)
                .MaxAsync(t => (int?)t.Orden, cancellationToken) ?? 0;

            var tarea = new Tarea
            {
                ListaTareaId = listaTareaId,
                Titulo = dto.Titulo.Trim(),
                Descripcion = dto.Descripcion.Trim(),
                FechaVencimiento = dto.FechaVencimiento,
                Prioridad = dto.Prioridad,
                EstadoTareaId = estadoTareaId,
                Orden = ultimoOrden + 1
            };

            _context.Tareas.Add(tarea);
            _auditoria.Registrar(lista.TableroId, $"Creó la tarea \"{tarea.Titulo}\".");
            await _context.SaveChangesAsync(cancellationToken);
            await transaccion.CommitAsync(cancellationToken);

            return ResultadoOperacion<TareaDto>.Exitoso((await ConsultarDto(tarea.TareaId, cancellationToken))!, "Tarea creada correctamente.");
        }

        // Edita título, descripción, vencimiento, prioridad y estado.
        public async Task<ResultadoOperacion<TareaDto>> ActualizarAsync(int tareaId, ActualizarTareaDto dto, CancellationToken cancellationToken = default)
        {
            var tarea = await _context.Tareas
                .Include(t => t.ListaTarea)
                .FirstOrDefaultAsync(t => t.TareaId == tareaId, cancellationToken);

            if (tarea is null)
            {
                return ResultadoOperacion<TareaDto>.NoExiste("La tarea no existe.");
            }

            // Regla de estado Kanban: si la lista tiene estado, manda la lista y no el formulario.
            var estadoTareaId = tarea.ListaTarea.EstadoTareaId ?? dto.EstadoTareaId;

            // Regla de estado existente: el estado de la tarea debe pertenecer al mismo tablero.
            if (!await _context.EstadoTareas.AnyAsync(e => e.EstadoTareaId == estadoTareaId && e.TableroId == tarea.ListaTarea.TableroId, cancellationToken))
            {
                return ResultadoOperacion<TareaDto>.Fallo(nameof(dto.EstadoTareaId), "El estado seleccionado no existe en el tablero.");
            }

            tarea.Titulo = dto.Titulo.Trim();
            tarea.Descripcion = dto.Descripcion.Trim();
            tarea.FechaVencimiento = dto.FechaVencimiento;
            tarea.Prioridad = dto.Prioridad;
            tarea.EstadoTareaId = estadoTareaId;
            _auditoria.Registrar(tarea.ListaTarea.TableroId, $"Editó la tarea \"{tarea.Titulo}\".");
            await _context.SaveChangesAsync(cancellationToken);

            return ResultadoOperacion<TareaDto>.Exitoso((await ConsultarDto(tareaId, cancellationToken))!, "Tarea actualizada correctamente.");
        }

        // Mueve la tarea a otra lista (o a otra posición) y renumera las listas de origen y destino.
        public async Task<ResultadoOperacion<TareaDto>> MoverAsync(int tareaId, MoverTareaDto dto, CancellationToken cancellationToken = default)
        {
            var tarea = await _context.Tareas
                .Include(t => t.ListaTarea)
                .FirstOrDefaultAsync(t => t.TareaId == tareaId, cancellationToken);

            if (tarea is null)
            {
                return ResultadoOperacion<TareaDto>.NoExiste("La tarea no existe.");
            }

            var listaDestino = await _context.ListaTareas
                .AsNoTracking()
                .FirstOrDefaultAsync(l => l.ListaTareaId == dto.ListaTareaId, cancellationToken);

            if (listaDestino is null)
            {
                return ResultadoOperacion<TareaDto>.NoExiste("La lista de destino no existe.");
            }

            // Regla de mismo tablero: una tarea no se mueve a una lista de otro tablero.
            if (listaDestino.TableroId != tarea.ListaTarea.TableroId)
            {
                return ResultadoOperacion<TareaDto>.Fallo(nameof(dto.ListaTareaId), "La lista de destino pertenece a otro tablero.");
            }

            // Serializable: el cálculo y la renumeración del orden no se pisan con otro pedido simultáneo.
            await using var transaccion = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
            var listaOrigenId = tarea.ListaTareaId;

            var tareasDestino = await _context.Tareas
                .Where(t => t.ListaTareaId == dto.ListaTareaId && t.TareaId != tareaId)
                .OrderBy(t => t.Orden)
                .ToListAsync(cancellationToken);

            var posicion = Math.Min(dto.NuevoOrden ?? tareasDestino.Count + 1, tareasDestino.Count + 1);
            tareasDestino.Insert(posicion - 1, tarea);
            tarea.ListaTareaId = dto.ListaTareaId;
            // Regla de sincronización Kanban: mover a una lista con estado cambia el estado de la tarea.
            tarea.EstadoTareaId = listaDestino.EstadoTareaId ?? tarea.EstadoTareaId;
            Renumerar(tareasDestino);

            if (listaOrigenId != dto.ListaTareaId)
            {
                var tareasOrigen = await _context.Tareas
                    .Where(t => t.ListaTareaId == listaOrigenId && t.TareaId != tareaId)
                    .OrderBy(t => t.Orden)
                    .ToListAsync(cancellationToken);

                Renumerar(tareasOrigen);
            }

            _auditoria.Registrar(listaDestino.TableroId, $"Movió la tarea \"{tarea.Titulo}\" a \"{listaDestino.Nombre}\".");
            await _context.SaveChangesAsync(cancellationToken);
            await transaccion.CommitAsync(cancellationToken);

            return ResultadoOperacion<TareaDto>.Exitoso((await ConsultarDto(tareaId, cancellationToken))!, "Tarea movida correctamente.");
        }

        // Cambia el estado de la tarea. En Kanban se resuelve moviéndola a la lista de ese estado.
        public async Task<ResultadoOperacion<TareaDto>> CambiarEstadoAsync(int tareaId, CambiarEstadoTareaDto dto, CancellationToken cancellationToken = default)
        {
            var tarea = await _context.Tareas
                .Include(t => t.ListaTarea)
                .FirstOrDefaultAsync(t => t.TareaId == tareaId, cancellationToken);

            if (tarea is null)
            {
                return ResultadoOperacion<TareaDto>.NoExiste("La tarea no existe.");
            }

            // Regla de sincronización Kanban: cambiar el estado es mover la tarea a la lista de ese estado
            // (si hay varias, a la primera). Si ninguna lista tiene ese estado, no se puede.
            if (tarea.ListaTarea.EstadoTareaId is not null)
            {
                var listaDestinoId = await _context.ListaTareas
                    .Where(l => l.TableroId == tarea.ListaTarea.TableroId && l.EstadoTareaId == dto.EstadoTareaId)
                    .OrderBy(l => l.Orden)
                    .Select(l => (int?)l.ListaTareaId)
                    .FirstOrDefaultAsync(cancellationToken);

                return listaDestinoId is null
                    ? ResultadoOperacion<TareaDto>.Fallo(nameof(dto.EstadoTareaId), "El tablero no tiene una lista con ese estado.")
                    : await MoverAsync(tareaId, new MoverTareaDto { ListaTareaId = listaDestinoId.Value }, cancellationToken);
            }

            // Regla de estado existente: el estado de la tarea debe pertenecer al mismo tablero.
            if (!await _context.EstadoTareas.AnyAsync(e => e.EstadoTareaId == dto.EstadoTareaId && e.TableroId == tarea.ListaTarea.TableroId, cancellationToken))
            {
                return ResultadoOperacion<TareaDto>.Fallo(nameof(dto.EstadoTareaId), "El estado seleccionado no existe en el tablero.");
            }

            tarea.EstadoTareaId = dto.EstadoTareaId;
            var nombreEstado = await _context.EstadoTareas.Where(e => e.EstadoTareaId == dto.EstadoTareaId).Select(e => e.Nombre).FirstAsync(cancellationToken);
            _auditoria.Registrar(tarea.ListaTarea.TableroId, $"Cambió el estado de la tarea \"{tarea.Titulo}\" a \"{nombreEstado}\".");
            await _context.SaveChangesAsync(cancellationToken);

            return ResultadoOperacion<TareaDto>.Exitoso((await ConsultarDto(tareaId, cancellationToken))!, "Estado actualizado correctamente.");
        }

        // Asigna un miembro del tablero como responsable de la tarea.
        public async Task<ResultadoOperacion<TareaDto>> AsignarMiembroAsync(int tareaId, int tableroMiembroId, CancellationToken cancellationToken = default)
        {
            var tableroId = await ObtenerTableroIdAsync(tareaId, cancellationToken);

            if (tableroId is null)
            {
                return ResultadoOperacion<TareaDto>.NoExiste("La tarea no existe.");
            }

            // Regla de encargado miembro: debe pertenecer al tablero de la tarea.
            if (!await _context.TableroMiembros.AnyAsync(m => m.TableroMiembroId == tableroMiembroId && m.TableroId == tableroId, cancellationToken))
            {
                return ResultadoOperacion<TareaDto>.Fallo("El miembro no pertenece al tablero de la tarea.");
            }

            // Regla de no duplicación: el miembro no puede estar ya asignado (también hay índice único).
            if (await _context.TareaMiembros.AnyAsync(m => m.TareaId == tareaId && m.TableroMiembroId == tableroMiembroId, cancellationToken))
            {
                return ResultadoOperacion<TareaDto>.Fallo("El miembro ya está asignado a la tarea.");
            }

            _context.TareaMiembros.Add(new TareaMiembro
            {
                TareaId = tareaId,
                TableroMiembroId = tableroMiembroId,
                FechaAsignacion = DateTime.UtcNow
            });
            var datos = await _context.TableroMiembros.Where(m => m.TableroMiembroId == tableroMiembroId).Select(m => new { Nombre = m.Usuario.Nombre + " " + m.Usuario.Apellido, Titulo = _context.Tareas.Where(t => t.TareaId == tareaId).Select(t => t.Titulo).First() }).FirstAsync(cancellationToken);
            _auditoria.Registrar(tableroId.Value, $"Asignó a {datos.Nombre} a la tarea \"{datos.Titulo}\".");
            await _context.SaveChangesAsync(cancellationToken);

            return ResultadoOperacion<TareaDto>.Exitoso((await ConsultarDto(tareaId, cancellationToken))!, "Miembro asignado correctamente.");
        }

        // Quita un responsable de la tarea.
        public async Task<ResultadoOperacion<TareaDto>> QuitarMiembroAsync(int tareaId, int tableroMiembroId, CancellationToken cancellationToken = default)
        {
            var asignacion = await _context.TareaMiembros
                .FirstOrDefaultAsync(m => m.TareaId == tareaId && m.TableroMiembroId == tableroMiembroId, cancellationToken);

            if (asignacion is null)
            {
                return ResultadoOperacion<TareaDto>.NoExiste("El miembro no está asignado a la tarea.");
            }

            _context.TareaMiembros.Remove(asignacion);
            var datos = await _context.TareaMiembros.Where(m => m.TareaMiembroId == asignacion.TareaMiembroId).Select(m => new { m.Tarea.ListaTarea.TableroId, m.Tarea.Titulo, Nombre = m.TableroMiembro.Usuario.Nombre + " " + m.TableroMiembro.Usuario.Apellido }).FirstAsync(cancellationToken);
            _auditoria.Registrar(datos.TableroId, $"Quitó a {datos.Nombre} de la tarea \"{datos.Titulo}\".");
            await _context.SaveChangesAsync(cancellationToken);

            return ResultadoOperacion<TareaDto>.Exitoso((await ConsultarDto(tareaId, cancellationToken))!, "Miembro quitado correctamente.");
        }

        // Elimina la tarea (y en cascada sus comentarios, responsables y etiquetas) y renumera su lista.
        public async Task<ResultadoOperacion> EliminarAsync(int tareaId, CancellationToken cancellationToken = default)
        {
            var tarea = await _context.Tareas.FirstOrDefaultAsync(t => t.TareaId == tareaId, cancellationToken);

            if (tarea is null)
            {
                return ResultadoOperacion.NoExiste("La tarea no existe.");
            }

            // Serializable: el cálculo y la renumeración del orden no se pisan con otro pedido simultáneo.
            await using var transaccion = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
            var listaTareaId = tarea.ListaTareaId;
            _context.Tareas.Remove(tarea);

            var restantes = await _context.Tareas
                .Where(t => t.ListaTareaId == listaTareaId && t.TareaId != tareaId)
                .OrderBy(t => t.Orden)
                .ToListAsync(cancellationToken);

            Renumerar(restantes);
            var tableroId = await ObtenerTableroIdAsync(tareaId, cancellationToken);
            _auditoria.Registrar(tableroId!.Value, $"Eliminó la tarea \"{tarea.Titulo}\".");
            await _context.SaveChangesAsync(cancellationToken);
            await transaccion.CommitAsync(cancellationToken);

            return ResultadoOperacion.Exitoso("Tarea eliminada correctamente.");
        }

        // Deja las posiciones consecutivas (1, 2, 3...) según el orden de la lista recibida.
        private static void Renumerar(IReadOnlyList<Tarea> tareas)
        {
            for (var i = 0; i < tareas.Count; i++)
            {
                tareas[i].Orden = i + 1;
            }
        }

        // Lee una tarea ya proyectada al DTO (sin seguimiento de cambios).
        private Task<TareaDto?> ConsultarDto(int tareaId, CancellationToken cancellationToken)
        {
            return _context.Tareas
                .AsNoTracking()
                .Where(t => t.TareaId == tareaId)
                .Select(Proyectar())
                .FirstOrDefaultAsync(cancellationToken);
        }

        // Proyección Tarea → TareaDto que EF Core traduce a un único SELECT con los joins necesarios.
        private static Expression<Func<Tarea, TareaDto>> Proyectar() =>
            t => new TareaDto
            {
                TareaId = t.TareaId,
                Titulo = t.Titulo,
                Descripcion = t.Descripcion,
                FechaCreacion = t.FechaCreacion,
                FechaVencimiento = t.FechaVencimiento,
                Prioridad = t.Prioridad,
                Orden = t.Orden,
                ListaTareaId = t.ListaTareaId,
                ListaNombre = t.ListaTarea.Nombre,
                TableroId = t.ListaTarea.TableroId,
                TableroNombre = t.ListaTarea.Tablero.Nombre,
                EstadoTareaId = t.EstadoTareaId,
                EstadoNombre = t.EstadoTarea.Nombre,
                Etiquetas = t.Etiquetas
                    .Select(te => new EtiquetaDto
                    {
                        EtiquetaId = te.EtiquetaId,
                        Nombre = te.Etiqueta.Nombre,
                        Descripcion = te.Etiqueta.Descripcion,
                        Color = te.Etiqueta.Color
                    })
                    .ToList(),
                Miembros = t.MiembrosAsignados
                    .Select(ma => new TableroMiembroDto
                    {
                        TableroMiembroId = ma.TableroMiembroId,
                        UsuarioId = ma.TableroMiembro.UsuarioId,
                        NombreCompleto = ma.TableroMiembro.Usuario.Nombre + " " + ma.TableroMiembro.Usuario.Apellido,
                        Email = ma.TableroMiembro.Usuario.Email ?? string.Empty,
                        EsPropietario = ma.TableroMiembro.Tablero.PropietarioId == ma.TableroMiembro.UsuarioId,
                        FotoPerfil = ma.TableroMiembro.Usuario.FotoPerfil
                    })
                    .ToList()
            };
    }
}
