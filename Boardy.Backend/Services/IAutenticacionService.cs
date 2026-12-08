using Boardy.Backend.Comun;
using Boardy.Backend.DTOs;

namespace Boardy.Backend.Services
{
    /// <summary>
    /// Registro e inicio de sesión: valida credenciales y emite el JWT. Contrato que implementa AutenticacionService;
    /// los controladores dependen de esta interfaz (inyección de dependencias), no de la clase.
    /// </summary>
    public interface IAutenticacionService
    {
        Task<ResultadoOperacion<SesionDto>> RegistrarAsync(RegistrarUsuarioDto dto);

        Task<ResultadoOperacion<SesionDto>> IniciarSesionAsync(IniciarSesionDto dto);
    }
}
