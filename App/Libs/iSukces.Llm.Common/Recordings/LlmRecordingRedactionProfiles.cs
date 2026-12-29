using System;
using System.Collections.Generic;
using iSukces.Llm.Common.Hosts;

namespace iSukces.Llm.Common.Recordings;

/// <summary>
///     Rejestr konfiguracji redakcji dla poszczególnych rodzajów hostów. Domyślna
///     konfiguracja jest wspólna dla wszystkich hostów, ale dostawca chmurowy może
///     wymagać szerszej listy pól wrażliwych, a host lokalny - węższej.
/// </summary>
public static class LlmRecordingRedactionProfiles
{
    private static readonly Dictionary<LlmHostKind, LlmRecordingRedactionOptions> Profiles = new();

    /// <summary>
    ///     Zwraca konfigurację redakcji właściwą dla wskazanego rodzaju hosta.
    /// </summary>
    /// <param name="hostKind">Rodzaj hosta.</param>
    public static LlmRecordingRedactionOptions Get(LlmHostKind hostKind)
    {
        if (Profiles.TryGetValue(hostKind, out var options))
            return options;

        return LlmRecordingRedactionOptions.Default;
    }

    /// <summary>
    ///     Rejestruje własną konfigurację redakcji dla rodzaju hosta.
    /// </summary>
    /// <param name="hostKind">Rodzaj hosta.</param>
    /// <param name="options">Konfiguracja redakcji.</param>
    public static void Register(LlmHostKind hostKind, LlmRecordingRedactionOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        Profiles[hostKind] = options;
    }

    /// <summary>
    ///     Usuwa własną konfigurację redakcji dla rodzaju hosta, przywracając
    ///     konfigurację domyślną.
    /// </summary>
    /// <param name="hostKind">Rodzaj hosta.</param>
    public static void Reset(LlmHostKind hostKind)
    {
        Profiles.Remove(hostKind);
    }
}
