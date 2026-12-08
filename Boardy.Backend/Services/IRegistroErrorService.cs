using Boardy.Backend.Comun;
using Boardy.Backend.DTOs;

namespace Boardy.Backend.Services
{
    /// <summary>
    /// Consulta del log de errores (administrador global). Contrato que implementa RegistroErrorService;
    /// los controladores dependen de esta interfaz (inyección de dependencias), no de la clase.
    /// </summary>
    public interface IRegistroErrorService
    {
        Task<Pagina<RegistroErrorDto>> ListarAsync(int pagina, CancellationToken cancellationToken = default);
    }
}
