using System.ComponentModel.DataAnnotations;

namespace Boardy.MAUI.Modelos
{
    /// <summary>
    /// Copia de los DTOs del backend (mismos nombres y validaciones). En la app, las validaciones se
    /// ejecutan en el formulario (DataAnnotationsValidator) antes de enviar; el backend las repite igual.
    /// DTOs de listas (columnas) de un tablero.
    /// </summary>
    // Respuesta: una lista con su estado (si el tablero es Kanban).
    public class ListaTareaDto
    {
        public int ListaTareaId { get; set; }

        public string Nombre { get; set; } = string.Empty;

        public string Descripcion { get; set; } = string.Empty;

        public int Orden { get; set; }

        public int TableroId { get; set; }

        // null en tableros de esquema libre.
        public int? EstadoTareaId { get; set; }

        public string EstadoNombre { get; set; } = string.Empty;
    }

    // Entrada para crear una lista (el tablero viene en la URL).
    public class CrearListaTareaDto
    {
        // Validación: obligatorio, máximo 150 caracteres.
        [Required(ErrorMessage = "El nombre es obligatorio")]
        [StringLength(150, ErrorMessage = "El nombre no puede superar los {1} caracteres.")]
        [Display(Name = "Nombre")]
        public string Nombre { get; set; } = string.Empty;

        // Validación: opcional, máximo 1000 caracteres.
        [StringLength(1000, ErrorMessage = "La descripción no puede superar los {1} caracteres.")]
        [Display(Name = "Descripción")]
        public string Descripcion { get; set; } = string.Empty;

        // Opcional en el DTO porque depende del esquema; ListaTareaService lo valida:
        //   - Kanban: obligatorio, del mismo tablero y que ninguna otra lista lo use.
        //   - Libre: se ignora (las listas no tienen estado).
        [Display(Name = "Estado de las tareas")]
        public int? EstadoTareaId { get; set; }
    }

    // Editar usa las mismas reglas que crear.
    public class ActualizarListaTareaDto : CrearListaTareaDto
    {
    }
}
