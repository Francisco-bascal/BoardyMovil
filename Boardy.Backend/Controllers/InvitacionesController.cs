using Boardy.Backend.Autorizacion;
using Boardy.Backend.DTOs;
using Boardy.Backend.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Boardy.Backend.Controllers
{
    /// <summary>
    /// Invitaciones a tableros: las recibidas por el usuario y las enviadas desde un tablero.
    /// Cada endpoint: valida el permiso (ValidarAccesoAsync), llama al servicio y traduce el resultado (Responder).
    /// </summary>
    [Route("api")]
    public class InvitacionesController : ControladorApiBase
    {
        private readonly IInvitacionService _invitacionService;

        public InvitacionesController(IInvitacionService invitacionService, IAuthorizationService autorizacion)
            : base(autorizacion)
        {
            _invitacionService = invitacionService;
        }

        // GET api/invitaciones
        // Invitaciones pendientes del usuario autenticado.
        // Permiso: cualquier usuario autenticado.
        [HttpGet("invitaciones")]
        public async Task<ActionResult<IReadOnlyList<InvitacionTableroDto>>> ListarRecibidas(CancellationToken cancellationToken) =>
            Ok(await _invitacionService.ListarRecibidasAsync(UsuarioId, cancellationToken));

        // GET api/tableros/{tableroId:int}/invitaciones
        // Invitaciones enviadas desde el tablero.
        // Permiso: Propietario o Administrador del tablero (política AdministrarTablero).
        [HttpGet("tableros/{tableroId:int}/invitaciones")]
        public async Task<ActionResult<IReadOnlyList<InvitacionTableroDto>>> ListarDelTablero(int tableroId, CancellationToken cancellationToken)
        {
            var acceso = await ValidarAccesoAsync(tableroId, PoliticasTablero.AdministrarTablero);
            if (acceso is not null)
            {
                return acceso;
            }

            return Ok(await _invitacionService.ListarDelTableroAsync(tableroId, cancellationToken));
        }

        // POST api/tableros/{tableroId:int}/invitaciones
        // Invita a un usuario al tablero por correo.
        // Permiso: Propietario o Administrador del tablero (política AdministrarTablero).
        [HttpPost("tableros/{tableroId:int}/invitaciones")]
        public async Task<ActionResult<InvitacionTableroDto>> Crear(int tableroId, CrearInvitacionDto dto, CancellationToken cancellationToken)
        {
            var acceso = await ValidarAccesoAsync(tableroId, PoliticasTablero.AdministrarTablero);
            if (acceso is not null)
            {
                return acceso;
            }

            return Responder(await _invitacionService.CrearAsync(tableroId, dto, UsuarioId, cancellationToken));
        }

        // POST api/invitaciones/{id:int}/aceptar
        // El invitado acepta (solo el destinatario: lo valida el servicio).
        // Permiso: cualquier usuario autenticado.
        [HttpPost("invitaciones/{id:int}/aceptar")]
        public async Task<ActionResult> Aceptar(int id, CancellationToken cancellationToken) =>
            Responder(await _invitacionService.AceptarAsync(id, UsuarioId, cancellationToken));

        // POST api/invitaciones/{id:int}/rechazar
        // El invitado rechaza (solo el destinatario: lo valida el servicio).
        // Permiso: cualquier usuario autenticado.
        [HttpPost("invitaciones/{id:int}/rechazar")]
        public async Task<ActionResult> Rechazar(int id, CancellationToken cancellationToken) =>
            Responder(await _invitacionService.RechazarAsync(id, UsuarioId, cancellationToken));

        // POST api/invitaciones/{id:int}/cancelar
        // Cancela una invitación pendiente del tablero.
        // Permiso: Propietario o Administrador del tablero (política AdministrarTablero).
        [HttpPost("invitaciones/{id:int}/cancelar")]
        public async Task<ActionResult> Cancelar(int id, CancellationToken cancellationToken)
        {
            var acceso = await ValidarAccesoAsync(await _invitacionService.ObtenerTableroIdAsync(id, cancellationToken), PoliticasTablero.AdministrarTablero);
            if (acceso is not null)
            {
                return acceso;
            }

            return Responder(await _invitacionService.CancelarAsync(id, cancellationToken));
        }
    }
}
