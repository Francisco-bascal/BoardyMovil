using System.ComponentModel.DataAnnotations;

namespace Boardy.MAUI.Modelos
{
    /// <summary>
    /// Copia de los DTOs del backend (mismos nombres y validaciones). En la app, las validaciones se
    /// ejecutan en el formulario (DataAnnotationsValidator) antes de enviar; el backend las repite igual.
    /// DTOs de comentarios de una tarea.
    /// </summary>
    // Respuesta: un comentario con el nombre de su autor.
    public class ComentarioDto
    {
        public int ComentarioId { get; set; }

        public string Contenido { get; set; } = string.Empty;

        public DateTime FechaCreacion { get; set; }

        public string UsuarioId { get; set; } = string.Empty;

        public string UsuarioNombre { get; set; } = string.Empty;
    }

    // Entrada para comentar una tarea (el autor es el usuario del token).
    public class CrearComentarioDto
    {
        // Validación: obligatorio, máximo 2000 caracteres.
        [Required(ErrorMessage = "El contenido es obligatorio")]
        [StringLength(2000, ErrorMessage = "El contenido no puede superar los {1} caracteres.")]
        [Display(Name = "Contenido")]
        public string Contenido { get; set; } = string.Empty;
    }
}
