namespace Llm.Integration.Tests;

/// <summary>
///     Błąd odświeżenia pojedynczego scenariusza.
/// </summary>
public sealed class IntegrationRefreshFailure
{
    /// <summary>
    ///     Tworzy opis błędu odświeżenia.
    /// </summary>
    /// <param name="scenarioId">Identyfikator scenariusza.</param>
    /// <param name="message">Opis przyczyny.</param>
    public IntegrationRefreshFailure(string scenarioId, string message)
    {
        ScenarioId = scenarioId;
        Message    = message;
    }

    /// <summary>
    ///     Identyfikator scenariusza, którego odświeżanie się nie powiodło.
    /// </summary>
    public string ScenarioId { get; }

    /// <summary>
    ///     Opis przyczyny błędu.
    /// </summary>
    public string Message { get; }
}
