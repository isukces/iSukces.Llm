namespace iSukces.Llm.Common.Recordings;

/// <summary>
///     Poziom świeżości nagrania. Wiek nagrania jest informacją o świeżości dowodu,
///     a nie kryterium poprawności - dlatego poziom nie przesądza o tym, czy nagranie
///     nadaje się do odtwarzania.
/// </summary>
public enum LlmRecordingFreshnessLevel
{
    /// <summary>
    ///     Nagranie powstało niedawno i mieści się w granicach świeżego progu.
    /// </summary>
    Fresh = 0,

    /// <summary>
    ///     Nagranie przekroczyło próg świeżości, ale nie przekroczyło progu przeterminowania.
    /// </summary>
    Aging = 1,

    /// <summary>
    ///     Nagranie przekroczyło próg przeterminowania i warto je odświeżyć.
    /// </summary>
    Stale = 2
}
