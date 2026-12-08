namespace Boardy.Backend.Models
{
    /// <summary>
    /// Un error del sistema registrado a través de ILogger. Solo lo consulta el administrador global.
    /// </summary>
    public class RegistroError
    {
        public int RegistroErrorId { get; set; }

        public string Mensaje { get; set; } = string.Empty;

        public string Detalle { get; set; } = string.Empty;

        public string Ruta { get; set; } = string.Empty;

        public string? UsuarioId { get; set; }

        public DateTime Fecha { get; set; }
    }
}
