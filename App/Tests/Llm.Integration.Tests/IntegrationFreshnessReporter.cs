using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using iSukces.Llm.Common.Hosts;
using iSukces.Llm.Common.Recordings;

namespace Llm.Integration.Tests;

/// <summary>
///     Przygotowuje raport świeżości magazynu nagrań w postaci czytelnej oraz listę
///     sugestii odświeżenia. Raport jest ostrzeżeniem - sam w sobie nie powoduje błędu
///     testu, bo wiek nagrania informuje o świeżości dowodu, a nie o jego poprawności.
/// </summary>
public sealed class IntegrationFreshnessReporter
{
    private readonly LlmRecordingFreshnessAnalyzer _analyzer;

    /// <summary>
    ///     Tworzy reporter świeżości.
    /// </summary>
    /// <param name="analyzer">Analizator świeżości nagrań.</param>
    public IntegrationFreshnessReporter(LlmRecordingFreshnessAnalyzer analyzer)
    {
        ArgumentNullException.ThrowIfNull(analyzer);

        _analyzer = analyzer;
    }

    /// <summary>
    ///     Buduje raport świeżości dla całego magazynu nagrań.
    /// </summary>
    public LlmRecordingFreshnessReport CreateReport()
    {
        return _analyzer.Analyze();
    }

    /// <summary>
    ///     Buduje raport świeżości dla wskazanego rodzaju hosta.
    /// </summary>
    /// <param name="hostKind">Rodzaj hosta.</param>
    public LlmRecordingFreshnessReport CreateReport(LlmHostKind hostKind)
    {
        return _analyzer.Analyze(hostKind);
    }

    /// <summary>
    ///     Zwraca listę sugestii odświeżenia w postaci poleceń gotowych do uruchomienia.
    ///     Sugestia dotyczy hosta, więc odświeżenie jednego hosta nie obejmuje pozostałych.
    /// </summary>
    /// <param name="report">Raport świeżości.</param>
    public IReadOnlyList<string> BuildRefreshSuggestions(LlmRecordingFreshnessReport report)
    {
        ArgumentNullException.ThrowIfNull(report);

        var suggestions = new List<string>();
        var hosts = report.RefreshSuggestions
            .Select(x => x.Metadata.HostKind)
            .Distinct();

        foreach (var hostKind in hosts)
        {
            var profile = LlmHostProfiles.Get(hostKind);
            var hostName = profile.Name;
            suggestions.Add(
                $"Odśwież nagrania hosta {hostKind} ({hostName}): "
                + $"ustaw {RecordingRefreshTask.RefreshHostVariable}={hostKind} "
                + $"i uruchom testy integracyjne.");
        }

        return suggestions;
    }

    /// <summary>
    ///     Formatuje raport świeżości jako tekst. Raport zawiera liczbę nagrań,
    ///     nagrania przekraczające próg oraz listę sugestii odświeżenia.
    /// </summary>
    /// <param name="report">Raport świeżości.</param>
    public string Format(LlmRecordingFreshnessReport report)
    {
        ArgumentNullException.ThrowIfNull(report);

        var builder = new StringBuilder();
        builder.AppendLine($"Raport świeżości nagrań (stan na {report.ReferenceMoment:O}):");
        builder.AppendLine($"  Liczba nagrań: {report.TotalCount}");
        var freshCount = report.Filter(LlmRecordingFreshnessLevel.Fresh).Count;
        builder.AppendLine($"  Świeże: {freshCount}");
        builder.AppendLine($"  Przekraczające próg: {report.AgingEntries.Count}");
        builder.AppendLine($"  Przeterminowane: {report.StaleEntries.Count}");

        AppendEntries(builder, "Nagrania przekraczające próg świeżości:", report.AgingEntries);
        AppendEntries(builder, "Nagrania przeterminowane:", report.StaleEntries);

        var suggestions = BuildRefreshSuggestions(report);
        if (suggestions.Count > 0)
        {
            builder.AppendLine("Sugestie odświeżenia:");
            foreach (var suggestion in suggestions)
                builder.AppendLine($"  - {suggestion}");
        }

        return builder.ToString();
    }

    private static void AppendEntries(
        StringBuilder builder,
        string title,
        IReadOnlyList<LlmRecordingFreshnessEntry> entries)
    {
        if (entries.Count == 0)
            return;

        builder.AppendLine(title);
        foreach (var entry in entries)
        {
            var age = entry.Age.TotalDays.ToString("F0", CultureInfo.InvariantCulture);
            builder.AppendLine(
                $"  - {entry.RelativePath} (wiek {age} dni, {Describe(entry.DeclarationStatus)})");
        }
    }

    private static string Describe(LlmRecordingDeclarationStatus status)
    {
        return status switch
        {
            LlmRecordingDeclarationStatus.Confirmed => "deklaracja profilu potwierdzona",
            LlmRecordingDeclarationStatus.VersionMismatch => "wersja hosta różna od profilu",
            LlmRecordingDeclarationStatus.Unconfirmed => "profil hosta niepotwierdzony",
            _ => "nieznany stan deklaracji"
        };
    }
}
