using System;
using iSukces.Llm.Common.Hosts;
using iSukces.Llm.Common.Recordings;
using Xunit;

namespace Llm.Integration.Tests;

/// <summary>
///     Zadanie raportujące świeżość magazynu nagrań. Zadanie uruchamia się wyłącznie
///     na wyraźne życzenie - zmienna <c>LLM_TEST_FRESHNESS</c> musi być ustawiona.
///     Raport nie powoduje błędu testu, bo wiek nagrania informuje o świeżości dowodu,
///     a nie o jego poprawności.
/// </summary>
public class RecordingFreshnessTask
{
    /// <summary>
    ///     Nazwa zmiennej środowiskowej włączającej raport świeżości.
    /// </summary>
    public const string FreshnessVariable = "LLM_TEST_FRESHNESS";

    /// <summary>
    ///     Nazwa zmiennej środowiskowej ograniczającej raport do wybranego hosta.
    /// </summary>
    public const string FreshnessHostVariable = "LLM_TEST_FRESHNESS_HOST";

    /// <summary>
    ///     Buduje i wypisuje raport świeżości magazynu nagrań.
    /// </summary>
    [Fact]
    public void T01_Should_Report_Recordings_Freshness()
    {
        var enabled = EnvironmentOverride.GetEnvironmentVariable(FreshnessVariable);
        if (string.IsNullOrWhiteSpace(enabled))
            Assert.Skip($"Zmienna {FreshnessVariable} nie włącza raportu świeżości.");

        var options = IntegrationRunOptions.FromEnvironment();
        var store = new LlmRecordingStore(options.RecordingsRoot);
        var freshnessOptions = LlmRecordingFreshnessOptions.CreateDefault(DateTimeOffset.UtcNow);
        var analyzer = new LlmRecordingFreshnessAnalyzer(store, freshnessOptions);
        var reporter = new IntegrationFreshnessReporter(analyzer);

        var hostValue = EnvironmentOverride.GetEnvironmentVariable(FreshnessHostVariable);
        var report = CreateReport(reporter, hostValue);

        Console.WriteLine(reporter.Format(report));

        var suggestions = reporter.BuildRefreshSuggestions(report);
        foreach (var suggestion in suggestions)
            Console.WriteLine(suggestion);
    }

    private static LlmRecordingFreshnessReport CreateReport(
        IntegrationFreshnessReporter reporter,
        string? hostValue)
    {
        if (string.IsNullOrWhiteSpace(hostValue))
            return reporter.CreateReport();

        if (!Enum.TryParse<LlmHostKind>(hostValue, true, out var hostKind))
            throw new InvalidOperationException($"Nieznany rodzaj hosta: {hostValue}");

        return reporter.CreateReport(hostKind);
    }
}
