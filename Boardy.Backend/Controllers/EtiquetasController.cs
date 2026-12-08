using Boardy.Backend.Autorizacion;
using Boardy.Backend.DTOs;
using Boardy.Backend.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Boardy.Backend.Controllers
{
    /// <summary>
    /// Etiquetas de cada tablero.
    /// Cada endpoint: valida el permiso (ValidarAccesoAsync), llama al servicio y traduce el resultado (Responder).
    /// </summary>
    [Route("api")]
    public class EtiquetasController : ControladorApiBase
    {
        private readonly IEtiquetaService _etiquetaService;

        public EtiquetasController(IEtiquetaService etiquetaService, IAuthorizationService autorizacion)
            : base(autorizacion)
        {
            _etiquetaService = etiquetaService;
        }

        // GET api/tableros/{tableroId:int}/etiquetas
        // Etiquetas del tablero.
        // Permiso: cualquier miembro del tablero (política VerTablero).
        [HttpGet("tableros/{tableroId:int}/etiquetas")]
        public async Task<ActionResult<IReadOnlyList<EtiquetaDto>>> Listar(int tableroId, CancellationToken cancellationToken)
        {
            var acceso = await ValidarAccesoAsync(tableroId, PoliticasTablero.VerTablero);
            if (acceso is not null)
            {
                return acceso;
            }

            return Ok(await _etiquetaService.ListarAsync(tableroId, cancellationToken));
        }

        // POST api/tableros/{tableroId:int}/etiquetas
        // Crea una etiqueta.
        // Permiso: Propietario o Administrador del tablero (política AdministrarTablero).
        [HttpPost("tableros/{tableroId:int}/etiquetas")]
        public async Task<ActionResult<EtiquetaDto>> Crear(int tableroId, CrearEtiquetaDto dto, CancellationToken cancellationToken)
        {
            var acceso = await ValidarAccesoAsync(tableroId, PoliticasTablero.AdministrarTablero);
            if (acceso is not null)
            {
                return acceso;
            }

            return Responder(await _etiquetaService.CrearAsync(tableroId, dto, cancellationToken));
        }

        // PUT api/etiquetas/{id:int}
        // Edita una etiqueta.
        // Permiso: Propietario o Administrador del tablero (política AdministrarTablero).
        [HttpPut("etiquetas/{id:int}")]
        public async Task<ActionResult<EtiquetaDto>> Actualizar(int id, ActualizarEtiquetaDto dto, CancellationToken cancellationToken)
        {
            var acceso = await ValidarAccesoAsync(await _etiquetaService.ObtenerTableroIdAsync(id, cancellationToken), PoliticasTablero.AdministrarTablero);
            if (acceso is not null)
            {
                return acceso;
            }

            return Responder(await _etiquetaService.ActualizarAsync(id, dto, cancellationToken));
        }

        // DELETE api/etiquetas/{id:int}
        // Elimina una etiqueta que no está en uso.
        // Permiso: Propietario o Administrador del tablero (política AdministrarTablero).
        [HttpDelete("etiquetas/{id:int}")]
        public async Task<ActionResult> Eliminar(int id, CancellationToken cancellationToken)
        {
            var acceso = await ValidarAccesoAsync(await _etiquetaService.ObtenerTableroIdAsync(id, cancellationToken), PoliticasTablero.AdministrarTablero);
            if (acceso is not null)
            {
                return acceso;
            }

            return Responder(await _etiquetaService.EliminarAsync(id, cancellationToken));
        }
    }
}
