using iSukces.Llm.Common.Hosts;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Serialization;

namespace iSukces.Llm.Common;

/// <summary>
///     Wariant protokołu komunikacji z hostem LLM. Różni warianty realnie zmieniają
///     kształt żądań i odpowiedzi, dlatego nagranie musi wskazywać, w którym wariancie
///     zostało pozyskane.
/// </summary>
[JsonConverter(typeof(StringEnumConverter), typeof(SnakeCaseNamingStrategy))]
public enum LlmProtocolVariant
{
    /// <summary>
    ///     Natywny protokół Ollama (<c>/api/chat</c>, <c>/api/tags</c>).
    /// </summary>
    NativeOllama = 0,

    /// <summary>
    ///     API zgodne z OpenAI (<c>/chat/completions</c>, <c>/models</c>).
    /// </summary>
    OpenAiCompatible = 1
}

/// <summary>
///     Rozszerzenia typu <see cref="LlmProtocolVariant" />.
/// </summary>
public static class LlmProtocolVariantExtensions
{
    /// <summary>
    ///     Wyznacza wariant protokołu właściwy dla rodzaju hosta. Wybór wynika
    ///     z rodzaju hosta, a nie z deklaracji użytkownika.
    /// </summary>
    public static LlmProtocolVariant FromHostKind(this LlmHostKind kind)
    {
        return kind switch
        {
            LlmHostKind.Ollama => LlmProtocolVariant.NativeOllama,
            _ => LlmProtocolVariant.OpenAiCompatible
        };
    }
}
