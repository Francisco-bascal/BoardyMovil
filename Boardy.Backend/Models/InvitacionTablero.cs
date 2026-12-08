namespace Boardy.Backend.Models
{
    /// <summary>
    /// Invitación para unirse a un tablero: quién invita, a quién, con qué mensaje y en qué estado está.
    /// </summary>
    public class InvitacionTablero
    {
        public int InvitacionTableroId { get; set; }

        public DateTime FechaInvitacion { get; set; }

        public string Mensaje { get; set; } = string.Empty;

        public EstadoInvitacion Estado { get; set; } = EstadoInvitacion.Pendiente;

        public string UsuarioInvitadoId { get; set; } = null!;

        public Usuario UsuarioInvitado { get; set; } = null!;

        public string UsuarioInvitadorId { get; set; } = null!;

        public Usuario UsuarioInvitador { get; set; } = null!;

        public int TableroId { get; set; }

        public Tablero Tablero { get; set; } = null!;
    }
}
