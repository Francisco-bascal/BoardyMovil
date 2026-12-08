namespace Boardy.Backend.Comun
{
    /// <summary>
    /// Resultado de una operación de negocio. Los servicios no lanzan excepciones para los errores
    /// esperados (no existe, no tiene permiso, dato inválido, regla de negocio): devuelven un resultado
    /// fallido con su tipo. Así no dependen de ASP.NET ni de códigos HTTP; el controlador traduce
    /// el resultado a HTTP en ControladorApiBase.Responder (200/204, 400, 403, 404).
    /// </summary>
    public class ResultadoOperacion
    {
        // true si la operación se completó.
        public bool Exito { get; protected init; }

        // Falló porque el registro no existe → 404.
        public bool NoEncontrado { get; protected init; }

        // Falló por una regla de permisos propia del servicio (ej. solo el autor borra su comentario) → 403.
        public bool SinPermiso { get; protected init; }

        // Mensaje para mostrar al usuario (de éxito o de error).
        public string? Mensaje { get; protected init; }

        // Errores asociados a un campo del formulario (campo → mensaje) → 400 con formato de validación.
        public IReadOnlyDictionary<string, string> Errores { get; protected init; } =
            new Dictionary<string, string>();

        // Fábricas: la forma de crear un resultado es siempre con estos métodos, así queda claro el tipo.
        public static ResultadoOperacion Exitoso(string? mensaje = null) =>
            new() { Exito = true, Mensaje = mensaje };

        // Error de regla de negocio general (no ligado a un campo) → 400.
        public static ResultadoOperacion Fallo(string mensaje) =>
            new() { Mensaje = mensaje };

        // Error de un campo concreto (se muestra debajo de ese campo en el formulario) → 400.
        public static ResultadoOperacion Fallo(string campo, string mensaje) =>
            new() { Errores = new Dictionary<string, string> { [campo] = mensaje } };

        public static ResultadoOperacion NoExiste(string mensaje) =>
            new() { NoEncontrado = true, Mensaje = mensaje };

        public static ResultadoOperacion Prohibido(string mensaje) =>
            new() { SinPermiso = true, Mensaje = mensaje };
    }

    // Variante con datos: al tener éxito devuelve el DTO resultante (nunca una entidad de EF).
    public class ResultadoOperacion<T> : ResultadoOperacion
    {
        public T? Datos { get; private init; }

        public static ResultadoOperacion<T> Exitoso(T datos, string? mensaje = null) =>
            new() { Exito = true, Datos = datos, Mensaje = mensaje };

        public static new ResultadoOperacion<T> Fallo(string mensaje) =>
            new() { Mensaje = mensaje };

        public static new ResultadoOperacion<T> Fallo(string campo, string mensaje) =>
            new() { Errores = new Dictionary<string, string> { [campo] = mensaje } };

        public static new ResultadoOperacion<T> NoExiste(string mensaje) =>
            new() { NoEncontrado = true, Mensaje = mensaje };

        public static new ResultadoOperacion<T> Prohibido(string mensaje) =>
            new() { SinPermiso = true, Mensaje = mensaje };
    }
}
