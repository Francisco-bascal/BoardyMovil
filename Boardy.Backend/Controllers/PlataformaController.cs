using Boardy.Backend.Autorizacion;
using Boardy.Backend.Comun;
using Boardy.Backend.DTOs;
using Boardy.Backend.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Boardy.Backend.Controllers
{
    /// <summary>
    /// Herramientas del administrador global de la plataforma (log de errores).
    /// Cada endpoint: valida el permiso (ValidarAccesoAsync), llama al servicio y traduce el resultado (Responder).
    /// </summary>
    [Route("api/plataforma")]
    [Authorize(Roles = RolesGlobales.Administrador)]
    public class PlataformaController : ControladorApiBase
    {
        private readonly IRegistroErrorService _registroErrorService;

        public PlataformaController(IRegistroErrorService registroErrorService, IAuthorizationService autorizacion)
            : base(autorizacion)
        {
            _registroErrorService = registroErrorService;
        }

        // GET api/plataforma/errores
        // Log de errores del sistema, paginado.
        // Permiso: administrador global de la plataforma.
        [HttpGet("errores")]
        public async Task<ActionResult<Pagina<RegistroErrorDto>>> ListarErrores(int pagina = 1, CancellationToken cancellationToken = default) =>
            Ok(await _registroErrorService.ListarAsync(pagina, cancellationToken));
    }
}
