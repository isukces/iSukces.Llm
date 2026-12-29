using System;
using System.Collections.Generic;
using System.Linq;
using iSukces.Llm.Common.Hosts;

namespace iSukces.Llm.Common.Recordings;

/// <summary>
///     Raport świeżości magazynu nagrań. Raport wskazuje nagrania przekraczające próg
///     świeżości, ale sam w sobie nie powoduje błędu testu - jest ostrzeżeniem
///     i listą sugestii odświeżenia.
/// </summary>
public sealed class LlmRecordingFreshnessReport
{
    /// <summary>
    ///     Tworzy raport świeżości.
    /// </summary>
    /// <param name="referenceMoment">Moment odniesienia dla obliczania wieku nagrań.</param>
    /// <param name="entries">Wpisy raportu opisujące poszczególne nagrania.</param>
    public LlmRecordingFreshnessReport(DateTimeOffset referenceMoment, IReadOnlyList<LlmRecordingFreshnessEntry> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);

        ReferenceMoment = referenceMoment;
        Entries         = entries;
    }

    /// <summary>
    ///     Moment odniesienia dla obliczania wieku nagrań.
    /// </summary>
    public DateTimeOffset ReferenceMoment { get; }

    /// <summary>
    ///     Wpisy raportu opisujące poszczególne nagrania.
    /// </summary>
    public IReadOnlyList<LlmRecordingFreshnessEntry> Entries { get; }

    /// <summary>
    ///     Liczba nagrań objętych raportem.
    /// </summary>
    public int TotalCount => Entries.Count;

    /// <summary>
    ///     Nagrania przekraczające próg świeżości, ale jeszcze nie przeterminowane.
    /// </summary>
    public IReadOnlyList<LlmRecordingFreshnessEntry> AgingEntries => Filter(LlmRecordingFreshnessLevel.Aging);

    /// <summary>
    ///     Nagrania przeterminowane.
    /// </summary>
    public IReadOnlyList<LlmRecordingFreshnessEntry> StaleEntries => Filter(LlmRecordingFreshnessLevel.Stale);

    /// <summary>
    ///     Nagrania, dla których wskazano odświeżenie - przeterminowane albo powstałe
    ///     wobec innej wersji hosta niż opisana w profilu.
    /// </summary>
    public IReadOnlyList<LlmRecordingFreshnessEntry> RefreshSuggestions =>
        Entries.Where(x => x.RequiresRefresh).ToArray();

    /// <summary>
    ///     Informuje, czy raport zawiera nagrania wymagające odświeżenia.
    /// </summary>
    public bool HasRefreshSuggestions => RefreshSuggestions.Count > 0;

    /// <summary>
    ///     Zwraca wpisy o wskazanym poziomie świeżości.
    /// </summary>
    /// <param name="level">Poziom świeżości.</param>
    public IReadOnlyList<LlmRecordingFreshnessEntry> Filter(LlmRecordingFreshnessLevel level)
    {
        return Entries.Where(x => x.Level == level).ToArray();
    }

    /// <summary>
    ///     Zwraca wpisy dotyczące wskazanego rodzaju hosta.
    /// </summary>
    /// <param name="hostKind">Rodzaj hosta.</param>
    public IReadOnlyList<LlmRecordingFreshnessEntry> ForHost(LlmHostKind hostKind)
    {
        return Entries.Where(x => x.Metadata.HostKind == hostKind).ToArray();
    }
}
