using Boardy.Backend.Comun;
using Boardy.Backend.Models;

namespace Boardy.Backend.Services
{
    /// <summary>
    /// Guardado y borrado de la foto de perfil en el servidor. Contrato que implementa FotoPerfilService;
    /// los controladores dependen de esta interfaz (inyección de dependencias), no de la clase.
    /// </summary>
    public interface IFotoPerfilService
    {
        Task<ResultadoOperacion<string>> GuardarAsync(string usuarioId, IFormFile archivo, CancellationToken cancellationToken = default);

        Task<ResultadoOperacion> QuitarAsync(Usuario usuario);

        void BorrarArchivo(string ruta);
    }
}
