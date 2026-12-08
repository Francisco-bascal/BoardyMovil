using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;

namespace Boardy.Backend.Comun
{
    /// <summary>
    /// Traducción de los mensajes de validación al español (se registra en Program.cs).
    ///   - MensajesValidacionEsProvider: para los atributos de los DTOs ([Required], [StringLength], etc.)
    ///     que no traen su propio ErrorMessage. Los que sí lo traen se respetan.
    ///   - MensajesBindingEs: para errores de "binding", que ocurren antes de validar (ej. llega texto
    ///     donde se esperaba un número, o falta el cuerpo de la request).
    /// En los mensajes, {0} es el nombre del campo, {1} y {2} los límites del atributo.
    /// </summary>
    public class MensajesValidacionEsProvider : IValidationMetadataProvider
    {
        // ASP.NET lo llama una vez por cada propiedad de cada DTO al armar sus metadatos de validación.
        public void CreateValidationMetadata(ValidationMetadataProviderContext context)
        {
            foreach (var atributo in context.ValidationMetadata.ValidatorMetadata.OfType<ValidationAttribute>())
            {
                // Si el DTO ya define su mensaje, no se pisa.
                if (!string.IsNullOrEmpty(atributo.ErrorMessage) || atributo.ErrorMessageResourceName is not null)
                {
                    continue;
                }

                atributo.ErrorMessage = atributo switch
                {
                    RequiredAttribute => "El campo {0} es obligatorio.",
                    StringLengthAttribute { MinimumLength: > 0 } => "El campo {0} debe tener entre {2} y {1} caracteres.",
                    StringLengthAttribute => "El campo {0} no puede superar los {1} caracteres.",
                    MinLengthAttribute => "El campo {0} debe tener al menos {1} caracteres.",
                    MaxLengthAttribute => "El campo {0} no puede superar los {1} caracteres.",
                    RangeAttribute => "El campo {0} debe estar entre {1} y {2}.",
                    EmailAddressAttribute => "El campo {0} no es un correo electrónico válido.",
                    PhoneAttribute => "El campo {0} no es un teléfono válido.",
                    UrlAttribute => "El campo {0} no es una URL válida.",
                    CompareAttribute => "El campo {0} y {1} no coinciden.",
                    RegularExpressionAttribute => "El campo {0} no tiene un formato válido.",
                    EnumDataTypeAttribute => "El valor seleccionado para {0} no es válido.",
                    _ => atributo.ErrorMessage
                };
            }
        }
    }

    public static class MensajesBindingEs
    {
        // Mensajes de binding (valores vacíos, tipos inválidos, cuerpo faltante) en español.
        public static void Aplicar(DefaultModelBindingMessageProvider proveedor)
        {
            proveedor.SetValueMustNotBeNullAccessor(_ => "Este campo es obligatorio.");
            proveedor.SetMissingBindRequiredValueAccessor(campo => $"Falta el valor de '{campo}'.");
            proveedor.SetMissingKeyOrValueAccessor(() => "Se requiere un valor.");
            proveedor.SetMissingRequestBodyRequiredValueAccessor(() => "Se requiere un cuerpo de solicitud.");
            proveedor.SetValueIsInvalidAccessor(valor => $"El valor '{valor}' no es válido.");
            proveedor.SetValueMustBeANumberAccessor(campo => $"El campo {campo} debe ser un número.");
            proveedor.SetAttemptedValueIsInvalidAccessor((valor, campo) => $"El valor '{valor}' no es válido para {campo}.");
            proveedor.SetUnknownValueIsInvalidAccessor(campo => $"El valor ingresado no es válido para {campo}.");
            proveedor.SetNonPropertyAttemptedValueIsInvalidAccessor(valor => $"El valor '{valor}' no es válido.");
            proveedor.SetNonPropertyUnknownValueIsInvalidAccessor(() => "El valor ingresado no es válido.");
            proveedor.SetNonPropertyValueMustBeANumberAccessor(() => "El campo debe ser un número.");
        }
    }
}
