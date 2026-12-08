using Boardy.MAUI.Modelos;

namespace Boardy.MAUI.Servicios
{
    /// <summary>
    /// Inicio de sesión, registro y cierre de sesión de la app.
    /// </summary>
    public class AutenticacionServicio
    {
        private readonly ApiCliente _api;
        private readonly SesionServicio _sesion;

        public AutenticacionServicio(ApiCliente api, SesionServicio sesion)
        {
            _api = api;
            _sesion = sesion;
        }

        // POST api/autenticacion/inicio-sesion: si sale bien, guarda la sesión en el dispositivo.
        public Task<ResultadoApi> IniciarSesionAsync(IniciarSesionDto dto) =>
            AbrirSesionAsync(_api.PostAsync<SesionDto>("api/autenticacion/inicio-sesion", dto));

        // POST api/autenticacion/registro: crea la cuenta y deja la sesión iniciada.
        public Task<ResultadoApi> RegistrarAsync(RegistrarUsuarioDto dto) =>
            AbrirSesionAsync(_api.PostAsync<SesionDto>("api/autenticacion/registro", dto));

        // Borra la sesión del dispositivo; el layout detecta el cambio y vuelve al login.
        public void CerrarSesion() => _sesion.Cerrar();

        // Ejecuta la llamada y, si devolvió una sesión (token + perfil), la guarda con SesionServicio.
        private async Task<ResultadoApi> AbrirSesionAsync(Task<ResultadoApi<SesionDto>> llamada)
        {
            var resultado = await llamada;
            if (resultado.Exito)
            {
                await _sesion.IniciarAsync(resultado.Datos!);
            }

            return resultado;
        }
    }
}
