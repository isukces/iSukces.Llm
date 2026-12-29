using System.Collections.Generic;

namespace Llm.Integration.Tests;

/// <summary>
///     Wynik odświeżenia nagrań. Odświeżenie jednego scenariusza nie może przerwać
///     odświeżania pozostałych, więc błędy są raportowane, a nie propagowane.
/// </summary>
public sealed class IntegrationRefreshResult
{
    /// <summary>
    ///     Tworzy wynik odświeżenia.
    /// </summary>
    /// <param name="refreshedScenarios">Odświeżone scenariusze.</param>
    /// <param name="failures">Błędy odświeżania scenariuszy.</param>
    public IntegrationRefreshResult(
        IReadOnlyList<string> refreshedScenarios,
        IReadOnlyList<IntegrationRefreshFailure> failures)
    {
        RefreshedScenarios = refreshedScenarios;
        Failures          = failures;
    }

    /// <summary>
    ///     Identyfikatory scenariuszy, których nagrania zostały odświeżone.
    /// </summary>
    public IReadOnlyList<string> RefreshedScenarios { get; }

    /// <summary>
    ///     Błędy odświeżania scenariuszy.
    /// </summary>
    public IReadOnlyList<IntegrationRefreshFailure> Failures { get; }

    /// <summary>
    ///     Informuje, czy odświeżanie zakończyło się bez błędów.
    /// </summary>
    public bool IsSuccess => Failures.Count == 0;
}
