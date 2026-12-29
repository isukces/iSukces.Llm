namespace Llm.Integration.Tests;

/// <summary>
///     Model danych używany w scenariuszu odpowiedzi strukturalnej ze schematem
///     zawierającym referencje <c>$ref</c> do definicji typu <see cref="Region" />.
/// </summary>
public sealed class CityWithRegion
{
    /// <summary>
    ///     Nazwa miasta.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    ///     Liczba mieszkańców miasta.
    /// </summary>
    public int Population { get; set; }

    /// <summary>
    ///     Region, w którym leży miasto.
    /// </summary>
    public Region Region { get; set; } = new();
}
