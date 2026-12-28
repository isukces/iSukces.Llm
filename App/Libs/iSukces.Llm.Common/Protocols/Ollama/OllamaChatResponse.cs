using System.Linq;
using iSukces.Llm.Common.Domain;

namespace iSukces.Llm.Common.Protocols.Ollama;

/// <summary>
///     Odpowiedź hosta w natywnym formacie Ollama (POST /api/chat).
/// </summary>
internal sealed class OllamaChatResponse
{
    public string                Model     { get; set; } = string.Empty;
    public string                CreatedAt { get; set; } = string.Empty;
    public OllamaChatResponseMessage? Message { get; set; }
    public bool                  Done      { get; set; }

    /// <summary>
    ///     Powód zakończenia generowania (np. <c>stop</c>, <c>length</c>).
    /// </summary>
    public string? DoneReason { get; set; }

    public int PromptEvalCount { get; set; }
    public int EvalCount       { get; set; }

    /// <summary>
    ///     Buduje odpowiedź modelu domenowego z odpowiedzi transportowej.
    /// </summary>
    public ConversationResponse ToDomainModel()
    {
        var message = Message?.ToDomainModel() ?? new AssistantMessage(string.Empty);
        var reason  = ResolveFinishReason(DoneReason, message.ToolCalls.Length > 0);

        var choice = new ResponseChoice(0, message, reason);
        var usage  = new TokenUsage(PromptEvalCount, EvalCount, PromptEvalCount + EvalCount);

        return new ConversationResponse(string.Empty, new LlmModelId(Model), [choice], usage);
    }

    /// <summary>
    ///     Ollama nie zna powodu <c>tool_calls</c> - wywołanie narzędzia rozpoznajemy
    ///     po obecności wywołań w odpowiedzi.
    /// </summary>
    private static FinishReason ResolveFinishReason(string? doneReason, bool hasToolCalls)
    {
        if (hasToolCalls)
            return FinishReason.ToolCalls;

        return FinishReason.FromRaw(doneReason);
    }
}

/// <summary>
///     Wiadomość asystenta w natywnym formacie Ollama.
/// </summary>
internal sealed class OllamaChatResponseMessage
{
    public string?           Role      { get; set; }
    public string?           Content   { get; set; }
    public OllamaToolCall[]? ToolCalls { get; set; }

    /// <summary>
    ///     Buduje wiadomość modelu domenowego z wiadomości transportowej.
    /// </summary>
    public AssistantMessage ToDomainModel()
    {
        var calls = ToolCalls?.Select((x, i) => x.ToDomainModel(i)).ToArray() ?? [];
        return new AssistantMessage(Content ?? string.Empty, calls);
    }
}
