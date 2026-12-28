using System.Collections.Generic;
using System.Linq;
namespace iSukces.Llm.Common.Domain;

/// <summary>
///     Odpowiedź hosta na zgłoszenie rozmowy.
/// </summary>
public sealed class ConversationResponse
{
    public ConversationResponse(
        string id,
        LlmModelId model,
        ResponseChoice[] choices,
        TokenUsage? usage = null)
    {
        Id      = id ?? string.Empty;
        Model   = model;
        Choices = choices ?? [];
        Usage   = usage ?? new TokenUsage();
    }

    /// <summary>
    ///     Identyfikator odpowiedzi nadany przez hosta.
    /// </summary>
    public string Id { get; }

    /// <summary>
    ///     Model, który wygenerował odpowiedź.
    /// </summary>
    public LlmModelId Model { get; }

    /// <summary>
    ///     Warianty odpowiedzi.
    /// </summary>
    public ResponseChoice[] Choices { get; }

    /// <summary>
    ///     Zużycie tokenów.
    /// </summary>
    public TokenUsage Usage { get; }
}

/// <summary>
///     Jeden wariant odpowiedzi.
/// </summary>
public sealed class ResponseChoice
{
    public ResponseChoice(int index, AssistantMessage message, FinishReason finishReason)
    {
        Index        = index;
        Message      = message;
        FinishReason = finishReason;
    }

    /// <summary>
    ///     Indeks wariantu odpowiedzi.
    /// </summary>
    public int Index { get; }

    /// <summary>
    ///     Wiadomość asystenta.
    /// </summary>
    public AssistantMessage Message { get; }

    /// <summary>
    ///     Powód zakończenia generowania.
    /// </summary>
    public FinishReason FinishReason { get; }
}

/// <summary>
///     Zużycie tokenów w trakcie rozmowy.
/// </summary>
public sealed class TokenUsage
{
    public TokenUsage(int promptTokens = 0, int completionTokens = 0, int totalTokens = 0)
    {
        PromptTokens     = promptTokens;
        CompletionTokens = completionTokens;
        TotalTokens      = totalTokens;
    }

    /// <summary>
    ///     Tokeny promptu.
    /// </summary>
    public int PromptTokens { get; }

    /// <summary>
    ///     Tokeny odpowiedzi.
    /// </summary>
    public int CompletionTokens { get; }

    /// <summary>
    ///     Suma tokenów.
    /// </summary>
    public int TotalTokens { get; }
}
