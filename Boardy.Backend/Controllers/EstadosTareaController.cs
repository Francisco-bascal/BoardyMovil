using Boardy.Backend.Autorizacion;
using Boardy.Backend.DTOs;
using Boardy.Backend.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Boardy.Backend.Controllers
{
    /// <summary>
    /// Estados de tarea propios de cada tablero.
    /// Cada endpoint: valida el permiso (ValidarAccesoAsync), llama al servicio y traduce el resultado (Responder).
    /// </summary>
    [Route("api")]
    public class EstadosTareaController : ControladorApiBase
    {
        private readonly IEstadoTareaService _estadoTareaService;

        public EstadosTareaController(IEstadoTareaService estadoTareaService, IAuthorizationService autorizacion)
            : base(autorizacion)
        {
            _estadoTareaService = estadoTareaService;
        }

        // GET api/tableros/{tableroId:int}/estados
        // Estados del tablero.
        // Permiso: cualquier miembro del tablero (política VerTablero).
        [HttpGet("tableros/{tableroId:int}/estados")]
        public async Task<ActionResult<IReadOnlyList<EstadoTareaDto>>> Listar(int tableroId, CancellationToken cancellationToken)
        {
            var acceso = await ValidarAccesoAsync(tableroId, PoliticasTablero.VerTablero);
            if (acceso is not null)
            {
                return acceso;
            }

            return Ok(await _estadoTareaService.ListarAsync(tableroId, cancellationToken));
        }

        // POST api/tableros/{tableroId:int}/estados
        // Crea un estado propio del tablero.
        // Permiso: Propietario o Administrador del tablero (política AdministrarTablero).
        [HttpPost("tableros/{tableroId:int}/estados")]
        public async Task<ActionResult<EstadoTareaDto>> Crear(int tableroId, CrearEstadoTareaDto dto, CancellationToken cancellationToken)
        {
            var acceso = await ValidarAccesoAsync(tableroId, PoliticasTablero.AdministrarTablero);
            if (acceso is not null)
            {
                return acceso;
            }

            return Responder(await _estadoTareaService.CrearAsync(tableroId, dto, cancellationToken));
        }

        // PUT api/estados/{id:int}
        // Edita un estado propio (los base no).
        // Permiso: Propietario o Administrador del tablero (política AdministrarTablero).
        [HttpPut("estados/{id:int}")]
        public async Task<ActionResult<EstadoTareaDto>> Actualizar(int id, ActualizarEstadoTareaDto dto, CancellationToken cancellationToken)
        {
            var acceso = await ValidarAccesoAsync(await _estadoTareaService.ObtenerTableroIdAsync(id, cancellationToken), PoliticasTablero.AdministrarTablero);
            if (acceso is not null)
            {
                return acceso;
            }

            return Responder(await _estadoTareaService.ActualizarAsync(id, dto, cancellationToken));
        }

        // DELETE api/estados/{id:int}
        // Elimina un estado propio que nadie usa.
        // Permiso: Propietario o Administrador del tablero (política AdministrarTablero).
        [HttpDelete("estados/{id:int}")]
        public async Task<ActionResult> Eliminar(int id, CancellationToken cancellationToken)
        {
            var acceso = await ValidarAccesoAsync(await _estadoTareaService.ObtenerTableroIdAsync(id, cancellationToken), PoliticasTablero.AdministrarTablero);
            if (acceso is not null)
            {
                return acceso;
            }

            return Responder(await _estadoTareaService.EliminarAsync(id, cancellationToken));
        }
    }
}
