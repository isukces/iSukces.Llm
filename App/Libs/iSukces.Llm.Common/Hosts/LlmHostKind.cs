namespace iSukces.Llm.Common.Hosts;

/// <summary>
///     Rodzaj hosta LLM. Każdy rodzaj opisuje odrębną kombinację protokołu i adresów.
/// </summary>
public enum LlmHostKind
{
    /// <summary>
    ///     Host nieznany, udostępniający API zgodne z OpenAI.
    /// </summary>
    OpenAiCompatible = 0,

    /// <summary>
    ///     Oficjalne API OpenAI.
    /// </summary>
    OpenAi = 1,

    /// <summary>
    ///     LM Studio - serwer lokalny z API zgodnym z OpenAI.
    /// </summary>
    LmStudio = 2,

    /// <summary>
    ///     Ollama - natywny protokół API (<c>/api/chat</c>, <c>/api/tags</c>).
    /// </summary>
    Ollama = 3,

    /// <summary>
    ///     Ollama - wariant API zgodnego z OpenAI (<c>/v1</c>).
    /// </summary>
    OllamaOpenAiCompatible = 4,

    /// <summary>
    ///     Jan - lokalny serwer z API zgodnym z OpenAI.
    /// </summary>
    Jan = 5,

    /// <summary>
    ///     llama.cpp - lokalny serwer z API zgodnym z OpenAI.
    /// </summary>
    LlamaCpp = 6
}
