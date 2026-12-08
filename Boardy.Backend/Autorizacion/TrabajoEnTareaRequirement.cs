using Microsoft.AspNetCore.Authorization;

namespace Boardy.Backend.Autorizacion
{
    /// <summary>
    /// Requisito "poder trabajar sobre esta tarea": ser Propietario o Administrador del tablero de la tarea,
    /// o ser Operario y estar asignado a ella. No lleva datos; la lógica está en TrabajoEnTareaHandler.
    /// </summary>
    public class TrabajoEnTareaRequirement : IAuthorizationRequirement
    {
    }
}
