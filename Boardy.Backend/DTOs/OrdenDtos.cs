using System.ComponentModel.DataAnnotations;

namespace Boardy.Backend.DTOs
{
    /// <summary>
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
