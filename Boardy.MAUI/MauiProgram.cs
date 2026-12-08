using System.Net.Http.Headers;
using Boardy.MAUI.Servicios;
using Microsoft.Extensions.Logging;

namespace Boardy.MAUI
{
    /// <summary>
    /// Arranque de la app MAUI Blazor Hybrid: registra la WebView de Blazor y los servicios de la app.
    /// Todos son Singleton porque en una app móvil hay un único usuario y una única sesión a la vez.
    /// </summary>
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                });

            // La interfaz son componentes Blazor (.razor) dentro de una WebView nativa.
            builder.Services.AddMauiBlazorWebView();

            // Sesión (token + perfil) y el HttpClient compartido para hablar con la API.
            builder.Services.AddSingleton<SesionServicio>();
            builder.Services.AddSingleton(new HttpClient
            {
                // Breve: si el backend no responde en este tiempo, la app vuelve al login.
                Timeout = TimeSpan.FromSeconds(10),
                // Sin esto, ASP.NET Core devuelve los string como texto plano en lugar de JSON.
                DefaultRequestHeaders = { Accept = { new MediaTypeWithQualityHeaderValue("application/json") } }
            });
            // Servicios por área: cada uno envuelve los endpoints de la API que necesita.
            builder.Services.AddSingleton<ApiCliente>();
            builder.Services.AddSingleton<AutenticacionServicio>();
            builder.Services.AddSingleton<TableroServicio>();
            builder.Services.AddSingleton<TareaServicio>();
            builder.Services.AddSingleton<MiembroServicio>();
            builder.Services.AddSingleton<UsuarioServicio>();
            builder.Services.AddSingleton<DialogoServicio>();

            // Solo en desarrollo: herramientas de inspección de la WebView y log de depuración.
#if DEBUG
            builder.Services.AddBlazorWebViewDeveloperTools();
            builder.Logging.AddDebug();
#endif

            return builder.Build();
        }
    }
}
