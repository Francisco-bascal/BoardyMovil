using Boardy.Backend.Autorizacion;
using Boardy.Backend.Comun;
using Boardy.Backend.Data;
using Boardy.Backend.DTOs;
using Boardy.Backend.Models;
using Microsoft.EntityFrameworkCore;

namespace Boardy.Backend.Services
{
    /// <summary>
    /// Lógica de negocio de las invitaciones a tableros.
    ///
    /// Reglas que aplica:
    ///   - Solo se invita a un usuario existente y activo, que no sea ya miembro.
    ///   - Una sola invitación pendiente por usuario y tablero (también la garantiza un índice único filtrado).
    ///   - Solo se responde (aceptar/rechazar) o cancela una invitación que sigue Pendiente.
    ///   - Solo el invitado puede aceptarla o rechazarla.
    ///   - Quien acepta entra al tablero con el rol Lector; luego un administrador puede cambiárselo.
    ///   - Toda acción queda registrada en la auditoría del tablero.
    /// </summary>
    public class InvitacionService : IInvitacionService
    {
        private readonly AppDbContext _context;
        private readonly IAuditoriaService _auditoria;

        public InvitacionService(AppDbContext context, IAuditoriaService auditoria)
        {
            _context = context;
            _auditoria = auditoria;
        }

        // Invitaciones pendientes del usuario (pantalla Invitaciones), de la más nueva a la más vieja.
        public async Task<IReadOnlyList<InvitacionTableroDto>> ListarRecibidasAsync(string usuarioId, CancellationToken cancellationToken = default)
        {
            return await Consultar()
                .Where(i => i.UsuarioInvitadoId == usuarioId && i.Estado == EstadoInvitacion.Pendiente)
                .OrderByDescending(i => i.FechaInvitacion)
                .Select(Proyectar())
                .ToListAsync(cancellationToken);
        }

        // Invitaciones enviadas desde el tablero (todas, con su estado).
        public async Task<IReadOnlyList<InvitacionTableroDto>> ListarDelTableroAsync(int tableroId, CancellationToken cancellationToken = default)
        {
            return await Consultar()
                .Where(i => i.TableroId == tableroId)
                .OrderByDescending(i => i.FechaInvitacion)
                .Select(Proyectar())
                .ToListAsync(cancellationToken);
        }

        // Tablero al que pertenece la invitación: el controlador lo usa para evaluar el permiso. null si no existe.
        public async Task<int?> ObtenerTableroIdAsync(int invitacionTableroId, CancellationToken cancellationToken = default)
        {
            return await _context.InvitacionTableros
                .AsNoTracking()
                .Where(i => i.InvitacionTableroId == invitacionTableroId)
                .Select(i => (int?)i.TableroId)
                .FirstOrDefaultAsync(cancellationToken);
        }

        // Invita a un usuario por correo.
        public async Task<ResultadoOperacion<InvitacionTableroDto>> CrearAsync(int tableroId, CrearInvitacionDto dto, string usuarioInvitadorId, CancellationToken cancellationToken = default)
        {
            if (!await _context.Tableros.AnyAsync(t => t.TableroId == tableroId, cancellationToken))
            {
                return ResultadoOperacion<InvitacionTableroDto>.NoExiste("El tablero no existe.");
            }

            var email = dto.Email.Trim().ToUpperInvariant();

            var usuarioInvitadoId = await _context.Users
                .Where(u => u.NormalizedEmail == email && u.Estado)
                .Select(u => u.Id)
                .FirstOrDefaultAsync(cancellationToken);

            // Regla de usuario activo: solo se invita a un usuario existente y activo.
            if (usuarioInvitadoId is null)
            {
                return ResultadoOperacion<InvitacionTableroDto>.Fallo(nameof(dto.Email), "No existe un usuario activo con ese email.");
            }

            // Regla de no miembro: no se invita a quien ya pertenece al tablero.
            if (await _context.TableroMiembros.AnyAsync(m => m.TableroId == tableroId && m.UsuarioId == usuarioInvitadoId, cancellationToken))
            {
                return ResultadoOperacion<InvitacionTableroDto>.Fallo(nameof(dto.Email), "El usuario ya es miembro del tablero.");
            }

            // Regla de invitación única: no puede tener otra pendiente en el tablero.
            if (await _context.InvitacionTableros.AnyAsync(i =>
                    i.TableroId == tableroId && i.UsuarioInvitadoId == usuarioInvitadoId && i.Estado == EstadoInvitacion.Pendiente, cancellationToken))
            {
                return ResultadoOperacion<InvitacionTableroDto>.Fallo(nameof(dto.Email), "El usuario ya tiene una invitación pendiente para este tablero.");
            }

            var invitacion = new InvitacionTablero
            {
                TableroId = tableroId,
                UsuarioInvitadoId = usuarioInvitadoId,
                UsuarioInvitadorId = usuarioInvitadorId,
                Mensaje = dto.Mensaje.Trim(),
                Estado = EstadoInvitacion.Pendiente,
                FechaInvitacion = DateTime.UtcNow
            };

            _context.InvitacionTableros.Add(invitacion);
            _auditoria.Registrar(tableroId, $"Invitó a {dto.Email} al tablero.");
            await _context.SaveChangesAsync(cancellationToken);

            var resultado = await Consultar()
                .Where(i => i.InvitacionTableroId == invitacion.InvitacionTableroId)
                .Select(Proyectar())
                .FirstAsync(cancellationToken);

            return ResultadoOperacion<InvitacionTableroDto>.Exitoso(resultado, "Invitación enviada correctamente.");
        }

        // El invitado acepta: pasa a ser miembro Lector del tablero.
        public async Task<ResultadoOperacion> AceptarAsync(int invitacionTableroId, string usuarioId, CancellationToken cancellationToken = default)
        {
            // Regla de destinatario: se busca la invitación filtrando también por el invitado, así nadie
            // puede responder una invitación ajena (para otro usuario, "no existe").
            var invitacion = await _context.InvitacionTableros
                .FirstOrDefaultAsync(i => i.InvitacionTableroId == invitacionTableroId && i.UsuarioInvitadoId == usuarioId, cancellationToken);

            var error = ValidarPendiente(invitacion);
            if (error is not null)
            {
                return error;
            }

            var rolLectorId = await _context.RolMiembros
                .Where(r => r.Nombre == RolesTablero.Lector)
                .Select(r => (int?)r.RolMiembroId)
                .FirstOrDefaultAsync(cancellationToken);

            // Regla de rol inicial: quien acepta entra como Lector, y ese rol debe existir.
            if (rolLectorId is null)
            {
                return ResultadoOperacion.Fallo("No está configurado el rol Lector.");
            }

            // Regla de no duplicación: si mientras tanto lo agregaron como miembro, no se lo agrega otra vez.
            if (await _context.TableroMiembros.AnyAsync(m => m.TableroId == invitacion!.TableroId && m.UsuarioId == usuarioId, cancellationToken))
            {
                return ResultadoOperacion.Fallo("Ya sos miembro de este tablero.");
            }

            var ahora = DateTime.UtcNow;

            // El alta como miembro y el cambio de estado de la invitación se guardan juntos (un único SaveChanges):
            // no puede quedar aceptada sin miembro, ni miembro con la invitación pendiente.
            invitacion!.Estado = EstadoInvitacion.Aceptada;
            _context.TableroMiembros.Add(new TableroMiembro
            {
                TableroId = invitacion.TableroId,
                UsuarioId = usuarioId,
                FechaAsignacion = ahora,
                Roles = new List<MiembrosPorRol>
                {
                    new() { RolMiembroId = rolLectorId.Value, FechaAsignacion = ahora }
                }
            });

            _auditoria.Registrar(invitacion.TableroId, "Aceptó la invitación al tablero.");
            await _context.SaveChangesAsync(cancellationToken);

            return ResultadoOperacion.Exitoso("Invitación aceptada correctamente.");
        }

        // El invitado rechaza la invitación.
        public async Task<ResultadoOperacion> RechazarAsync(int invitacionTableroId, string usuarioId, CancellationToken cancellationToken = default)
        {
            var invitacion = await _context.InvitacionTableros
                .FirstOrDefaultAsync(i => i.InvitacionTableroId == invitacionTableroId && i.UsuarioInvitadoId == usuarioId, cancellationToken);

            var error = ValidarPendiente(invitacion);
            if (error is not null)
            {
                return error;
            }

            invitacion!.Estado = EstadoInvitacion.Rechazada;
            _auditoria.Registrar(invitacion.TableroId, "Rechazó la invitación al tablero.");
            await _context.SaveChangesAsync(cancellationToken);

            return ResultadoOperacion.Exitoso("Invitación rechazada.");
        }

        // Quien administra el tablero cancela una invitación pendiente.
        public async Task<ResultadoOperacion> CancelarAsync(int invitacionTableroId, CancellationToken cancellationToken = default)
        {
            var invitacion = await _context.InvitacionTableros
                .FirstOrDefaultAsync(i => i.InvitacionTableroId == invitacionTableroId, cancellationToken);

            var error = ValidarPendiente(invitacion);
            if (error is not null)
            {
                return error;
            }

            invitacion!.Estado = EstadoInvitacion.Cancelada;
            _auditoria.Registrar(invitacion.TableroId, "Canceló una invitación al tablero.");
            await _context.SaveChangesAsync(cancellationToken);

            return ResultadoOperacion.Exitoso("Invitación cancelada.");
        }

        // Regla de invitación pendiente: solo se responde o cancela si sigue pendiente.
        private static ResultadoOperacion? ValidarPendiente(InvitacionTablero? invitacion)
        {
            if (invitacion is null)
            {
                return ResultadoOperacion.NoExiste("La invitación no existe.");
            }

            return invitacion.Estado == EstadoInvitacion.Pendiente
                ? null
                : ResultadoOperacion.Fallo("La invitación ya no está pendiente.");
        }

        // Consulta base de invitaciones, sin seguimiento de cambios (solo lectura).
        private IQueryable<InvitacionTablero> Consultar() => _context.InvitacionTableros.AsNoTracking();

        // Proyección InvitacionTablero → DTO con los nombres resueltos.
        private static System.Linq.Expressions.Expression<Func<InvitacionTablero, InvitacionTableroDto>> Proyectar() =>
            i => new InvitacionTableroDto
            {
                InvitacionTableroId = i.InvitacionTableroId,
                TableroId = i.TableroId,
                TableroNombre = i.Tablero.Nombre,
                UsuarioInvitadorNombre = i.UsuarioInvitador.Nombre + " " + i.UsuarioInvitador.Apellido,
                UsuarioInvitadoNombre = i.UsuarioInvitado.Nombre + " " + i.UsuarioInvitado.Apellido,
                Mensaje = i.Mensaje,
                Estado = i.Estado,
                FechaInvitacion = i.FechaInvitacion
            };
    }
}
