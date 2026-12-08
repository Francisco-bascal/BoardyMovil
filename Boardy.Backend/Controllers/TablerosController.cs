using Boardy.Backend.Autorizacion;
using Boardy.Backend.DTOs;
using Boardy.Backend.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Boardy.Backend.Controllers
{
    /// <summary>
    /// Tableros del usuario.
    /// Cada endpoint: valida el permiso (ValidarAccesoAsync), llama al servicio y traduce el resultado (Responder).
    /// </summary>
    [Route("api/tableros")]
    public class TablerosController : ControladorApiBase
    {
        private readonly ITableroService _tableroService;

        public TablerosController(ITableroService tableroService, IAuthorizationService autorizacion)
            : base(autorizacion)
        {
            _tableroService = tableroService;
        }

        // GET api/tableros
        // Tableros de los que el usuario es miembro.
        // Permiso: cualquier usuario autenticado.
        [HttpGet]
        public async Task<ActionResult<IReadOnlyList<TableroDto>>> Listar(CancellationToken cancellationToken) =>
            Ok(await _tableroService.ListarDelUsuarioAsync(UsuarioId, cancellationToken));

        // GET api/tableros/{id:int}
        // Detalle del tablero con el rol del usuario.
        // Permiso: cualquier miembro del tablero (política VerTablero).
        [HttpGet("{id:int}")]
        public async Task<ActionResult<TableroDetalleDto>> Obtener(int id, CancellationToken cancellationToken)
        {
            var acceso = await ValidarAccesoAsync(id, PoliticasTablero.VerTablero);
            if (acceso is not null)
            {
                return acceso;
            }

            return Responder(await _tableroService.ObtenerDetalleAsync(id, UsuarioId, cancellationToken));
        }

        // POST api/tableros
        // Crea un tablero; el creador queda como Propietario.
        // Permiso: cualquier usuario autenticado.
        [HttpPost]
        public async Task<ActionResult<TableroDto>> Crear(CrearTableroDto dto, CancellationToken cancellationToken)
        {
            var resultado = await _tableroService.CrearAsync(dto, UsuarioId, cancellationToken);

            return resultado.Exito
                ? CreatedAtAction(nameof(Obtener), new { id = resultado.Datos!.TableroId }, resultado.Datos)
                : Responder(resultado);
        }

        // PUT api/tableros/{id:int}
        // Edita nombre y descripción.
        // Permiso: Propietario o Administrador del tablero (política AdministrarTablero).
        [HttpPut("{id:int}")]
        public async Task<ActionResult<TableroDto>> Actualizar(int id, ActualizarTableroDto dto, CancellationToken cancellationToken)
        {
            var acceso = await ValidarAccesoAsync(id, PoliticasTablero.AdministrarTablero);
            if (acceso is not null)
            {
                return acceso;
            }

            return Responder(await _tableroService.ActualizarAsync(id, dto, cancellationToken));
        }

        // DELETE api/tableros/{id:int}
        // Elimina el tablero y todo su contenido.
        // Permiso: solo el Propietario del tablero (política GestionarTablero).
        [HttpDelete("{id:int}")]
        public async Task<ActionResult> Eliminar(int id, CancellationToken cancellationToken)
        {
            var acceso = await ValidarAccesoAsync(id, PoliticasTablero.GestionarTablero);
            if (acceso is not null)
            {
                return acceso;
            }

            return Responder(await _tableroService.EliminarAsync(id, cancellationToken));
        }
    }
}
