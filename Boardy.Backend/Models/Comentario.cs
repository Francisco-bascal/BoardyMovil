using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace Boardy.Backend.Models
{
    /// <summary>
    /// Comentario de un miembro en una tarea. Los atributos de las entidades definen el tamaño de las columnas
    /// en la base (StringLength → nvarchar(n)); la validación de lo que envía el usuario está en los DTOs.
    /// </summary>
    public class Comentario : AuditableEntity
    {
        public int ComentarioId { get; set; }

        [Required(ErrorMessage = "El contenido es obligatorio")]
        [Display(Name = "Contenido")]
        [StringLength(2000, ErrorMessage = "El {0} no puede superar los {1} caracteres.")]
        public string Contenido { get; set; } = string.Empty;

        public string UsuarioId { get; set; } = null!;

        public Usuario Usuario { get; set; } = null!;

        public int TareaId { get; set; }

        public Tarea Tarea { get; set; } = null!;
    }
}
