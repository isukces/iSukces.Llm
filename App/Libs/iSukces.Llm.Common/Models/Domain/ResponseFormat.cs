using iSukces.Llm.Common.Schema;

namespace iSukces.Llm.Common.Domain;

/// <summary>
///     Rodzaj oczekiwanej odpowiedzi. Opis jest niezależny od protokołu transportowego.
/// </summary>
public enum ResponseFormatKind
{
    /// <summary>
    ///     Odpowiedź w postaci zwykłego tekstu.
    /// </summary>
    Text,

    /// <summary>
    ///     Odpowiedź w postaci obiektu JSON opisanego schematem.
    /// </summary>
    JsonSchema
}

/// <summary>
///     Żądanie odpowiedzi strukturalnej. Schemat pozostaje typem z modułu <c>Schema</c>.
///     Opis jest neutralny wobec protokołu - sposób przesłania go do hosta ustala adapter.
/// </summary>
public sealed class ResponseFormat
{
    public ResponseFormat(JSchema schema, bool strict = true, string? name = null)
    {
        Schema = schema ?? throw new ArgumentNullException(nameof(schema));
        Strict = strict;
        Name   = string.IsNullOrWhiteSpace(name) ? DefaultSchemaName : name.Trim();
    }

    /// <summary>
    ///     Nazwa schematu przekazywana hostowi. Hosty wymagające nazwy schematu używają tej wartości.
    /// </summary>
    public const string DefaultSchemaName = "my_schema";

    /// <summary>
    ///     Rodzaj oczekiwanej odpowiedzi.
    /// </summary>
    public ResponseFormatKind Kind => ResponseFormatKind.JsonSchema;

    /// <summary>
    ///     Schemat oczekiwanej odpowiedzi.
    /// </summary>
    public JSchema Schema { get; }

    /// <summary>
    ///     Informacja, czy host ma wymuszać ścisłe dopasowanie do schematu.
    /// </summary>
    public bool Strict { get; }

    /// <summary>
    ///     Nazwa schematu.
    /// </summary>
    public string Name { get; }
}
