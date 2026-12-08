using System.ComponentModel.DataAnnotations;

namespace Boardy.Backend.Comun
{
    /// <summary>
    /// Validación propia para fechas (se usa en la fecha de vencimiento de las tareas): rechaza años fuera
    /// de 2000–2100. Evita guardar una fecha tipeada a medias (ej. año 0026) que SQL Server rechazaría
    /// o que rompería el orden por vencimiento. Una fecha vacía es válida: el vencimiento es opcional.
    /// </summary>
    [AttributeUsage(AttributeTargets.Property)]
    public class FechaRazonableAttribute : ValidationAttribute
    {
        public const int AnioMinimo = 2000;
        public const int AnioMaximo = 2100;

        public FechaRazonableAttribute()
        {
            ErrorMessage = "La fecha de {0} debe estar entre los años 2000 y 2100.";
        }

        // Válido si no es una fecha (null) o si su año está dentro del rango.
        public override bool IsValid(object? value)
        {
            return value is not DateTime fecha || (fecha.Year >= AnioMinimo && fecha.Year <= AnioMaximo);
        }
    }
}
