using System.Security.Claims;
using Boardy.Backend.Comun;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Boardy.Backend.Controllers
{
    /// <summary>
    /// Base de todos los controladores de la API. Centraliza tres cosas para no repetirlas:
    ///   1. [Authorize]: todo endpoint exige un JWT válido salvo que diga [AllowAnonymous] (registro e inicio de sesión).
    ///   2. Permisos por tablero/tarea: ValidarAccesoAsync evalúa una política y devuelve 404 / 403 / null.
    ///   3. Respuestas: Responder traduce el ResultadoOperacion de un servicio al código HTTP correcto.
    /// Así los controladores solo manejan HTTP: no tienen lógica de negocio ni acceden a la base.
    /// </summary>
    [ApiController]
    [Authorize]
    public abstract class ControladorApiBase : ControllerBase
    {
        private readonly IAuthorizationService _autorizacion;

        protected ControladorApiBase(IAuthorizationService autorizacion)
        {
            _autorizacion = autorizacion;
        }

        // Id del usuario autenticado, leído del JWT. Nunca se toma del cuerpo ni de la URL:
        // así un usuario no puede hacerse pasar por otro.
        protected string UsuarioId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        // Evalúa una política (ver PoliticasTablero / PoliticasTarea) sobre un recurso: el TableroId o el TareaId.
        // Lo resuelve el handler correspondiente (RolTableroHandler o TrabajoEnTareaHandler).
        protected async Task<bool> TienePermisoAsync(int recursoId, string politica)
        {
            var resultado = await _autorizacion.AuthorizeAsync(User, recursoId, politica);
            return resultado.Succeeded;
        }

        // Patrón que usan todos los endpoints de tableros antes de llamar al servicio:
        //   - recursoId null (el tablero, lista, tarea, etc. no existe) → 404 Not Found.
        //   - el usuario no cumple la política                           → 403 Forbidden.
        //   - puede continuar                                            → null.
        // Los controladores reciben un id de lista/tarea/etiqueta y primero averiguan a qué tablero pertenece,
        // para evaluar el permiso sobre ese tablero.
        protected async Task<ActionResult?> ValidarAccesoAsync(int? recursoId, string politica)
        {
            if (recursoId is null)
            {
                return NotFound();
            }

            return await TienePermisoAsync(recursoId.Value, politica) ? null : Forbid();
        }

        // Éxito con datos → 200 OK con el DTO; si no, el error correspondiente.
        protected ActionResult<T> Responder<T>(ResultadoOperacion<T> resultado) =>
            resultado.Exito ? Ok(resultado.Datos) : Error(resultado);

        // Éxito sin datos → 204 No Content; si no, el error correspondiente.
        protected ActionResult Responder(ResultadoOperacion resultado) =>
            resultado.Exito ? NoContent() : Error(resultado);

        // Traducción de un resultado fallido a HTTP (siempre en formato ProblemDetails):
        //   - NoEncontrado          → 404 con el mensaje del servicio.
        //   - SinPermiso            → 403 con el mensaje del servicio.
        //   - Errores por campo     → 400 ValidationProblem: { errors: { "Campo": ["mensaje"] } }, igual que
        //                             las validaciones de los DTOs, así el cliente los muestra del mismo modo.
        //   - Otro error de negocio → 400 con el mensaje (ej. "No se puede eliminar una lista que contiene tareas.").
        private ActionResult Error(ResultadoOperacion resultado)
        {
            if (resultado.NoEncontrado)
            {
                return Problem(resultado.Mensaje, statusCode: StatusCodes.Status404NotFound);
            }

            if (resultado.SinPermiso)
            {
                return Problem(resultado.Mensaje, statusCode: StatusCodes.Status403Forbidden);
            }

            if (resultado.Errores.Count > 0)
            {
                foreach (var (campo, mensaje) in resultado.Errores)
                {
                    ModelState.AddModelError(campo, mensaje);
                }

                return ValidationProblem(ModelState);
            }

            return Problem(resultado.Mensaje, statusCode: StatusCodes.Status400BadRequest);
        }
    }
}
