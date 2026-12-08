using Boardy.Backend.Autorizacion;
using Boardy.Backend.DTOs;
using Boardy.Backend.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Boardy.Backend.Controllers
{
    /// <summary>
    /// Comentarios de las tareas.
    /// Cada endpoint: valida el permiso (ValidarAccesoAsync), llama al servicio y traduce el resultado (Responder).
    /// </summary>
    [Route("api")]
    public class ComentariosController : ControladorApiBase
    {
        private readonly IComentarioService _comentarioService;
        private readonly ITareaService _tareaService;

        public ComentariosController(IComentarioService comentarioService, ITareaService tareaService, IAuthorizationService autorizacion)
            : base(autorizacion)
        {
            _comentarioService = comentarioService;
            _tareaService = tareaService;
        }

        // GET api/tareas/{tareaId:int}/comentarios
        // Comentarios de una tarea.
        // Permiso: cualquier miembro del tablero (política VerTablero).
        [HttpGet("tareas/{tareaId:int}/comentarios")]
        public async Task<ActionResult<IReadOnlyList<ComentarioDto>>> Listar(int tareaId, CancellationToken cancellationToken)
        {
            var acceso = await ValidarAccesoAsync(await _tareaService.ObtenerTableroIdAsync(tareaId, cancellationToken), PoliticasTablero.VerTablero);
            if (acceso is not null)
            {
                return acceso;
            }

            return Ok(await _comentarioService.ListarPorTareaAsync(tareaId, cancellationToken));
        }

        // POST api/tareas/{tareaId:int}/comentarios
        // Comenta una tarea (el autor es el usuario del token).
        // Permiso: Operario o superior (política ColaborarEnTablero).
        [HttpPost("tareas/{tareaId:int}/comentarios")]
        public async Task<ActionResult<ComentarioDto>> Crear(int tareaId, CrearComentarioDto dto, CancellationToken cancellationToken)
        {
            var acceso = await ValidarAccesoAsync(await _tareaService.ObtenerTableroIdAsync(tareaId, cancellationToken), PoliticasTablero.ColaborarEnTablero);
            if (acceso is not null)
            {
                return acceso;
            }

            return Responder(await _comentarioService.CrearAsync(tareaId, dto, UsuarioId, cancellationToken));
        }

        // DELETE api/comentarios/{id:int}
        // Elimina un comentario: el autor, o quien administra el tablero (moderación).
        // Permiso: Operario o superior (política ColaborarEnTablero).
        [HttpDelete("comentarios/{id:int}")]
        public async Task<ActionResult> Eliminar(int id, CancellationToken cancellationToken)
        {
            var tableroId = await _comentarioService.ObtenerTableroIdAsync(id, cancellationToken);
            var acceso = await ValidarAccesoAsync(tableroId, PoliticasTablero.ColaborarEnTablero);
            if (acceso is not null)
            {
                return acceso;
            }

            var puedeModerar = await TienePermisoAsync(tableroId!.Value, PoliticasTablero.AdministrarTablero);
            return Responder(await _comentarioService.EliminarAsync(id, UsuarioId, puedeModerar, cancellationToken));
        }
    }
}
