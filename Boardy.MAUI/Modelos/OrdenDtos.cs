using System.ComponentModel.DataAnnotations;

namespace Boardy.MAUI.Modelos
{
    /// <summary>
    /// Copia de los DTOs del backend (mismos nombres y validaciones). En la app, las validaciones se
    /// ejecutan en el formulario (DataAnnotationsValidator) antes de enviar; el backend las repite igual.
    /// DTO para cambiar la posición de una lista dentro del tablero.
    /// </summary>
    public class ReordenarDto
    {
        // Validación: mayor o igual a 1. Si supera la cantidad de listas, la lista queda última.
        [Range(1, int.MaxValue, ErrorMessage = "La posición debe ser mayor o igual a 1.")]
        [Display(Name = "Posición")]
        public int NuevoOrden { get; set; }
    }
}
