using System;
using iSukces.Llm.Common.Protocols.Ollama;
using iSukces.Llm.Common.Protocols.OpenAi;

namespace iSukces.Llm.Common.Hosts;

/// <summary>
///     Tworzy adapter protokołu właściwy dla profilu hosta. Wybór protokołu wynika
///     z rodzaju hosta, a nie z deklaracji użytkownika - dzięki temu nie można połączyć
///     hosta z protokołem, którego nie udostępnia.
/// </summary>
public static class LlmHostFactory
{
    /// <summary>
    ///     Tworzy adapter protokołu dla podanego profilu hosta.
    /// </summary>
    public static ILlmProtocol CreateProtocol(LlmHostProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);

        return profile.Kind switch
        {
            LlmHostKind.Ollama => new OllamaProtocol(profile),
            _ => new OpenAiProtocol(profile)
        };
    }

    /// <summary>
    ///     Tworzy adapter protokołu dla hosta o podanym rodzaju.
    /// </summary>
    public static ILlmProtocol CreateProtocol(LlmHostKind kind)
    {
        return CreateProtocol(LlmHostProfiles.Get(kind));
    }
}
