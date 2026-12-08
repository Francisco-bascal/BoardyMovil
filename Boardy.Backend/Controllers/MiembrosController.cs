using Boardy.Backend.Autorizacion;
using Boardy.Backend.DTOs;
using Boardy.Backend.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Boardy.Backend.Controllers
{
    /// <summary>
    /// Miembros de un tablero, sus roles y la transferencia de propiedad.
    /// Cada endpoint: valida el permiso (ValidarAccesoAsync), llama al servicio y traduce el resultado (Responder).
    /// </summary>
    [Route("api/tableros/{tableroId:int}/miembros")]
    public class MiembrosController : ControladorApiBase
    {
        private readonly IMiembroTableroService _miembroService;
        private readonly ITableroService _tableroService;

        public MiembrosController(IMiembroTableroService miembroService, ITableroService tableroService, IAuthorizationService autorizacion)
            : base(autorizacion)
        {
            _miembroService = miembroService;
            _tableroService = tableroService;
        }

        // GET api/tableros/{tableroId:int}/miembros
        // Miembros del tablero con su rol.
        // Permiso: cualquier miembro del tablero (política VerTablero).
        [HttpGet]
        public async Task<ActionResult<IReadOnlyList<TableroMiembroDto>>> Listar(int tableroId, CancellationToken cancellationToken)
        {
            var acceso = await ValidarAccesoAsync(tableroId, PoliticasTablero.VerTablero);
            if (acceso is not null)
            {
                return acceso;
            }

            return Ok(await _miembroService.ListarAsync(tableroId, cancellationToken));
        }

        // POST api/tableros/{tableroId:int}/miembros
        // Agrega un miembro con un rol.
        // Permiso: Propietario o Administrador del tablero (política AdministrarTablero).
        [HttpPost]
        public async Task<ActionResult<TableroMiembroDto>> Agregar(int tableroId, AgregarMiembroDto dto, CancellationToken cancellationToken)
        {
            var acceso = await ValidarAccesoAsync(tableroId, PoliticasTablero.AdministrarTablero);
            if (acceso is not null)
            {
                return acceso;
            }

            return Responder(await _miembroService.AgregarAsync(tableroId, dto, cancellationToken));
        }

        // PUT api/tableros/{tableroId:int}/miembros/{tableroMiembroId:int}/rol
        // Cambia el rol de un miembro.
        // Permiso: Propietario o Administrador del tablero (política AdministrarTablero).
        [HttpPut("{tableroMiembroId:int}/rol")]
        public async Task<ActionResult<TableroMiembroDto>> CambiarRol(int tableroId, int tableroMiembroId, AsignarRolDto dto, CancellationToken cancellationToken)
        {
            var acceso = await ValidarAccesoAsync(tableroId, PoliticasTablero.AdministrarTablero);
            if (acceso is not null)
            {
                return acceso;
            }

            return Responder(await _miembroService.CambiarRolAsync(tableroId, tableroMiembroId, dto, cancellationToken));
        }

        // DELETE api/tableros/{tableroId:int}/miembros/{tableroMiembroId:int}
        // Quita a un miembro del tablero.
        // Permiso: Propietario o Administrador del tablero (política AdministrarTablero).
        [HttpDelete("{tableroMiembroId:int}")]
        public async Task<ActionResult> Quitar(int tableroId, int tableroMiembroId, CancellationToken cancellationToken)
        {
            var acceso = await ValidarAccesoAsync(tableroId, PoliticasTablero.AdministrarTablero);
            if (acceso is not null)
            {
                return acceso;
            }

            return Responder(await _miembroService.QuitarAsync(tableroId, tableroMiembroId, cancellationToken));
        }

        // POST api/tableros/{tableroId:int}/miembros/{tableroMiembroId:int}/transferir-propiedad
        // Transfiere la propiedad del tablero a un miembro Administrador.
        // Permiso: solo el Propietario del tablero (política GestionarTablero).
        [HttpPost("{tableroMiembroId:int}/transferir-propiedad")]
        public async Task<ActionResult> TransferirPropiedad(int tableroId, int tableroMiembroId, CancellationToken cancellationToken)
        {
            var acceso = await ValidarAccesoAsync(tableroId, PoliticasTablero.GestionarTablero);
            if (acceso is not null)
            {
                return acceso;
            }

            return Responder(await _tableroService.TransferirPropiedadAsync(tableroId, tableroMiembroId, UsuarioId, cancellationToken));
        }
    }
}
