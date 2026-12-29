using System.Collections.Generic;
using System.Linq;
using iSukces.Llm.Common.Domain;
using iSukces.Llm.Common.Streaming;

namespace iSukces.Llm.Common.Protocols.OpenAi;

/// <summary>
///     Fragment strumieniowej odpowiedzi w formacie API OpenAI.
/// </summary>
internal sealed class OpenAiStreamChunk
{
    public string                   Id      { get; set; } = string.Empty;
    public string                   Model   { get; set; } = string.Empty;
    public OpenAiStreamChoice[]     Choices { get; set; } = [];
    public OpenAiUsage?             Usage   { get; set; }

    /// <summary>
    ///     Buduje zdarzenia modelu domenowego z fragmentu strumienia.
    /// </summary>
    public IEnumerable<LlmStreamEvent> ToStreamEvents()
    {
        foreach (var choice in Choices)
        {
            var delta = choice.Delta;
            if (delta is null)
                continue;

            if (!string.IsNullOrEmpty(delta.Content))
                yield return new LlmContentDeltaEvent(delta.Content);

            if (delta.ToolCalls is not null)
            {
                foreach (var call in delta.ToolCalls)
                {
                    var function = call.Function;
                    var name     = function?.Name ?? string.Empty;
                    var id       = call.Id ?? string.Empty;

                    yield return new LlmToolCallDeltaEvent(
                        call.Index,
                        new ToolCallId(id),
                        new ToolName(name),
                        function?.Arguments ?? string.Empty);
                }
            }

            if (!string.IsNullOrEmpty(choice.FinishReason))
            {
                var usage = Usage is null
                    ? new TokenUsage()
                    : new TokenUsage(Usage.PromptTokens, Usage.CompletionTokens, Usage.TotalTokens);

                yield return new LlmCompletedEvent(
                    FinishReason.FromRaw(choice.FinishReason),
                    usage,
                    Id,
                    new LlmModelId(Model));
            }
        }
    }
}

/// <summary>
///     Wariant odpowiedzi w strumieniu API OpenAI.
/// </summary>
internal sealed class OpenAiStreamChoice
{
    public int                   Index        { get; set; }
    public OpenAiStreamDelta?    Delta        { get; set; }
    public string?               FinishReason { get; set; }
}

/// <summary>
///     Przyrost treści odpowiedzi w strumieniu API OpenAI.
/// </summary>
internal sealed class OpenAiStreamDelta
{
    public string?              Content   { get; set; }
    public OpenAiStreamToolCall[]? ToolCalls { get; set; }
}

/// <summary>
///     Przyrost wywołania narzędzia w strumieniu API OpenAI.
/// </summary>
internal sealed class OpenAiStreamToolCall
{
    public int                            Index    { get; set; }
    public string?                        Id       { get; set; }
    public OpenAiStreamToolCallFunction?  Function { get; set; }
}

/// <summary>
///     Przyrost opisu funkcji wywoływanej przez model w strumieniu API OpenAI.
/// </summary>
internal sealed class OpenAiStreamToolCallFunction
{
    public string? Name      { get; set; }
    public string? Arguments { get; set; }
}
