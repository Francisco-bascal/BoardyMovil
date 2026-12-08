using System.ComponentModel.DataAnnotations;

namespace Boardy.MAUI.Modelos
{
    /// <summary>
    /// Copia de los DTOs del backend (mismos nombres y validaciones). En la app, las validaciones se
    /// ejecutan en el formulario (DataAnnotationsValidator) antes de enviar; el backend las repite igual.
    /// DTOs de los catálogos de un tablero: estados de tarea, etiquetas y roles de miembro.
    /// </summary>
    // Respuesta: un estado del tablero y cuántas tareas lo usan.
    public class EstadoTareaDto
    {
        public int EstadoTareaId { get; set; }

        public string Nombre { get; set; } = string.Empty;

        public string Descripcion { get; set; } = string.Empty;

        public int CantidadTareas { get; set; }

        // true en Pendiente, En progreso y Finalizada: no se editan ni eliminan.
        public bool EsBase { get; set; }
    }

    // Entrada para crear un estado propio del tablero.
    public class CrearEstadoTareaDto
    {
        // Validación: obligatorio, máximo 100 caracteres. Que no se repita en el tablero lo valida el servicio
        // (y lo garantiza un índice único en la base).
        [Required(ErrorMessage = "El nombre es obligatorio")]
        [StringLength(100, ErrorMessage = "El nombre no puede superar los {1} caracteres.")]
        [Display(Name = "Nombre")]
        public string Nombre { get; set; } = string.Empty;

        // Validación: opcional, máximo 500 caracteres.
        [StringLength(500, ErrorMessage = "La descripción no puede superar los {1} caracteres.")]
        [Display(Name = "Descripción")]
        public string Descripcion { get; set; } = string.Empty;
    }

    // Editar usa las mismas reglas que crear (los estados base no se editan: lo valida el servicio).
    public class ActualizarEstadoTareaDto : CrearEstadoTareaDto
    {
    }

    // Respuesta: una etiqueta del tablero y cuántas tareas la usan.
    public class EtiquetaDto
    {
        public int EtiquetaId { get; set; }

        public string Nombre { get; set; } = string.Empty;

        public string Descripcion { get; set; } = string.Empty;

        public string Color { get; set; } = "#6C757D";

        public int CantidadTareas { get; set; }
    }

    // Entrada para crear una etiqueta del tablero.
    public class CrearEtiquetaDto
    {
        // Validación: obligatorio, máximo 100 caracteres. Único dentro del tablero (servicio + índice único).
        [Required(ErrorMessage = "El nombre es obligatorio")]
        [StringLength(100, ErrorMessage = "El nombre no puede superar los {1} caracteres.")]
        [Display(Name = "Nombre")]
        public string Nombre { get; set; } = string.Empty;

        // Validación: opcional, máximo 500 caracteres.
        [StringLength(500, ErrorMessage = "La descripción no puede superar los {1} caracteres.")]
        [Display(Name = "Descripción")]
        public string Descripcion { get; set; } = string.Empty;

        // Validación: obligatorio y con formato hexadecimal #RRGGBB (ej. #DC3545), validado con expresión regular.
        [Required(ErrorMessage = "El color es obligatorio")]
        [RegularExpression("^#[0-9A-Fa-f]{6}$", ErrorMessage = "El color debe tener el formato hexadecimal #RRGGBB.")]
        [Display(Name = "Color")]
        public string Color { get; set; } = "#6C757D";
    }

    // Editar usa las mismas reglas que crear.
    public class ActualizarEtiquetaDto : CrearEtiquetaDto
    {
    }

    // Respuesta: un rol de tablero del catálogo.
    public class RolMiembroDto
    {
        public int RolMiembroId { get; set; }

        public string Nombre { get; set; } = string.Empty;

        public string Descripcion { get; set; } = string.Empty;

        public int CantidadMiembros { get; set; }
    }
}
