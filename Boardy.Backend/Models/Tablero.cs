using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace Boardy.Backend.Models
{
    /// <summary>
    /// Tablero de trabajo: agrupa listas, tareas, miembros, etiquetas y estados. Tiene un único propietario.
    /// </summary>
    public class Tablero : AuditableEntity
    {
        public int TableroId { get; set; }

        [Required(ErrorMessage = "El nombre es obligatorio")]
        [Display(Name = "Nombre")]
        [StringLength(150, ErrorMessage = "El {0} no puede superar los {1} caracteres.")]
        public string Nombre { get; set; } = string.Empty;

        [Display(Name = "Descripción")]
        [StringLength(1000, ErrorMessage = "El {0} no puede superar los {1} caracteres.")]
        public string Descripcion { get; set; } = string.Empty;

        // true: Kanban (cada lista tiene un estado). false o null: esquema libre.
        public bool? EsKanban { get; set; }

        public string PropietarioId { get; set; } = null!;

        public Usuario Propietario { get; set; } = null!;

        public ICollection<ListaTarea> ListasTarea { get; set; } = new List<ListaTarea>();

        public ICollection<EstadoTarea> Estados { get; set; } = new List<EstadoTarea>();

        public ICollection<Etiqueta> Etiquetas { get; set; } = new List<Etiqueta>();

        public ICollection<TableroMiembro> Miembros { get; set; } = new List<TableroMiembro>();

        public ICollection<InvitacionTablero> Invitaciones { get; set; } = new List<InvitacionTablero>();
    }
}
