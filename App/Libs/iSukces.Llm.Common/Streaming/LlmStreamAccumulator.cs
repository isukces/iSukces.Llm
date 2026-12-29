using System.Collections.Generic;
using System.Linq;
using System.Text;
using iSukces.Llm.Common.Domain;

namespace iSukces.Llm.Common.Streaming;

/// <summary>
///     Składa fragmenty strumienia odpowiedzi w jedną odpowiedź modelu domenowego.
///     Akumulator jest niezależny od protokołu - operuje na zdarzeniach domenowych.
/// </summary>
public sealed class LlmStreamAccumulator
{
    private readonly StringBuilder _content = new();
    private readonly SortedDictionary<int, ToolCallBuilder> _toolCalls = [];

    /// <summary>
    ///     Dotychczas złożona treść odpowiedzi.
    /// </summary>
    public string Content => _content.ToString();

    /// <summary>
    ///     Wywołania narzędzi złożone z fragmentów strumienia, w kolejności pozycji
    ///     wskazanych przez hosta.
    /// </summary>
    public IReadOnlyList<ToolCall> ToolCalls => _toolCalls.Values.Select(x => x.Build()).ToArray();

    /// <summary>
    ///     Dodaje zdarzenie do akumulatora. Zdarzenia zakończenia są ignorowane -
    ///     powód zakończenia przekazuje się do <see cref="Build" />.
    /// </summary>
    public void Add(LlmStreamEvent streamEvent)
    {
        ArgumentNullException.ThrowIfNull(streamEvent);

        switch (streamEvent)
        {
            case LlmContentDeltaEvent content:
            {
                _content.Append(content.Text);
                break;
            }
            case LlmToolCallDeltaEvent toolCall:
            {
                AddToolCall(toolCall);
                break;
            }
            case LlmCompletedEvent:
            {
                break;
            }
            default:
            {
                throw new ArgumentOutOfRangeException(nameof(streamEvent), streamEvent, "Nieznany rodzaj zdarzenia strumienia.");
            }
        }
    }

    /// <summary>
    ///     Buduje odpowiedź modelu domenowego z zebranych fragmentów.
    /// </summary>
    public ConversationResponse Build(FinishReason finishReason, TokenUsage usage, string id, LlmModelId model)
    {
        var calls   = ToolCalls;
        var message = new AssistantMessage(Content, calls);
        var choice  = new ResponseChoice(0, message, finishReason);

        return new ConversationResponse(id ?? string.Empty, model, [choice], usage ?? new TokenUsage());
    }

    private void AddToolCall(LlmToolCallDeltaEvent delta)
    {
        if (!_toolCalls.TryGetValue(delta.Index, out var builder))
        {
            builder = new ToolCallBuilder();
            _toolCalls[delta.Index] = builder;
        }

        if (!delta.Id.IsEmpty)
            builder.Id = delta.Id;

        if (!delta.Name.IsEmpty)
            builder.Name = delta.Name;

        builder.Arguments.Append(delta.ArgumentsDelta);
    }

    private sealed class ToolCallBuilder
    {
        public ToolCallId Id { get; set; } = ToolCallId.Empty;

        public ToolName Name { get; set; } = ToolName.Empty;

        public StringBuilder Arguments { get; } = new();

        public ToolCall Build()
        {
            return new ToolCall(Id, Name, ParseArguments());
        }

        private JToken? ParseArguments()
        {
            var text = Arguments.ToString();
            if (string.IsNullOrWhiteSpace(text))
                return null;

            try
            {
                return JToken.Parse(text);
            }
            catch (JsonReaderException)
            {
                // Host może przesyłać argumenty, które nie są poprawnym JSON-em.
                // W takiej sytuacji zachowujemy surową treść, aby nie gubić informacji.
                return new JValue(text);
            }
        }
    }
}
