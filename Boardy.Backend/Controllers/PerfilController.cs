using Boardy.Backend.DTOs;
using Boardy.Backend.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Boardy.Backend.Controllers
{
    /// <summary>
    /// Cuenta del usuario autenticado: siempre actúa sobre sí mismo (el id sale del token, no de la URL).
    /// Cada endpoint: valida el permiso (ValidarAccesoAsync), llama al servicio y traduce el resultado (Responder).
    /// </summary>
    [Route("api/perfil")]
    public class PerfilController : ControladorApiBase
    {
        private readonly IUsuarioService _usuarioService;
        private readonly IFotoPerfilService _fotoPerfilService;

        public PerfilController(IUsuarioService usuarioService, IFotoPerfilService fotoPerfilService, IAuthorizationService autorizacion)
            : base(autorizacion)
        {
            _usuarioService = usuarioService;
            _fotoPerfilService = fotoPerfilService;
        }

        // GET api/perfil
        // Datos del usuario autenticado.
        // Permiso: cualquier usuario autenticado.
        [HttpGet]
        public async Task<ActionResult<PerfilDto>> Obtener() =>
            Responder(await _usuarioService.ObtenerPerfilAsync(UsuarioId));

        // PUT api/perfil
        // Edita los datos propios.
        // Permiso: cualquier usuario autenticado.
        [HttpPut]
        public async Task<ActionResult<PerfilDto>> Actualizar(ActualizarPerfilDto dto) =>
            Responder(await _usuarioService.ActualizarPerfilAsync(UsuarioId, dto));

        // PUT api/perfil/contrasena
        // Cambia la contraseña propia.
        // Permiso: cualquier usuario autenticado.
        [HttpPut("contrasena")]
        public async Task<ActionResult> CambiarContrasena(CambiarContrasenaDto dto) =>
            Responder(await _usuarioService.CambiarContrasenaAsync(UsuarioId, dto));

        // PUT api/perfil/foto
        // Sube o reemplaza la foto de perfil (multipart/form-data).
        // Permiso: cualquier usuario autenticado.
        [HttpPut("foto")]
        public async Task<ActionResult<string>> SubirFoto(IFormFile archivo, CancellationToken cancellationToken) =>
            Responder(await _fotoPerfilService.GuardarAsync(UsuarioId, archivo, cancellationToken));

        // DELETE api/perfil
        // Elimina (anonimiza) la cuenta propia.
        // Permiso: cualquier usuario autenticado.
        [HttpDelete]
        public async Task<ActionResult> EliminarCuenta(CancellationToken cancellationToken) =>
            Responder(await _usuarioService.EliminarCuentaAsync(UsuarioId, cancellationToken));
    }
}
