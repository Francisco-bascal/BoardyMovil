namespace Boardy.MAUI.Servicios
{
    /// <summary>
    /// Dirección del backend. Se elige desde la pantalla "Servidor" y queda guardada en el dispositivo
    /// (Preferences), así la misma app sirve para el emulador, el teléfono por USB o un servidor publicado.
    /// </summary>
    public static class ConfiguracionApi
    {
        private const string ClaveUrl = "boardy_url_api";

        // El emulador de Android ve el localhost de la PC como 10.0.2.2.
#if ANDROID
        public const string UrlPorDefecto = "http://10.0.2.2:5159/";
#else
        public const string UrlPorDefecto = "http://localhost:5159/";
#endif

        // Opciones rápidas de la pantalla de servidor (nombre, URL).
        public static readonly IReadOnlyList<(string Nombre, string Url)> Predefinidas = new[]
        {
            ("Emulador Android (PC local)", "http://10.0.2.2:5159/"),
            ("Teléfono por USB (adb reverse) / Windows", "http://localhost:5159/")
        };

        // URL en uso: la guardada o, si no hay, la de por defecto. Se lee en cada llamada a la API.
        public static string UrlBase => Preferences.Default.Get(ClaveUrl, UrlPorDefecto);

        // Guarda la URL normalizada (con barra final). Devuelve null si no es una URL http/https válida.
        public static string? Guardar(string url)
        {
            var texto = url.Trim();
            if (!texto.EndsWith('/'))
            {
                texto += "/";
            }

            if (!Uri.TryCreate(texto, UriKind.Absolute, out var uri) || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            {
                return null;
            }

            Preferences.Default.Set(ClaveUrl, texto);
            return texto;
        }

        // Convierte una ruta pública del backend (por ejemplo /uploads/x.png) en URL absoluta.
        public static string? UrlArchivo(string? ruta) =>
            string.IsNullOrEmpty(ruta) ? null : UrlBase.TrimEnd('/') + ruta;
    }
}
