using System.Text.Json;
using System.Text.Json.Serialization;

namespace Boardy.Backend.Comun
{
    /// <summary>
    /// Conversor JSON: un texto que llega en null se lee como "". Los DTOs usan string no nulo para los
    /// campos opcionales y los servicios hacen Trim() sin chequear null (antes, un null daba error 500).
    /// La validación no se debilita: [Required] sigue rechazando el texto vacío.
    /// </summary>
    public class TextoNuloComoVacioConverter : JsonConverter<string>
    {
        // Hace que el conversor también se llame cuando el valor es null.
        public override bool HandleNull => true;

        public override string Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
            reader.TokenType == JsonTokenType.Null ? string.Empty : reader.GetString()!;

        // Las respuestas conservan null (por ejemplo FotoPerfil sin foto).
        public override void Write(Utf8JsonWriter writer, string? value, JsonSerializerOptions options)
        {
            if (value is null)
            {
                writer.WriteNullValue();
                return;
            }

            writer.WriteStringValue(value);
        }
    }
}
