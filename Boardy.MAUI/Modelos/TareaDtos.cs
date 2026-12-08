using System.ComponentModel.DataAnnotations;

namespace Boardy.MAUI.Modelos
{
    /// <summary>
    /// Copia de los DTOs del backend (mismos nombres y validaciones). En la app, las validaciones se
    /// ejecutan en el formulario (DataAnnotationsValidator) antes de enviar; el backend las repite igual.
    /// DTOs de tareas: lo que la API devuelve (TareaDto) y lo que recibe para crear, editar, mover
    /// o cambiar el estado. Las validaciones de los DTOs se ejecutan solas al recibir la request ([ApiController]):
    /// si alguna falla, la API responde 400 con el mensaje de cada campo y el servicio ni se llama.
    /// </summary>
    // Respuesta: la tarea con los nombres ya resueltos (lista, tablero, estado), sus etiquetas y responsables.
    public class TareaDto
    {
        public int TareaId { get; set; }

        public string Titulo { get; set; } = string.Empty;

        public string Descripcion { get; set; } = string.Empty;

        // Se completa sola al crear la tarea (AuditableEntity), en UTC.
        public DateTime FechaCreacion { get; set; }

        public DateTime? FechaVencimiento { get; set; }

        public PrioridadTarea Prioridad { get; set; }

        public int Orden { get; set; }

        public int ListaTareaId { get; set; }

        public string ListaNombre { get; set; } = string.Empty;

        public int TableroId { get; set; }

        public string TableroNombre { get; set; } = string.Empty;

        public int EstadoTareaId { get; set; }

        public string EstadoNombre { get; set; } = string.Empty;

        public IReadOnlyList<EtiquetaDto> Etiquetas { get; set; } = new List<EtiquetaDto>();

        public IReadOnlyList<TableroMiembroDto> Miembros { get; set; } = new List<TableroMiembroDto>();
    }

    // Entrada para crear una tarea (la lista viene en la URL).
    public class CrearTareaDto
    {
        // Validación: obligatorio, máximo 200 caracteres.
        [Required(ErrorMessage = "El título es obligatorio")]
        [StringLength(200, ErrorMessage = "El título no puede superar los {1} caracteres.")]
        [Display(Name = "Título")]
        public string Titulo { get; set; } = string.Empty;

        // Validación: opcional, máximo 2000 caracteres.
        [StringLength(2000, ErrorMessage = "La descripción no puede superar los {1} caracteres.")]
        [Display(Name = "Descripción")]
        public string Descripcion { get; set; } = string.Empty;

        // Validación: opcional; si viene, el año debe estar entre 2000 y 2100 ([FechaRazonable]).
        // Se maneja como fecha sin hora (DataType.Date).
        [Display(Name = "Fecha de vencimiento")]
        [DataType(DataType.Date)]
        [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
        [FechaRazonable]
        public DateTime? FechaVencimiento { get; set; }

        // Validación: tiene que ser un valor del enum (Baja, Media, Alta). Por defecto, Media.
        [EnumDataType(typeof(PrioridadTarea), ErrorMessage = "La prioridad seleccionada no es válida.")]
        [Display(Name = "Prioridad")]
        public PrioridadTarea Prioridad { get; set; } = PrioridadTarea.Media;

        // Validación: obligatorio (un id mayor que 0). Que el estado sea DEL MISMO tablero lo valida
        // TareaService (regla de negocio). En Kanban se ignora: la tarea toma el estado de su lista.
        [Display(Name = "Estado")]
        [Required(ErrorMessage = "Debés seleccionar un estado.")]
        [Range(1, int.MaxValue, ErrorMessage = "Debés seleccionar un estado.")]
        public int EstadoTareaId { get; set; }
    }

    // Editar usa las mismas reglas que crear.
    public class ActualizarTareaDto : CrearTareaDto
    {
    }

    // Entrada para mover una tarea a otra lista (o a otra posición de la misma).
    public class MoverTareaDto
    {
        // Validación: obligatorio. Que la lista sea del mismo tablero lo valida TareaService.
        [Range(1, int.MaxValue, ErrorMessage = "Debés seleccionar una lista.")]
        public int ListaTareaId { get; set; }

        // Validación: opcional, mayor o igual a 1. Si no viene, la tarea va al final de la lista.
        [Range(1, int.MaxValue, ErrorMessage = "La posición debe ser mayor o igual a 1.")]
        [Display(Name = "Posición")]
        public int? NuevoOrden { get; set; }
    }

    // Entrada para cambiar el estado de una tarea.
    public class CambiarEstadoTareaDto
    {
        // Validación: obligatorio. En Kanban, cambiar el estado mueve la tarea a la lista de ese estado.
        [Range(1, int.MaxValue, ErrorMessage = "Debés seleccionar un estado.")]
        public int EstadoTareaId { get; set; }
    }
}
