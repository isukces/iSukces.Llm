using System;
using iSukces.Llm.Common.Hosts;

namespace iSukces.Llm.Common.Recordings;

/// <summary>
///     Próg świeżości dla konkretnego rodzaju hosta. Dostawca chmurowy zmienia się
///     częściej niż lokalna Ollama, więc próg musi być konfigurowalny per host.
/// </summary>
public sealed class LlmRecordingFreshnessPolicy
{
    /// <summary>
    ///     Tworzy próg świeżości hosta.
    /// </summary>
    /// <param name="hostKind">Rodzaj hosta, którego dotyczy próg.</param>
    /// <param name="freshThreshold">Wiek, do którego nagranie uznaje się za świeże.</param>
    /// <param name="staleThreshold">Wiek, od którego nagranie uznaje się za przeterminowane.</param>
    public LlmRecordingFreshnessPolicy(LlmHostKind hostKind, TimeSpan freshThreshold, TimeSpan staleThreshold)
    {
        if (freshThreshold <= TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(freshThreshold), freshThreshold, "Próg świeżości musi być dodatni.");

        if (staleThreshold <= freshThreshold)
            throw new ArgumentOutOfRangeException(
                nameof(staleThreshold),
                staleThreshold,
                "Próg przeterminowania musi być większy od progu świeżości.");

        HostKind       = hostKind;
        FreshThreshold = freshThreshold;
        StaleThreshold = staleThreshold;
    }

    /// <summary>
    ///     Rodzaj hosta, którego dotyczy próg.
    /// </summary>
    public LlmHostKind HostKind { get; }

    /// <summary>
    ///     Wiek, do którego nagranie uznaje się za świeże.
    /// </summary>
    public TimeSpan FreshThreshold { get; }

    /// <summary>
    ///     Wiek, od którego nagranie uznaje się za przeterminowane.
    /// </summary>
    public TimeSpan StaleThreshold { get; }

    /// <summary>
    ///     Wyznacza poziom świeżości nagrania o podanym wieku.
    /// </summary>
    /// <param name="age">Wiek nagrania.</param>
    public LlmRecordingFreshnessLevel Evaluate(TimeSpan age)
    {
        if (age >= StaleThreshold)
            return LlmRecordingFreshnessLevel.Stale;

        if (age >= FreshThreshold)
            return LlmRecordingFreshnessLevel.Aging;

        return LlmRecordingFreshnessLevel.Fresh;
    }
}
