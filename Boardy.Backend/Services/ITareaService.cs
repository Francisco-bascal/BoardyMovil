using Boardy.Backend.Comun;
using Boardy.Backend.DTOs;

namespace Boardy.Backend.Services
{
    /// <summary>
    /// Tareas: alta, edición, baja, movimiento, cambio de estado y responsables. Contrato que implementa TareaService;
    /// los controladores dependen de esta interfaz (inyección de dependencias), no de la clase.
    /// </summary>
    public interface ITareaService
    {
        Task<IReadOnlyList<TareaDto>> ListarPorTableroAsync(int tableroId, CancellationToken cancellationToken = default);

        // Tareas no finalizadas asignadas al usuario, en todos sus tableros.
        Task<IReadOnlyList<TareaDto>> ListarAsignadasAsync(string usuarioId, CancellationToken cancellationToken = default);

        Task<ResultadoOperacion<TareaDto>> ObtenerAsync(int tareaId, CancellationToken cancellationToken = default);

        Task<int?> ObtenerTableroIdAsync(int tareaId, CancellationToken cancellationToken = default);

        Task<ResultadoOperacion<TareaDto>> CrearAsync(int listaTareaId, CrearTareaDto dto, CancellationToken cancellationToken = default);

        Task<ResultadoOperacion<TareaDto>> ActualizarAsync(int tareaId, ActualizarTareaDto dto, CancellationToken cancellationToken = default);

        Task<ResultadoOperacion<TareaDto>> MoverAsync(int tareaId, MoverTareaDto dto, CancellationToken cancellationToken = default);

        Task<ResultadoOperacion<TareaDto>> CambiarEstadoAsync(int tareaId, CambiarEstadoTareaDto dto, CancellationToken cancellationToken = default);

        Task<ResultadoOperacion<TareaDto>> AsignarMiembroAsync(int tareaId, int tableroMiembroId, CancellationToken cancellationToken = default);

        Task<ResultadoOperacion<TareaDto>> QuitarMiembroAsync(int tareaId, int tableroMiembroId, CancellationToken cancellationToken = default);

        Task<ResultadoOperacion> EliminarAsync(int tareaId, CancellationToken cancellationToken = default);
    }
}
