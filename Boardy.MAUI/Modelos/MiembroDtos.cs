using System.ComponentModel.DataAnnotations;

namespace Boardy.MAUI.Modelos
{
    /// <summary>
    /// Copia de los DTOs del backend (mismos nombres y validaciones). En la app, las validaciones se
    /// ejecutan en el formulario (DataAnnotationsValidator) antes de enviar; el backend las repite igual.
    /// DTOs de miembros de un tablero.
    /// </summary>
    // Respuesta: un miembro con sus datos y su rol en el tablero.
    public class TableroMiembroDto
    {
        public int TableroMiembroId { get; set; }

        public string UsuarioId { get; set; } = string.Empty;

        public string NombreCompleto { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        public bool EsPropietario { get; set; }

        public string? FotoPerfil { get; set; }

        public IReadOnlyList<RolMiembroDto> Roles { get; set; } = new List<RolMiembroDto>();
    }

    // Entrada para agregar directamente un miembro (por correo) con un rol.
    public class AgregarMiembroDto
    {
        // Validación: obligatorio y con formato de correo. Que sea un usuario activo y no miembro lo valida el servicio.
        [Required(ErrorMessage = "El correo electrónico es obligatorio")]
        [EmailAddress(ErrorMessage = "El correo electrónico no es válido")]
        [Display(Name = "Correo electrónico")]
        public string Email { get; set; } = string.Empty;

        // Validación: obligatorio. Que exista y no sea Propietario lo valida el servicio.
        [Range(1, int.MaxValue, ErrorMessage = "Debés seleccionar un rol.")]
        [Display(Name = "Rol")]
        public int RolMiembroId { get; set; }
    }

    // Entrada para cambiar el rol de un miembro.
    public class AsignarRolDto
    {
        // Validación: obligatorio. Que exista, no sea Propietario y sea distinto del actual lo valida el servicio.
        [Range(1, int.MaxValue, ErrorMessage = "Debés seleccionar un rol.")]
        public int RolMiembroId { get; set; }
    }
}
