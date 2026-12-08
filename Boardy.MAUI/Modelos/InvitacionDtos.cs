using System.ComponentModel.DataAnnotations;

namespace Boardy.MAUI.Modelos
{
    /// <summary>
    /// Copia de los DTOs del backend (mismos nombres y validaciones). En la app, las validaciones se
    /// ejecutan en el formulario (DataAnnotationsValidator) antes de enviar; el backend las repite igual.
    /// DTOs de invitaciones a tableros.
    /// </summary>
    // Respuesta: una invitación con los nombres del tablero, quien invita y el invitado.
    public class InvitacionTableroDto
    {
        public int InvitacionTableroId { get; set; }

        public int TableroId { get; set; }

        public string TableroNombre { get; set; } = string.Empty;

        public string UsuarioInvitadorNombre { get; set; } = string.Empty;

        public string UsuarioInvitadoNombre { get; set; } = string.Empty;

        public string Mensaje { get; set; } = string.Empty;

        public EstadoInvitacion Estado { get; set; }

        public DateTime FechaInvitacion { get; set; }
    }

    // Entrada para invitar a un usuario por su correo.
    public class CrearInvitacionDto
    {
        // Validación: obligatorio y con formato de correo. Que exista un usuario activo con ese correo,
        // que no sea ya miembro y que no tenga otra invitación pendiente lo valida InvitacionService.
        [Required(ErrorMessage = "El correo electrónico es obligatorio")]
        [EmailAddress(ErrorMessage = "El correo electrónico no es válido")]
        [Display(Name = "Correo electrónico")]
        public string Email { get; set; } = string.Empty;

        // Validación: opcional, máximo 1000 caracteres.
        [StringLength(1000, ErrorMessage = "El mensaje no puede superar los {1} caracteres.")]
        [Display(Name = "Mensaje")]
        public string Mensaje { get; set; } = string.Empty;
    }
}
