using System.Linq;
using iSukces.Llm.Common.Domain;

namespace iSukces.Llm.Common.Protocols.OpenAi;

/// <summary>
///     Odpowiedź hosta w formacie API OpenAI.
/// </summary>
internal sealed class OpenAiChatResponse
{
    public string                   Id      { get; set; } = string.Empty;
    public string                   Object  { get; set; } = string.Empty;
    public long                     Created { get; set; }
    public string                   Model   { get; set; } = string.Empty;
    public OpenAiChatResponseChoice[] Choices { get; set; } = [];
    public OpenAiUsage              Usage   { get; set; } = new();

    /// <summary>
    ///     Buduje odpowiedź modelu domenowego z odpowiedzi transportowej.
    /// </summary>
    public ConversationResponse ToDomainModel()
    {
        var choices = Choices.Select(x => x.ToDomainModel()).ToArray();
        var usage   = new TokenUsage(Usage.PromptTokens, Usage.CompletionTokens, Usage.TotalTokens);

        return new ConversationResponse(Id, new LlmModelId(Model), choices, usage);
    }
}

/// <summary>
///     Wariant odpowiedzi w formacie API OpenAI.
/// </summary>
internal sealed class OpenAiChatResponseChoice
{
    public OpenAiChatResponseMessage? Message { get; set; }
    public int                       Index   { get; set; }

    /// <summary>
    ///     Surowa wartość powodu zakończenia generowania.
    /// </summary>
    public string? FinishReason { get; set; }

    /// <summary>
    ///     Buduje wariant modelu domenowego z wariantu transportowego.
    /// </summary>
    public ResponseChoice ToDomainModel()
    {
        var message = Message?.ToDomainModel() ?? new AssistantMessage(string.Empty);
        var reason  = iSukces.Llm.Common.Domain.FinishReason.FromRaw(FinishReason);
        return new ResponseChoice(Index, message, reason);
    }
}

/// <summary>
///     Wiadomość asystenta w formacie API OpenAI.
/// </summary>
internal sealed class OpenAiChatResponseMessage
{
    public string?          Role      { get; set; }
    public string?          Content   { get; set; }
    public OpenAiToolCall[]? ToolCalls { get; set; }

    /// <summary>
    ///     Buduje wiadomość modelu domenowego z wiadomości transportowej.
    /// </summary>
    public AssistantMessage ToDomainModel()
    {
        var calls = ToolCalls?.Select(x => x.ToDomainModel()).ToArray() ?? [];
        return new AssistantMessage(Content ?? string.Empty, calls);
    }
}

/// <summary>
///     Zużycie tokenów w formacie API OpenAI.
/// </summary>
internal sealed class OpenAiUsage
{
    public int PromptTokens     { get; set; }
    public int CompletionTokens { get; set; }
    public int TotalTokens      { get; set; }
}
