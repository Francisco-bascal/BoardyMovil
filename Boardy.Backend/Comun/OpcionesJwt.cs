namespace Boardy.Backend.Comun
{
    /// <summary>
    /// Configuración del JWT, leída de la sección "Jwt" de appsettings. En producción la clave se pasa
    /// por variable de entorno (Jwt__Clave) para no dejarla en el repositorio.
    /// </summary>
    public class OpcionesJwt
    {
        public const string Seccion = "Jwt";

        // Claim donde viaja el sello de seguridad del usuario: si en la base cambia, el token deja de valer.
        public const string ClaimSelloSeguridad = "sello";

        // Quién emite el token (esta API) y para quién es (la app): se validan en cada request.
        public string Emisor { get; set; } = string.Empty;

        public string Audiencia { get; set; } = string.Empty;

        // Clave simétrica con la que se firma el token: al menos 32 caracteres (lo exige Program.cs).
        public string Clave { get; set; } = string.Empty;

        // Vigencia del token: pasado este tiempo, la app vuelve a pedir inicio de sesión.
        public int DuracionHoras { get; set; } = 8;
    }
}
