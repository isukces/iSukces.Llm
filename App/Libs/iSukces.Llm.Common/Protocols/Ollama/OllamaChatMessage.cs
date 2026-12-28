using System.Linq;
using iSukces.Llm.Common.Domain;

namespace iSukces.Llm.Common.Protocols.Ollama;

/// <summary>
///     Wiadomość rozmowy w natywnym formacie Ollama.
///     Różnica względem API OpenAI: wynik narzędzia wskazuje narzędzie polem
///     <c>tool_name</c>, a nie identyfikatorem wywołania (<c>tool_call_id</c>).
/// </summary>
internal sealed class OllamaChatMessage
{
    public required MessageRole Role    { get; set; }
    public required string     Content { get; set; }

    /// <summary>
    ///     Nazwa wywołanego narzędzia - obowiązkowa dla wiadomości roli <c>tool</c>.
    /// </summary>
    public string? ToolName { get; set; }

    /// <summary>
    ///     Wywołania narzędzi zgłoszone przez asystenta.
    /// </summary>
    public OllamaToolCall[]? ToolCalls { get; set; }

    public bool ShouldSerializeToolName()
    {
        return !string.IsNullOrEmpty(ToolName);
    }

    public bool ShouldSerializeToolCalls()
    {
        return ToolCalls is { Length: > 0 };
    }

    /// <summary>
    ///     Buduje wiadomość transportową z wiadomości modelu domenowego.
    /// </summary>
    public static OllamaChatMessage FromDomainModel(ConversationMessage message)
    {
        ArgumentNullException.ThrowIfNull(message);

        switch (message)
        {
            case ToolResultMessage tool:
            {
                return new OllamaChatMessage
                {
                    Role     = MessageRole.Tool,
                    Content  = tool.Content,
                    ToolName = tool.ToolName.Value
                };
            }
            case AssistantMessage assistant:
            {
                var calls = assistant.ToolCalls.Select(OllamaToolCall.FromDomainModel).ToArray();
                return new OllamaChatMessage
                {
                    Role      = MessageRole.Assistant,
                    Content   = assistant.Content,
                    ToolCalls = calls.Length > 0 ? calls : null
                };
            }
            default:
            {
                return new OllamaChatMessage
                {
                    Role    = message.Role,
                    Content = message.Content
                };
            }
        }
    }

    /// <summary>
    ///     Buduje wiadomość transportową z dotychczasowego modelu wiadomości.
    /// </summary>
    public static OllamaChatMessage FromLegacyModel(ChatMessage message)
    {
        ArgumentNullException.ThrowIfNull(message);

        switch (message)
        {
            case ToolChatMessage tool:
            {
                var call = tool.Call as ToolsCallFuntion;
                return new OllamaChatMessage
                {
                    Role     = MessageRole.Tool,
                    Content  = tool.Content,
                    ToolName = call?.Name
                };
            }
            case ChatResponseMessage response:
            {
                var calls = response.ToolCalls.OfType<ToolsCallFuntion>()
                    .Select(OllamaToolCall.FromLegacyModel)
                    .ToArray();
                return new OllamaChatMessage
                {
                    Role      = MessageRole.Assistant,
                    Content   = response.Content,
                    ToolCalls = calls.Length > 0 ? calls : null
                };
            }
            default:
            {
                return new OllamaChatMessage
                {
                    Role    = message.Role,
                    Content = message.Content
                };
            }
        }
    }
}
