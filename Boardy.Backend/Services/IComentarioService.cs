using Boardy.Backend.Comun;
using Boardy.Backend.DTOs;

namespace Boardy.Backend.Services
{
    /// <summary>
    /// Comentarios de las tareas. Contrato que implementa ComentarioService;
    /// los controladores dependen de esta interfaz (inyección de dependencias), no de la clase.
    /// </summary>
    public interface IComentarioService
    {
        Task<IReadOnlyList<ComentarioDto>> ListarPorTareaAsync(int tareaId, CancellationToken cancellationToken = default);

        Task<int?> ObtenerTableroIdAsync(int comentarioId, CancellationToken cancellationToken = default);

        Task<ResultadoOperacion<ComentarioDto>> CrearAsync(int tareaId, CrearComentarioDto dto, string usuarioId, CancellationToken cancellationToken = default);

        // Elimina el comentario. Solo su autor puede eliminarlo, salvo que puedeModerar sea verdadero.
        Task<ResultadoOperacion> EliminarAsync(int comentarioId, string usuarioId, bool puedeModerar, CancellationToken cancellationToken = default);
    }
}
