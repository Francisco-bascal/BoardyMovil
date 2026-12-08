namespace Boardy.Backend.Comun
{
    /// <summary>
    /// Una página de resultados para listados largos (auditoría y log de errores).
    /// </summary>
    public class Pagina<T>
    {
        // Cantidad fija de elementos por página.
        public const int Tamanio = 50;

        public IReadOnlyList<T> Elementos { get; init; } = new List<T>();

        public int Numero { get; init; }

        public int TotalElementos { get; init; }

        // Al menos 1, aunque no haya elementos, para que el cliente muestre "página 1 de 1".
        public int TotalPaginas => Math.Max(1, (int)Math.Ceiling(TotalElementos / (double)Tamanio));
    }
}
