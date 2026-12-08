using System.Text.Json;
using Boardy.MAUI.Modelos;

namespace Boardy.MAUI.Servicios
{
    /// <summary>
    /// Sesión del usuario en la app: el token JWT y el perfil.
    ///   - Se guardan en SecureStorage (almacenamiento cifrado del sistema operativo), así no se pide
    ///     iniciar sesión cada vez que se abre la app.
    ///   - Avisa con el evento Cambio cuando la sesión empieza, cambia o se cierra: el layout lo escucha
    ///     para volver al login.
    ///   - Es Singleton: una sola sesión compartida por todas las pantallas.
    /// </summary>
    public class SesionServicio
    {
        private const string ClaveSesion = "boardy_sesion";

        private SesionDto? _sesion;

        public event Action? Cambio;

        // Hay sesión si hay token y todavía no venció (la expiración la informa el backend).
        public bool Activa => _sesion is not null && _sesion.Expiracion > DateTime.UtcNow;

        public string? Token => Activa ? _sesion!.Token : null;

        public PerfilDto? Usuario => _sesion?.Usuario;

        // Lee la sesión guardada al abrir la app.
        public async Task CargarAsync()
        {
            var json = await SecureStorage.Default.GetAsync(ClaveSesion);
            _sesion = json is null ? null : JsonSerializer.Deserialize<SesionDto>(json);
        }

        // Guarda una sesión nueva (después de iniciar sesión o registrarse).
        public async Task IniciarAsync(SesionDto sesion)
        {
            _sesion = sesion;
            await SecureStorage.Default.SetAsync(ClaveSesion, JsonSerializer.Serialize(sesion));
            Cambio?.Invoke();
        }

        // Actualiza los datos del usuario mostrados en la app sin cambiar el token.
        public async Task ActualizarUsuarioAsync(PerfilDto usuario)
        {
            if (_sesion is null)
            {
                return;
            }

            _sesion.Usuario = usuario;
            await SecureStorage.Default.SetAsync(ClaveSesion, JsonSerializer.Serialize(_sesion));
            Cambio?.Invoke();
        }

        // Por qué se cerró la sesión sin que el usuario lo pidiera; el login lo muestra una vez.
        public string? MotivoCierre { get; set; }

        // Cierra la sesión: borra lo guardado y avisa. Con motivo (servidor caído, sesión vencida) el login lo muestra.
        public void Cerrar(string? motivo = null)
        {
            MotivoCierre = motivo;
            _sesion = null;
            SecureStorage.Default.Remove(ClaveSesion);
            Cambio?.Invoke();
        }
    }
}
