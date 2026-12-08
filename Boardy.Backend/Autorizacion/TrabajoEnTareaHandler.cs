using System.Security.Claims;
using Boardy.Backend.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

namespace Boardy.Backend.Autorizacion
{
    /// <summary>
    /// Evalúa la política PoliticasTarea.TrabajarEnTarea. El recurso que recibe es el TareaId.
    /// Se usa para cambiar el estado de una tarea, moverla y ponerle o quitarle etiquetas.
    ///
    /// Regla:
    ///   - Propietario o Administrador del tablero de la tarea → siempre puede.
    ///   - Operario → solo si está asignado como responsable de esa tarea.
    ///   - Lector o no miembro → nunca (la request termina en 403).
    /// </summary>
    public class TrabajoEnTareaHandler : AuthorizationHandler<TrabajoEnTareaRequirement, int>
    {
        private readonly AppDbContext _contexto;

        public TrabajoEnTareaHandler(AppDbContext contexto)
        {
            _contexto = contexto;
        }

        protected override async Task HandleRequirementAsync(
            AuthorizationHandlerContext contextoAutorizacion,
            TrabajoEnTareaRequirement requisito,
            int tareaId)
        {
            // Usuario de la request, tomado del JWT.
            var usuarioId = contextoAutorizacion.User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (usuarioId is null)
            {
                return;
            }

            // Tablero al que pertenece la tarea (la tarea está en una lista, y la lista en un tablero).
            // Si la tarea no existe, no se autoriza.
            var tableroId = await _contexto.Tareas
                .Where(t => t.TareaId == tareaId)
                .Select(t => (int?)t.ListaTarea.TableroId)
                .FirstOrDefaultAsync();

            if (tableroId is null)
            {
                return;
            }

            // Rol del usuario en ese tablero (lista vacía si no es miembro).
            var roles = await _contexto.MiembrosPorRol
                .Where(m => m.TableroMiembro.TableroId == tableroId && m.TableroMiembro.UsuarioId == usuarioId)
                .Select(m => m.RolMiembro.Nombre)
                .ToListAsync();

            // Propietario y Administrador trabajan sobre cualquier tarea del tablero.
            if (roles.Contains(RolesTablero.Propietario) || roles.Contains(RolesTablero.Administrador))
            {
                contextoAutorizacion.Succeed(requisito);
                return;
            }

            // El Operario solo sobre las tareas en las que figura como responsable (tabla TareaMiembros).
            if (roles.Contains(RolesTablero.Operario)
                && await _contexto.TareaMiembros.AnyAsync(m => m.TareaId == tareaId && m.TableroMiembro.UsuarioId == usuarioId))
            {
                contextoAutorizacion.Succeed(requisito);
            }
        }
    }
}
