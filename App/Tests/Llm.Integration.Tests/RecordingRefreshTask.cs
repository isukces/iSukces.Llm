using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using iSukces.Llm.Common.Hosts;
using iSukces.Llm.Common.Recordings;
using Xunit;

namespace Llm.Integration.Tests;

/// <summary>
///     Zadanie odświeżające nagrania dla wybranego hosta. Zadanie uruchamia się
///     wyłącznie na wyraźne życzenie - zmienna <c>LLM_TEST_REFRESH</c> wskazuje
///     hosta, którego nagrania mają zostać odświeżone. Dzięki temu odświeżenie
///     Ollamy nie wymaga uruchamiania LM Studio ani dostawców chmurowych.
/// </summary>
public class RecordingRefreshTask
{
    /// <summary>
    ///     Nazwa zmiennej środowiskowej wskazującej hosta do odświeżenia.
    /// </summary>
    public const string RefreshHostVariable = "LLM_TEST_REFRESH";

    /// <summary>
    ///     Nazwa zmiennej środowiskowej wskazującej sposób odświeżania.
    /// </summary>
    public const string RefreshModeVariable = "LLM_TEST_REFRESH_MODE";

    /// <summary>
    ///     Odświeża nagrania hosta wskazanego zmienną środowiskową.
    /// </summary>
    [Fact]
    public async Task T01_Should_Refresh_Recordings_Of_Requested_Host()
    {
        var hostValue = EnvironmentOverride.GetEnvironmentVariable(RefreshHostVariable);
        if (string.IsNullOrWhiteSpace(hostValue))
            Assert.Skip($"Zmienna {RefreshHostVariable} nie wskazuje hosta do odświeżenia.");

        if (!Enum.TryParse<LlmHostKind>(hostValue, true, out var hostKind))
            throw new InvalidOperationException($"Nieznany rodzaj hosta: {hostValue}");

        var variable = EnvironmentOverride.GetEnvironmentVariable(RefreshModeVariable);
        var mode     = ParseMode(variable);

        var options = IntegrationRunOptions.FromEnvironment();
        var store = new LlmRecordingStore(options.RecordingsRoot);
        var refresher = new IntegrationRecordingRefresher(store, options);

        var filter = new LlmRecordingRefreshFilter(hostKind);
        var result = await refresher.RefreshAsync(hostKind, filter, mode, CancellationToken.None);

        foreach (var scenarioId in result.RefreshedScenarios)
            Console.WriteLine($"Odświeżono nagrania scenariusza '{scenarioId}' dla hosta {hostKind}.");

        var messages = new List<string>();
        foreach (var failure in result.Failures)
        {
            Console.WriteLine($"Nie odświeżono scenariusza '{failure.ScenarioId}': {failure.Message}");
            messages.Add(failure.Message);
        }

        Assert.True(result.IsSuccess, string.Join("; ", messages));
    }

    private static LlmRecordingRefreshMode ParseMode(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return LlmRecordingRefreshMode.Overwrite;

        if (Enum.TryParse<LlmRecordingRefreshMode>(value, true, out var mode))
            return mode;

        throw new InvalidOperationException($"Nieznany sposób odświeżania nagrań: {value}");
    }
}
