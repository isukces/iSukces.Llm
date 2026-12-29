using System;
using System.Collections.Generic;
using System.Linq;
using iSukces.Llm.Common.Hosts;

namespace iSukces.Llm.Common.Recordings;

/// <summary>
///     Konfiguracja raportu świeżości. Zawiera moment odniesienia dla obliczania wieku
///     nagrań oraz progi świeżości obowiązujące dla poszczególnych rodzajów hostów.
/// </summary>
public sealed class LlmRecordingFreshnessOptions
{
    /// <summary>
    ///     Domyślny próg świeżości dla hosta bez własnego progu - 30 dni.
    /// </summary>
    public static readonly TimeSpan DefaultFreshThreshold = TimeSpan.FromDays(30);

    /// <summary>
    ///     Domyślny próg przeterminowania dla hosta bez własnego progu - 180 dni.
    /// </summary>
    public static readonly TimeSpan DefaultStaleThreshold = TimeSpan.FromDays(180);

    private readonly Dictionary<LlmHostKind, LlmRecordingFreshnessPolicy> _policies;

    /// <summary>
    ///     Tworzy konfigurację raportu świeżości.
    /// </summary>
    /// <param name="referenceMoment">Moment odniesienia dla obliczania wieku nagrań.</param>
    /// <param name="policies">Progi świeżości dla poszczególnych rodzajów hostów.</param>
    public LlmRecordingFreshnessOptions(
        DateTimeOffset referenceMoment,
        IEnumerable<LlmRecordingFreshnessPolicy>? policies = null)
    {
        ReferenceMoment = referenceMoment;
        _policies        = (policies ?? [])
            .ToDictionary(x => x.HostKind);
    }

    /// <summary>
    ///     Moment odniesienia dla obliczania wieku nagrań.
    /// </summary>
    public DateTimeOffset ReferenceMoment { get; }

    /// <summary>
    ///     Progi świeżości zdefiniowane dla poszczególnych rodzajów hostów.
    /// </summary>
    public IReadOnlyCollection<LlmRecordingFreshnessPolicy> Policies => _policies.Values;

    /// <summary>
    ///     Zwraca próg obowiązujący dla wskazanego rodzaju hosta. Gdy host nie ma własnego
    ///     progu, obowiązuje próg domyślny.
    /// </summary>
    /// <param name="hostKind">Rodzaj hosta.</param>
    public LlmRecordingFreshnessPolicy GetPolicy(LlmHostKind hostKind)
    {
        if (_policies.TryGetValue(hostKind, out var policy))
            return policy;

        return new LlmRecordingFreshnessPolicy(hostKind, DefaultFreshThreshold, DefaultStaleThreshold);
    }

    /// <summary>
    ///     Tworzy konfigurację z domyślnymi progami dla wszystkich zarejestrowanych hostów.
    ///     Dostawcy chmurowi mają krótszy próg niż hosty lokalne, bo zmieniają się częściej.
    /// </summary>
    /// <param name="referenceMoment">Moment odniesienia dla obliczania wieku nagrań.</param>
    public static LlmRecordingFreshnessOptions CreateDefault(DateTimeOffset referenceMoment)
    {
        var policies = new List<LlmRecordingFreshnessPolicy>
        {
            new(LlmHostKind.OpenAi, TimeSpan.FromDays(14), TimeSpan.FromDays(90)),
            new(LlmHostKind.OpenAiCompatible, TimeSpan.FromDays(30), TimeSpan.FromDays(180)),
            new(LlmHostKind.LmStudio, TimeSpan.FromDays(30), TimeSpan.FromDays(180)),
            new(LlmHostKind.Ollama, TimeSpan.FromDays(60), TimeSpan.FromDays(365)),
            new(LlmHostKind.OllamaOpenAiCompatible, TimeSpan.FromDays(60), TimeSpan.FromDays(365)),
            new(LlmHostKind.Jan, TimeSpan.FromDays(60), TimeSpan.FromDays(365)),
            new(LlmHostKind.LlamaCpp, TimeSpan.FromDays(60), TimeSpan.FromDays(365))
        };

        return new LlmRecordingFreshnessOptions(referenceMoment, policies);
    }
}
