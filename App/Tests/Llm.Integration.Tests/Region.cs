namespace Llm.Integration.Tests;

/// <summary>
///     Model danych używany w scenariuszu odpowiedzi strukturalnej ze schematem
///     zawierającym referencje <c>$ref</c>. Zagnieżdżony typ powoduje powstanie
///     definicji w schemacie, a więc i referencji.
/// </summary>
public sealed class Region
{
    /// <summary>
    ///     Nazwa regionu.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    ///     Kraj, do którego należy region.
    /// </summary>
    public string Country { get; set; } = string.Empty;
}
