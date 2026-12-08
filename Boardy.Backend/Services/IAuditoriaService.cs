using Boardy.Backend.Comun;
using Boardy.Backend.DTOs;

namespace Boardy.Backend.Services
{
    /// <summary>
    /// Registro y consulta de la auditoría de cada tablero. Contrato que implementa AuditoriaService;
    /// los controladores dependen de esta interfaz (inyección de dependencias), no de la clase.
    /// </summary>
    public interface IAuditoriaService
    {
        // Agrega el registro al contexto sin guardarlo: se persiste en el SaveChangesAsync de la
        // operación, de modo que la acción y su registro quedan en la misma transacción.
        void Registrar(int tableroId, string accion);

        // Acciones del tablero, de la más reciente a la más antigua; opcionalmente de un solo usuario.
        Task<Pagina<RegistroAuditoriaDto>> ListarAsync(int tableroId, string? usuarioId, int pagina, CancellationToken cancellationToken = default);
    }
}
