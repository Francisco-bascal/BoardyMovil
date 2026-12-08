using Boardy.Backend.DTOs;
using Boardy.Backend.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Boardy.Backend.Controllers
{
    /// <summary>
    /// Registro e inicio de sesión. Son los únicos endpoints públicos ([AllowAnonymous]): todavía no hay token.
    /// Cada endpoint: valida el permiso (ValidarAccesoAsync), llama al servicio y traduce el resultado (Responder).
    /// </summary>
    [Route("api/autenticacion")]
    [AllowAnonymous]
    public class AutenticacionController : ControladorApiBase
    {
        private readonly IAutenticacionService _autenticacionService;

        public AutenticacionController(IAutenticacionService autenticacionService, IAuthorizationService autorizacion)
            : base(autorizacion)
        {
            _autenticacionService = autenticacionService;
        }

        // POST api/autenticacion/registro
        // Crea una cuenta y devuelve la sesión ya iniciada (JWT).
        // Permiso: público, no requiere token.
        [HttpPost("registro")]
        public async Task<ActionResult<SesionDto>> Registrar(RegistrarUsuarioDto dto) =>
            Responder(await _autenticacionService.RegistrarAsync(dto));

        // POST api/autenticacion/inicio-sesion
        // Verifica correo y contraseña y devuelve la sesión (JWT).
        // Permiso: público, no requiere token.
        [HttpPost("inicio-sesion")]
        public async Task<ActionResult<SesionDto>> IniciarSesion(IniciarSesionDto dto) =>
            Responder(await _autenticacionService.IniciarSesionAsync(dto));
    }
}
