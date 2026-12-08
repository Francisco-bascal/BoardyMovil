using Boardy.Backend.DTOs;

namespace Boardy.Backend.Services
{
    /// <summary>
    /// Catálogo de roles de tablero (solo lectura). Contrato que implementa RolMiembroService;
    /// los controladores dependen de esta interfaz (inyección de dependencias), no de la clase.
    /// </summary>
    public interface IRolMiembroService
    {
        Task<IReadOnlyList<RolMiembroDto>> ListarAsync(CancellationToken cancellationToken = default);
    }
}
