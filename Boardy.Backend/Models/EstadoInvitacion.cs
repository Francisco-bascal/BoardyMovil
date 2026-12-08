namespace Boardy.Backend.Models
{
    /// <summary>
    /// Estados posibles de una invitación. Solo se responde o cancela una que esté Pendiente.
    /// </summary>
    public enum EstadoInvitacion
    {
        Pendiente,
        Aceptada,
        Rechazada,
        Cancelada
    }
}
