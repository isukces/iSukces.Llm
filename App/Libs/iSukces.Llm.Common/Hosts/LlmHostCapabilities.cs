using System;

namespace iSukces.Llm.Common.Hosts;

/// <summary>
///     Możliwości udostępniane przez hosta LLM. Są to różnice między hostami, a nie
///     właściwości modelu domenowego - dlatego są opisywane poza nim.
/// </summary>
[Flags]
public enum LlmHostCapabilities
{
    /// <summary>
    ///     Brak potwierdzonych możliwości.
    /// </summary>
    None = 0,

    /// <summary>
    ///     Rozmowa z modelem (<c>POST</c> na ścieżce wywołania rozmowy).
    /// </summary>
    Chat = 1,

    /// <summary>
    ///     Lista modeli udostępnianych przez hosta.
    /// </summary>
    ModelsList = 2,

    /// <summary>
    ///     Definicje i wywołania narzędzi.
    /// </summary>
    Tools = 4,

    /// <summary>
    ///     Jawne wskazanie sposobu wyboru narzędzia przez model (<c>tool_choice</c>).
    /// </summary>
    ToolChoice = 8,

    /// <summary>
    ///     Odpowiedź strukturalna zgodna ze schematem JSON.
    /// </summary>
    StructuredResponse = 16,

    /// <summary>
    ///     Uwierzytelnianie tokenem (nagłówek <c>Authorization: Bearer</c>).
    /// </summary>
    Authentication = 32,

    /// <summary>
    ///     Strumieniowa transmisja odpowiedzi.
    /// </summary>
    Streaming = 64
}
