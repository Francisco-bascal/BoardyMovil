using Boardy.Backend.Autorizacion;
using Boardy.Backend.DTOs;
using Boardy.Backend.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Boardy.Backend.Controllers
{
    /// <summary>
    /// Administración de usuarios de la plataforma (solo administrador global), más la búsqueda para invitar.
    /// Cada endpoint: valida el permiso (ValidarAccesoAsync), llama al servicio y traduce el resultado (Responder).
    /// </summary>
    [Route("api/usuarios")]
    public class UsuariosController : ControladorApiBase
    {
        private const int LargoMinimoBusqueda = 2;

        private readonly IUsuarioService _usuarioService;

        public UsuariosController(IUsuarioService usuarioService, IAuthorizationService autorizacion)
            : base(autorizacion)
        {
            _usuarioService = usuarioService;
        }

        // GET api/usuarios/buscar
        // Busca usuarios activos por nombre o correo (para invitar).
        // Permiso: cualquier usuario autenticado.
        [HttpGet("buscar")]
        public async Task<ActionResult<IReadOnlyList<UsuarioBusquedaDto>>> Buscar(string texto, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(texto) || texto.Trim().Length < LargoMinimoBusqueda)
            {
                return Ok(Array.Empty<UsuarioBusquedaDto>());
            }

            return Ok(await _usuarioService.BuscarAsync(texto, cancellationToken));
        }

        // GET api/usuarios
        // Todos los usuarios de la plataforma.
        // Permiso: administrador global de la plataforma.
        [HttpGet]
        [Authorize(Roles = RolesGlobales.Administrador)]
        public async Task<ActionResult<IReadOnlyList<UsuarioAdministracionDto>>> Listar(CancellationToken cancellationToken) =>
            Ok(await _usuarioService.ListarAsync(cancellationToken));

        // GET api/usuarios/{id}
        // Un usuario, para editarlo.
        // Permiso: administrador global de la plataforma.
        [HttpGet("{id}")]
        [Authorize(Roles = RolesGlobales.Administrador)]
        public async Task<ActionResult<UsuarioAdministracionDto>> Obtener(string id, CancellationToken cancellationToken) =>
            Responder(await _usuarioService.ObtenerAsync(id, cancellationToken));

        // POST api/usuarios
        // Alta de usuario por un administrador.
        // Permiso: administrador global de la plataforma.
        [HttpPost]
        [Authorize(Roles = RolesGlobales.Administrador)]
        public async Task<ActionResult<UsuarioAdministracionDto>> Crear(RegistrarUsuarioDto dto)
        {
            var resultado = await _usuarioService.CrearAsync(dto);

            return resultado.Exito
                ? CreatedAtAction(nameof(Obtener), new { id = resultado.Datos!.UsuarioId }, resultado.Datos)
                : Responder(resultado);
        }

        // PUT api/usuarios/{id}
        // Edita un usuario (y opcionalmente su contraseña).
        // Permiso: administrador global de la plataforma.
        [HttpPut("{id}")]
        [Authorize(Roles = RolesGlobales.Administrador)]
        public async Task<ActionResult<UsuarioAdministracionDto>> Editar(string id, EditarUsuarioDto dto) =>
            Responder(await _usuarioService.EditarAsync(id, dto));

        // POST api/usuarios/{id}/alternar-estado
        // Activa o desactiva un usuario (no a uno mismo).
        // Permiso: administrador global de la plataforma.
        [HttpPost("{id}/alternar-estado")]
        [Authorize(Roles = RolesGlobales.Administrador)]
        public async Task<ActionResult> AlternarEstado(string id) =>
            Responder(await _usuarioService.AlternarEstadoAsync(id, UsuarioId));

        // POST api/usuarios/{id}/alternar-administrador
        // Da o quita el rol global Administrador (no a uno mismo).
        // Permiso: administrador global de la plataforma.
        [HttpPost("{id}/alternar-administrador")]
        [Authorize(Roles = RolesGlobales.Administrador)]
        public async Task<ActionResult> AlternarAdministrador(string id) =>
            Responder(await _usuarioService.AlternarAdministradorAsync(id, UsuarioId));
    }
}
