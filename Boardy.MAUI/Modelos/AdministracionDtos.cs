using System.ComponentModel.DataAnnotations;

namespace Boardy.MAUI.Modelos
{
    /// <summary>
    /// Copia de los DTOs del backend (mismos nombres y validaciones). En la app, las validaciones se
    /// ejecutan en el formulario (DataAnnotationsValidator) antes de enviar; el backend las repite igual.
    /// DTOs del panel de administración de la plataforma (solo administrador global):
    /// usuarios, log de errores y registros de auditoría.
    /// </summary>
    // Respuesta: un usuario tal como lo ve el administrador.
    public class UsuarioAdministracionDto
    {
        public string UsuarioId { get; set; } = string.Empty;

        public string Nombre { get; set; } = string.Empty;

        public string Apellido { get; set; } = string.Empty;

        public string NombreCompleto { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        public string? FotoPerfil { get; set; }

        public DateTime FechaRegistro { get; set; }

        // false = desactivado por un administrador (no puede iniciar sesión).
        public bool Activo { get; set; }

        public bool EsAdministrador { get; set; }
    }

    // Entrada: el administrador edita los datos de un usuario y, opcionalmente, su contraseña.
    public class EditarUsuarioDto
    {
        // Validación: obligatorio, máximo 50 caracteres.
        [Required(ErrorMessage = "El nombre es obligatorio")]
        [StringLength(50, ErrorMessage = "El nombre no puede superar los {1} caracteres.")]
        public string Nombre { get; set; } = string.Empty;

        // Validación: obligatorio, máximo 50 caracteres.
        [Required(ErrorMessage = "El apellido es obligatorio")]
        [StringLength(50, ErrorMessage = "El apellido no puede superar los {1} caracteres.")]
        public string Apellido { get; set; } = string.Empty;

        // Validación: obligatorio y con formato de correo. Que no lo use otra cuenta lo valida Identity (RequireUniqueEmail).
        [Required(ErrorMessage = "El correo electrónico es obligatorio")]
        [EmailAddress(ErrorMessage = "El correo electrónico no es válido")]
        public string Email { get; set; } = string.Empty;

        // Validación: opcional. Si viene vacía, la contraseña no cambia. Si viene, entre 6 y 100 caracteres
        // (se usa RegularExpression porque, a diferencia de StringLength, acepta el vacío). Las reglas de
        // mayúscula, minúscula, número y símbolo las valida Identity antes de guardar.
        [RegularExpression("^.{6,100}$", ErrorMessage = "La contraseña debe tener entre 6 y 100 caracteres.")]
        public string? NuevaContrasena { get; set; }

        // Validación: debe ser igual a NuevaContrasena ([Compare]); ambas vacías si no se cambia.
        [Compare(nameof(NuevaContrasena), ErrorMessage = "Las contraseñas no coinciden.")]
        public string? ConfirmarNuevaContrasena { get; set; }
    }

    // Respuesta: una entrada del log de errores.
    public class RegistroErrorDto
    {
        public string Mensaje { get; set; } = string.Empty;

        public string Detalle { get; set; } = string.Empty;

        public string Ruta { get; set; } = string.Empty;

        public string? UsuarioId { get; set; }

        public DateTime Fecha { get; set; }
    }

    // Respuesta: una acción de la auditoría de un tablero.
    public class RegistroAuditoriaDto
    {
        public string UsuarioNombre { get; set; } = string.Empty;

        public string Accion { get; set; } = string.Empty;

        public DateTime Fecha { get; set; }
    }
}
