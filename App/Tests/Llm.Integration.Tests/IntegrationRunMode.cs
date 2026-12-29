namespace Llm.Integration.Tests;

/// <summary>
///     Tryb pracy testów integracyjnych. Tryb jest cechą wyłącznie warstwy testowej -
///     biblioteki produkcyjne nie znają odtwarzania ani nagrywania.
/// </summary>
public enum IntegrationRunMode
{
    /// <summary>
    ///     Realne wykonanie - testy łączą się z uruchomionym hostem.
    /// </summary>
    Live = 0,

    /// <summary>
    ///     Odtwarzanie - testy korzystają wyłącznie z nagrań z magazynu.
    /// </summary>
    Replay = 1,

    /// <summary>
    ///     Nagrywanie - testy wykonują realne żądania i zapisują odpowiedzi do magazynu.
    /// </summary>
    Record = 2
}
