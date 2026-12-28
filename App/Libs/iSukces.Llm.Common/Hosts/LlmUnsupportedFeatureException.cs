using System;

namespace iSukces.Llm.Common.Hosts;

/// <summary>
///     Wyjątek zgłaszany, gdy żądana funkcja nie jest obsługiwana przez wybrany host.
///     Funkcje nieobsługiwane nie są obiecywane domyślnie - host deklaruje je jawnie
///     w profilu, a brakujące możliwości powodują jawne zgłoszenie błędu.
/// </summary>
public sealed class LlmUnsupportedFeatureException : NotSupportedException
{
    public LlmUnsupportedFeatureException(LlmHostProfile profile, LlmHostCapabilities capability)
        : base($"Host \"{profile.Name}\" nie obsługuje funkcji: {capability}.")
    {
        Profile    = profile;
        Capability = capability;
    }

    /// <summary>
    ///     Profil hosta, w którym wywołano nieobsługiwanej funkcji.
    /// </summary>
    public LlmHostProfile Profile { get; }

    /// <summary>
    ///     Funkcja, której host nie udostępnia.
    /// </summary>
    public LlmHostCapabilities Capability { get; }
}
