using Boardy.Backend.Comun;
using Boardy.Backend.DTOs;

namespace Boardy.Backend.Services
{
    /// <summary>
    /// Usuarios: perfil propio, administración de la plataforma y eliminación de cuenta. Contrato que implementa UsuarioService;
    /// los controladores dependen de esta interfaz (inyección de dependencias), no de la clase.
    /// </summary>
    public interface IUsuarioService
    {
        Task<IReadOnlyList<UsuarioAdministracionDto>> ListarAsync(CancellationToken cancellationToken = default);

        Task<ResultadoOperacion<UsuarioAdministracionDto>> ObtenerAsync(string usuarioId, CancellationToken cancellationToken = default);

        // Usuarios activos cuyo nombre, apellido o correo contienen el texto. Se usa para invitar a un tablero.
        Task<IReadOnlyList<UsuarioBusquedaDto>> BuscarAsync(string texto, CancellationToken cancellationToken = default);

        // Crea una cuenta activa y con el correo confirmado (registro propio o alta por un administrador).
        Task<ResultadoOperacion<UsuarioAdministracionDto>> CrearAsync(RegistrarUsuarioDto dto);

        // Edición de un usuario por un administrador.
        Task<ResultadoOperacion<UsuarioAdministracionDto>> EditarAsync(string usuarioId, EditarUsuarioDto dto);

        // Activa o desactiva la cuenta. Nadie puede aplicárselo a sí mismo.
        Task<ResultadoOperacion> AlternarEstadoAsync(string usuarioId, string usuarioActualId);

        // Da o quita el rol global Administrador. Nadie puede aplicárselo a sí mismo.
        Task<ResultadoOperacion> AlternarAdministradorAsync(string usuarioId, string usuarioActualId);

        Task<ResultadoOperacion<PerfilDto>> ObtenerPerfilAsync(string usuarioId);

        Task<ResultadoOperacion<PerfilDto>> ActualizarPerfilAsync(string usuarioId, ActualizarPerfilDto dto);

        Task<ResultadoOperacion> CambiarContrasenaAsync(string usuarioId, CambiarContrasenaDto dto);

        // Elimina la cuenta propia: quita membresías e invitaciones y anonimiza al usuario, de modo que
        // sus comentarios y su auditoría se conservan. No se permite a propietarios de tableros
        // ni al único administrador global.
        Task<ResultadoOperacion> EliminarCuentaAsync(string usuarioId, CancellationToken cancellationToken = default);
    }
}
