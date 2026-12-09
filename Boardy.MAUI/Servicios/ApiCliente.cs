using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Boardy.MAUI.Servicios
{
    /// <summary>
    /// Cliente HTTP de la API: punto único por donde pasan todas las llamadas de la app.
    ///   - Arma la URL con la dirección del servidor elegida en la pantalla "Servidor".
    ///   - Agrega el JWT en el header Authorization: Bearer.
    ///   - Serializa a JSON con los mismos ajustes que el backend (camelCase, enums como texto).
    ///   - Traduce los errores (ProblemDetails) a un mensaje legible para mostrar.
    ///   - Cierra la sesión y vuelve al login si el backend responde 401 o no responde.
    /// </summary>
    public class ApiCliente
    {
        // Mismo formato JSON que el backend: nombres en camelCase y enums como texto.
        public static readonly JsonSerializerOptions OpcionesJson = new(JsonSerializerDefaults.Web)
        {
            Converters = { new JsonStringEnumConverter() }
        };

        private readonly HttpClient _http;
        private readonly SesionServicio _sesion;

        public ApiCliente(HttpClient http, SesionServicio sesion)
        {
            _http = http;
            _sesion = sesion;
        }

        // Atajos por verbo HTTP: todos terminan en EnviarAsync.
        public Task<ResultadoApi<T>> GetAsync<T>(string url) =>
            EnviarAsync<T>(new HttpRequestMessage(HttpMethod.Get, url));

        public Task<ResultadoApi<T>> PostAsync<T>(string url, object? cuerpo = null) =>
            EnviarAsync<T>(ConCuerpo(HttpMethod.Post, url, cuerpo));

        public Task<ResultadoApi<T>> PutAsync<T>(string url, object? cuerpo = null) =>
            EnviarAsync<T>(ConCuerpo(HttpMethod.Put, url, cuerpo));

        public async Task<ResultadoApi> PostAsync(string url, object? cuerpo = null) =>
            await EnviarAsync<object>(ConCuerpo(HttpMethod.Post, url, cuerpo));

        public async Task<ResultadoApi> PutAsync(string url, object? cuerpo = null) =>
            await EnviarAsync<object>(ConCuerpo(HttpMethod.Put, url, cuerpo));

        public async Task<ResultadoApi> DeleteAsync(string url) =>
            await EnviarAsync<object>(new HttpRequestMessage(HttpMethod.Delete, url));

        // Envía un archivo como multipart/form-data (foto de perfil).
        public Task<ResultadoApi<T>> PutArchivoAsync<T>(string url, Stream contenido, string nombreArchivo, string campo)
        {
            var formulario = new MultipartFormDataContent { { new StreamContent(contenido), campo, nombreArchivo } };
            return EnviarAsync<T>(new HttpRequestMessage(HttpMethod.Put, url) { Content = formulario });
        }

        // Arma una request con el cuerpo serializado a JSON.
        private static HttpRequestMessage ConCuerpo(HttpMethod metodo, string url, object? cuerpo) => new(metodo, url)
        {
            Content = cuerpo is null ? null : JsonContent.Create(cuerpo, cuerpo.GetType(), options: OpcionesJson)
        };

        // Envía la request y la convierte en un ResultadoApi<T> (único punto de la app que usa la red).
        //   - T: tipo esperado en la respuesta; T = object cuando la llamada no devuelve datos.
        //   - Nunca lanza excepciones: la pantalla solo mira Exito / Error.
        private async Task<ResultadoApi<T>> EnviarAsync<T>(HttpRequestMessage solicitud)
        {
            // 1. URL: ruta relativa ("api/tableros/5") + URL base guardada en Preferences.
            //    Se resuelve en cada llamada porque el servidor se puede cambiar desde la pantalla "Servidor".
            solicitud.RequestUri = new Uri(new Uri(ConfiguracionApi.UrlBase), solicitud.RequestUri!.OriginalString);

            // 2. Token: si hay sesión se adjunta el JWT como "Authorization: Bearer".
            //    La app no lo valida: lo valida el backend (firma, vencimiento, usuario activo, sello).
            if (_sesion.Token is not null)
            {
                solicitud.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _sesion.Token);
            }

            HttpResponseMessage respuesta;

            // 3. Envío: solo se atrapan los casos sin respuesta HTTP.
            //    - HttpRequestException: servidor caído o sin internet.
            //    - TaskCanceledException: timeout de 10 s (MauiProgram).
            //    - Un 4xx/5xx no es excepción: se trata en el paso 4.
            try
            {
                respuesta = await _http.SendAsync(solicitud);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                const string sinConexion = "No se pudo conectar con el servidor. Revisá tu conexión o cambiá la URL del servidor.";

                // Con sesión: se cierra y se vuelve al login, donde está "Cambiar servidor".
                if (_sesion.Token is not null)
                {
                    _sesion.Cerrar(sinConexion);
                }

                return ResultadoApi<T>.Fallo(sinConexion);
            }

            // 4. Respuesta ("using" libera la conexión al terminar).
            using (respuesta)
            {
                // 2xx → éxito; se deserializa a T salvo que sea 204 o que T sea object.
                if (respuesta.IsSuccessStatusCode)
                {
                    var datos = respuesta.StatusCode == HttpStatusCode.NoContent || typeof(T) == typeof(object)
                        ? default
                        : await respuesta.Content.ReadFromJsonAsync<T>(OpcionesJson);
                    return ResultadoApi<T>.Ok(datos);
                }

                // 401 con sesión → token vencido o invalidado (cambio de contraseña, cuenta desactivada): se cierra la sesión.
                // 401 sin sesión → login fallido: sigue como error común.
                if (respuesta.StatusCode == HttpStatusCode.Unauthorized && _sesion.Token is not null)
                {
                    const string sesionVencida = "Tu sesión venció. Iniciá sesión de nuevo.";
                    _sesion.Cerrar(sesionVencida);
                    return ResultadoApi<T>.Fallo(sesionVencida);
                }

                // Otro error (400, 403, 404, 409, 500) → mensaje del ProblemDetails del backend.
                return ResultadoApi<T>.Fallo(await LeerErrorAsync(respuesta));
            }
        }

        // Extrae el mensaje de error de la respuesta: primero los errores de validación por campo,
        // después el "detail" de ProblemDetails, y si no hay cuerpo, un mensaje según el código HTTP.
        private static async Task<string> LeerErrorAsync(HttpResponseMessage respuesta)
        {
            try
            {
                var problema = await respuesta.Content.ReadFromJsonAsync<DetalleProblema>(OpcionesJson);

                if (problema?.Errors is { Count: > 0 })
                {
                    return string.Join(" ", problema.Errors.Values.SelectMany(m => m));
                }

                if (!string.IsNullOrWhiteSpace(problema?.Detail))
                {
                    return problema.Detail;
                }
            }
            catch (JsonException)
            {
                // Respuesta sin cuerpo JSON (por ejemplo un 403 vacío): se usa el mensaje por código.
            }

            return respuesta.StatusCode switch
            {
                HttpStatusCode.Forbidden => "No tenés permiso para realizar esta acción.",
                HttpStatusCode.NotFound => "No se encontró lo que buscabas.",
                _ => "Ocurrió un error inesperado. Probá de nuevo."
            };
        }

        // Forma mínima de un ProblemDetails (errores por campo y detalle general).
        private class DetalleProblema
        {
            public string? Detail { get; set; }

            public Dictionary<string, string[]>? Errors { get; set; }
        }
    }
}
