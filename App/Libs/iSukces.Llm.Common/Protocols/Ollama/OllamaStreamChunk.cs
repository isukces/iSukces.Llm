using System.Collections.Generic;
using iSukces.Llm.Common.Domain;
using iSukces.Llm.Common.Streaming;

namespace iSukces.Llm.Common.Protocols.Ollama;

/// <summary>
///     Fragment strumieniowej odpowiedzi w natywnym formacie Ollama.
///     Ollama przesyła kolejne obiekty JSON rozdzielone znakiem nowej linii.
/// </summary>
internal sealed class OllamaStreamChunk
{
    public string                     Model     { get; set; } = string.Empty;
    public OllamaChatResponseMessage? Message   { get; set; }
    public bool                       Done      { get; set; }
    public string?                    DoneReason { get; set; }
    public int                        PromptEvalCount { get; set; }
    public int                        EvalCount       { get; set; }

    /// <summary>
    ///     Buduje zdarzenia modelu domenowego z fragmentu strumienia.
    /// </summary>
    public IEnumerable<LlmStreamEvent> ToStreamEvents()
    {
        var content = Message?.Content;
        if (!string.IsNullOrEmpty(content))
            yield return new LlmContentDeltaEvent(content);

        var calls = Message?.ToolCalls;
        if (calls is not null)
        {
            for (var i = 0; i < calls.Length; i++)
            {
                var call = calls[i];
                var name = call.Function?.Name ?? string.Empty;

                yield return new LlmToolCallDeltaEvent(
                    i,
                    ToolCallId.Empty,
                    new ToolName(name),
                    call.Function?.Arguments?.ToString(Newtonsoft.Json.Formatting.None) ?? string.Empty);
            }
        }

        if (!Done)
            yield break;

        var usage = new TokenUsage(PromptEvalCount, EvalCount, PromptEvalCount + EvalCount);
        var reason = calls is { Length: > 0 }
            ? FinishReason.ToolCalls
            : FinishReason.FromRaw(DoneReason);

        yield return new LlmCompletedEvent(reason, usage, string.Empty, new LlmModelId(Model));
    }
}
