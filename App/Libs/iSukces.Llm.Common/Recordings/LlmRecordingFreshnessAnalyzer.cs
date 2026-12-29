using System;
using System.Collections.Generic;
using System.Linq;
using iSukces.Llm.Common.Hosts;

namespace iSukces.Llm.Common.Recordings;

/// <summary>
///     Analizuje świeżość nagrań w magazynie. Analiza łączy dwa niezależne sygnały:
///     wiek nagrania oraz zgodność deklaracji profilu hosta z nagraniem. Raport
///     informuje o świeżości dowodu, ale sam w sobie nie unieważnia nagrania.
/// </summary>
public sealed class LlmRecordingFreshnessAnalyzer
{
    private readonly LlmRecordingStore _store;
    private readonly LlmRecordingFreshnessOptions _options;

    /// <summary>
    ///     Tworzy analizator świeżości nagrań.
    /// </summary>
    /// <param name="store">Magazyn nagrań.</param>
    /// <param name="options">Konfiguracja raportu świeżości.</param>
    public LlmRecordingFreshnessAnalyzer(LlmRecordingStore store, LlmRecordingFreshnessOptions options)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(options);

        _store   = store;
        _options = options;
    }

    /// <summary>
    ///     Buduje raport świeżości dla wszystkich nagrań w magazynie.
    /// </summary>
    public LlmRecordingFreshnessReport Analyze()
    {
        var entries = new List<LlmRecordingFreshnessEntry>();
        var paths   = _store.ListRelativePaths();

        foreach (var relativePath in paths)
        {
            var exchange = _store.Load(relativePath);
            var entry    = CreateEntry(relativePath, exchange.Metadata);
            entries.Add(entry);
        }

        return new LlmRecordingFreshnessReport(_options.ReferenceMoment, entries);
    }

    /// <summary>
    ///     Buduje raport świeżości dla nagrań wskazanego rodzaju hosta.
    /// </summary>
    /// <param name="hostKind">Rodzaj hosta.</param>
    public LlmRecordingFreshnessReport Analyze(LlmHostKind hostKind)
    {
        var report = Analyze();
        var entries = report.Entries
            .Where(x => x.Metadata.HostKind == hostKind)
            .ToArray();

        return new LlmRecordingFreshnessReport(_options.ReferenceMoment, entries);
    }

    private LlmRecordingFreshnessEntry CreateEntry(string relativePath, LlmRecordingMetadata metadata)
    {
        var age   = metadata.AgeAt(_options.ReferenceMoment);
        var policy = _options.GetPolicy(metadata.HostKind);
        var level = policy.Evaluate(age);
        var status = EvaluateDeclaration(metadata);

        return new LlmRecordingFreshnessEntry(relativePath, metadata, age, level, status);
    }

    private static LlmRecordingDeclarationStatus EvaluateDeclaration(LlmRecordingMetadata metadata)
    {
        var profile = LlmHostProfiles.Get(metadata.HostKind);

        // Brak potwierdzenia wersji lub możliwości oznacza, że deklaracja profilu
        // nie stanowi potwierdzonego dowodu, więc nagrania nie da się z nią porównać.
        if (!profile.VersionConfirmed || !profile.CapabilitiesConfirmed)
            return LlmRecordingDeclarationStatus.Unconfirmed;

        if (!string.Equals(profile.HostVersion, metadata.HostVersion, StringComparison.OrdinalIgnoreCase))
            return LlmRecordingDeclarationStatus.VersionMismatch;

        return LlmRecordingDeclarationStatus.Confirmed;
    }
}
