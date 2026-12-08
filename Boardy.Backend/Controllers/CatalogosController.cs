using Boardy.Backend.DTOs;
using Boardy.Backend.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Boardy.Backend.Controllers
{
    /// <summary>
    /// Catálogo de roles de tablero: fijo y de solo lectura.
    /// Cada endpoint: valida el permiso (ValidarAccesoAsync), llama al servicio y traduce el resultado (Responder).
    /// </summary>
    [Route("api/catalogos")]
    public class CatalogosController : ControladorApiBase
    {
        private readonly IRolMiembroService _rolMiembroService;

        public CatalogosController(IRolMiembroService rolMiembroService, IAuthorizationService autorizacion)
            : base(autorizacion)
        {
            _rolMiembroService = rolMiembroService;
        }

        // GET api/catalogos/roles-miembro
        // Roles de tablero disponibles (para elegir el rol de un miembro).
        // Permiso: cualquier usuario autenticado.
        [HttpGet("roles-miembro")]
        public async Task<ActionResult<IReadOnlyList<RolMiembroDto>>> ListarRoles(CancellationToken cancellationToken) =>
            Ok(await _rolMiembroService.ListarAsync(cancellationToken));
    }
}
