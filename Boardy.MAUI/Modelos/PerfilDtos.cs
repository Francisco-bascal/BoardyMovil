using System.ComponentModel.DataAnnotations;

namespace Boardy.MAUI.Modelos
{
    /// <summary>
    /// Copia de los DTOs del backend (mismos nombres y validaciones). En la app, las validaciones se
    /// ejecutan en el formulario (DataAnnotationsValidator) antes de enviar; el backend las repite igual.
    /// DTOs del perfil del usuario autenticado y de la búsqueda de usuarios.
    /// </summary>
    // Respuesta: los datos del usuario autenticado.
    public class PerfilDto
    {
        public string UsuarioId { get; set; } = string.Empty;

        public string Nombre { get; set; } = string.Empty;

        public string Apellido { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        public string? FotoPerfil { get; set; }

        // true si tiene el rol global Administrador: la app muestra la pestaña Panel.
        public bool EsAdministrador { get; set; }
    }

    // Entrada: el usuario edita sus propios datos.
    public class ActualizarPerfilDto
    {
        // Validación: obligatorio, máximo 50 caracteres.
        [Required(ErrorMessage = "El nombre es obligatorio")]
        [StringLength(50, ErrorMessage = "El nombre no puede superar los {1} caracteres.")]
        public string Nombre { get; set; } = string.Empty;

        // Validación: obligatorio, máximo 50 caracteres.
        [Required(ErrorMessage = "El apellido es obligatorio")]
        [StringLength(50, ErrorMessage = "El apellido no puede superar los {1} caracteres.")]
        public string Apellido { get; set; } = string.Empty;

        // Validación: obligatorio y con formato de correo; único (lo valida Identity).
        [Required(ErrorMessage = "El correo electrónico es obligatorio")]
        [EmailAddress(ErrorMessage = "El correo electrónico no es válido")]
        public string Email { get; set; } = string.Empty;
    }

    // Entrada: el usuario cambia su propia contraseña.
    public class CambiarContrasenaDto
    {
        // Validación: obligatoria. Identity verifica que sea la contraseña actual.
        [Required(ErrorMessage = "La contraseña actual es obligatoria")]
        public string ContrasenaActual { get; set; } = string.Empty;

        // Validación: obligatorio, entre 6 y 100 caracteres, más las reglas de Identity
        // (mayúscula, minúscula, número y símbolo).
        [Required(ErrorMessage = "La nueva contraseña es obligatoria")]
        [StringLength(100, MinimumLength = 6, ErrorMessage = "La contraseña debe tener entre {2} y {1} caracteres.")]
        public string ContrasenaNueva { get; set; } = string.Empty;

        // Validación: obligatorio y debe ser igual a ContrasenaNueva ([Compare]).
        [Required(ErrorMessage = "Repetí la nueva contraseña")]
        [Compare(nameof(ContrasenaNueva), ErrorMessage = "Las contraseñas no coinciden.")]
        public string ConfirmarContrasenaNueva { get; set; } = string.Empty;
    }

    // Respuesta: un usuario encontrado al buscar para invitar.
    public class UsuarioBusquedaDto
    {
        public string UsuarioId { get; set; } = string.Empty;

        public string NombreCompleto { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        public string? FotoPerfil { get; set; }
    }
}
