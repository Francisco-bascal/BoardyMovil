using System.ComponentModel.DataAnnotations;

namespace Boardy.MAUI.Modelos
{
    /// <summary>
    /// Copia de los DTOs del backend (mismos nombres y validaciones). En la app, las validaciones se
    /// ejecutan en el formulario (DataAnnotationsValidator) antes de enviar; el backend las repite igual.
    /// DTOs de registro e inicio de sesión, y la sesión (JWT) que devuelve la API.
    /// </summary>
    // Entrada para crear una cuenta (registro propio o alta por un administrador).
    public class RegistrarUsuarioDto
    {
        // Validación: obligatorio, máximo 50 caracteres.
        [Required(ErrorMessage = "El nombre es obligatorio")]
        [StringLength(50, ErrorMessage = "El nombre no puede superar los {1} caracteres.")]
        public string Nombre { get; set; } = string.Empty;

        // Validación: obligatorio, máximo 50 caracteres.
        [Required(ErrorMessage = "El apellido es obligatorio")]
        [StringLength(50, ErrorMessage = "El apellido no puede superar los {1} caracteres.")]
        public string Apellido { get; set; } = string.Empty;

        // Validación: obligatorio y con formato de correo. Es también el nombre de usuario.
        // Que no esté registrado lo valida Identity (RequireUniqueEmail).
        [Required(ErrorMessage = "El correo electrónico es obligatorio")]
        [EmailAddress(ErrorMessage = "El correo electrónico no es válido")]
        public string Email { get; set; } = string.Empty;

        // Validación: obligatorio, entre 6 y 100 caracteres. Además Identity exige al menos una mayúscula,
        // una minúscula, un número y un símbolo.
        [Required(ErrorMessage = "La contraseña es obligatoria")]
        [StringLength(100, MinimumLength = 6, ErrorMessage = "La contraseña debe tener entre {2} y {1} caracteres.")]
        public string Contrasena { get; set; } = string.Empty;

        // Validación: obligatorio y debe ser igual a Contrasena ([Compare]): evita errores de tipeo.
        [Required(ErrorMessage = "Repetí la contraseña")]
        [Compare(nameof(Contrasena), ErrorMessage = "Las contraseñas no coinciden.")]
        public string ConfirmarContrasena { get; set; } = string.Empty;
    }

    // Entrada para iniciar sesión.
    public class IniciarSesionDto
    {
        // Validación: obligatorio y con formato de correo.
        [Required(ErrorMessage = "El correo electrónico es obligatorio")]
        [EmailAddress(ErrorMessage = "El correo electrónico no es válido")]
        public string Email { get; set; } = string.Empty;

        // Validación: obligatoria. Acá no se validan reglas de formato: solo se compara con la guardada.
        [Required(ErrorMessage = "La contraseña es obligatoria")]
        public string Contrasena { get; set; } = string.Empty;
    }

    // Respuesta al iniciar sesión o registrarse: el token y los datos del usuario.
    public class SesionDto
    {
        // JWT que la app envía en cada request (header Authorization: Bearer ...).
        public string Token { get; set; } = string.Empty;

        // Momento (UTC) en que vence el token.
        public DateTime Expiracion { get; set; }

        public PerfilDto Usuario { get; set; } = new();
    }
}
