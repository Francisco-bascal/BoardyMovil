using System.Security.Claims;
using Boardy.Backend.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

namespace Boardy.Backend.Autorizacion
{
    /// <summary>
    /// Evalúa las políticas de PoliticasTablero (VerTablero, ColaborarEnTablero, AdministrarTablero,
    /// GestionarTablero). El recurso que recibe es el TableroId.
    ///
    /// Cómo se usa: el controlador llama a IAuthorizationService.AuthorizeAsync(User, tableroId, politica)
    /// (a través de ControladorApiBase.ValidarAccesoAsync). ASP.NET busca el handler de ese requisito,
    /// este método consulta la base y, si corresponde, marca el requisito como cumplido.
    /// Si no lo marca, la autorización falla y el controlador responde 403 Forbidden.
    /// </summary>
    public class RolTableroHandler : AuthorizationHandler<RolTableroRequirement, int>
    {
        private readonly AppDbContext _contexto;

        public RolTableroHandler(AppDbContext contexto)
        {
            _contexto = contexto;
        }

        protected override async Task HandleRequirementAsync(
            AuthorizationHandlerContext contextoAutorizacion,
            RolTableroRequirement requisito,
            int tableroId)
        {
            // Usuario de la request, tomado del JWT (claim NameIdentifier = Id del usuario).
            var usuarioId = contextoAutorizacion.User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (usuarioId is null)
            {
                return;
            }

            // Una sola consulta: ¿este usuario es miembro de ESTE tablero con alguno de los roles permitidos?
            // Recorre MiembrosPorRol → TableroMiembro (tablero y usuario) → RolMiembro (nombre del rol).
            // Si el usuario no es miembro del tablero, no hay filas y el acceso se niega: ni siquiera un
            // administrador global ve tableros ajenos.
            var tieneRol = await _contexto.MiembrosPorRol.AnyAsync(m =>
                m.TableroMiembro.TableroId == tableroId
                && m.TableroMiembro.UsuarioId == usuarioId
                && requisito.RolesPermitidos.Contains(m.RolMiembro.Nombre));

            if (tieneRol)
            {
                contextoAutorizacion.Succeed(requisito);
            }
        }
    }
}
