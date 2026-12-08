using System.ComponentModel.DataAnnotations;

namespace Boardy.MAUI.Modelos
{
    /// <summary>
    /// Copia de los DTOs del backend (mismos nombres y validaciones). En la app, las validaciones se
    /// ejecutan en el formulario (DataAnnotationsValidator) antes de enviar; el backend las repite igual.
    /// DTOs de tableros.
    /// </summary>
    // Respuesta: un tablero en el listado "Mis tableros".
    public class TableroDto
    {
        public int TableroId { get; set; }

        public string Nombre { get; set; } = string.Empty;

        public string Descripcion { get; set; } = string.Empty;

        public DateTime FechaCreacion { get; set; }

        // Esquema elegido al crear el tablero: Kanban (cada lista es un estado) o libre.
        public bool EsKanban { get; set; }
    }

    // Respuesta: el detalle de un tablero, con el rol del usuario que lo consulta.
    public class TableroDetalleDto
    {
        public int TableroId { get; set; }

        public string Nombre { get; set; } = string.Empty;

        public string Descripcion { get; set; } = string.Empty;

        public string PropietarioNombre { get; set; } = string.Empty;

        public bool EsPropietario { get; set; }

        public bool EsKanban { get; set; }

        // Rol del usuario actual en el tablero; la app lo usa para mostrar u ocultar acciones.
        // El backend vuelve a validar cada acción con las políticas: ocultar un botón no es la seguridad.
        public string RolUsuario { get; set; } = string.Empty;
    }

    // Entrada para crear un tablero (el propietario es el usuario del token).
    public class CrearTableroDto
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

        // Solo se usa al crear: true = Kanban, false = libre. El esquema no cambia después.
        [Display(Name = "Esquema")]
        public bool EsKanban { get; set; } = true;
    }

    // Editar usa las mismas reglas que crear (el esquema se ignora: no cambia después de crear).
    public class ActualizarTableroDto : CrearTableroDto
    {
    }
}
