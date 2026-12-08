namespace Boardy.MAUI.Servicios
{
    /// <summary>
    /// Qué acciones MOSTRAR según el rol del usuario en el tablero (espejo de las políticas del backend).
    /// Solo decide la interfaz: ocultar un botón no es seguridad. El backend vuelve a validar cada
    /// operación con sus políticas y responde 403 si el usuario no tiene permiso.
    /// </summary>
    public static class PermisosTablero
    {
        public const string Propietario = "Propietario";
        public const string Administrador = "Administrador";
        public const string Operario = "Operario";

        // Igual que AdministrarTablero: Propietario o Administrador.
        public static bool PuedeAdministrar(string rol) => rol is Propietario or Administrador;

        // Igual que ColaborarEnTablero: Operario o superior.
        public static bool PuedeColaborar(string rol) => rol is Propietario or Administrador or Operario;

        // Igual que GestionarTablero: solo el Propietario.
        public static bool PuedeGestionar(string rol) => rol == Propietario;
    }
}
