namespace Llm.Integration.Tests;

/// <summary>
///     Rodzaj oczekiwania scenariusza integracyjnego. Opisuje, czego scenariusz
///     dowodzi - dzięki temu definicja scenariusza nie musi powielać logiki testu.
/// </summary>
public enum IntegrationExpectation
{
    /// <summary>
    ///     Host udostępnia listę modeli.
    /// </summary>
    ModelsListed = 0,

    /// <summary>
    ///     Host zwraca odpowiedź tekstową na rozmowę.
    /// </summary>
    ChatResponse = 1,

    /// <summary>
    ///     Model zgłasza wywołanie narzędzia.
    /// </summary>
    ToolCall = 2,

    /// <summary>
    ///     Host zwraca odpowiedź zgodną ze schematem JSON.
    /// </summary>
    StructuredResponse = 3,

    /// <summary>
    ///     Host przesyła odpowiedź strumieniowo.
    /// </summary>
    StreamedResponse = 4,

    /// <summary>
    ///     Nieosiągalny host zgłasza błąd transportu.
    /// </summary>
    TransportError = 5,

    /// <summary>
    ///     Host jawnie odrzuca funkcję, której nie udostępnia.
    /// </summary>
    UnsupportedFeature = 6
}
