using System.Linq;
using iSukces.Llm.Common.Domain;

namespace iSukces.Llm.Common.Protocols.OpenAi;

/// <summary>
///     Wiadomość rozmowy w formacie API OpenAI.
/// </summary>
internal sealed class OpenAiChatMessage
{
    public required MessageRole Role    { get; set; }
    public required string     Content { get; set; }

    /// <summary>
    ///     Identyfikator wywołania narzędzia - obowiązkowy dla wiadomości roli <c>tool</c>.
    /// </summary>
    public string? ToolCallId { get; set; }

    /// <summary>
    ///     Nazwa wywołanego narzędzia - obowiązkowa dla wiadomości roli <c>tool</c>.
    /// </summary>
    public string? Name { get; set; }

    /// <summary>
    ///     Wywołania narzędzi zgłoszone przez asystenta.
    /// </summary>
    public OpenAiToolCall[]? ToolCalls { get; set; }

    public bool ShouldSerializeToolCallId()
    {
        return !string.IsNullOrEmpty(ToolCallId);
    }

    public bool ShouldSerializeName()
    {
        return !string.IsNullOrEmpty(Name);
    }

    public bool ShouldSerializeToolCalls()
    {
        return ToolCalls is { Length: > 0 };
    }

    /// <summary>
    ///     Buduje wiadomość transportową z wiadomości modelu domenowego.
    /// </summary>
    public static OpenAiChatMessage FromDomainModel(ConversationMessage message)
    {
        ArgumentNullException.ThrowIfNull(message);

        switch (message)
        {
            case ToolResultMessage tool:
            {
                return new OpenAiChatMessage
                {
                    Role       = MessageRole.Tool,
                    Content    = tool.Content,
                    ToolCallId = tool.ToolCallId.Value,
                    Name       = tool.ToolName.Value
                };
            }
            case AssistantMessage assistant:
            {
                var calls = assistant.ToolCalls.Select(OpenAiToolCall.FromDomainModel).ToArray();
                return new OpenAiChatMessage
                {
                    Role      = MessageRole.Assistant,
                    Content   = assistant.Content,
                    ToolCalls = calls.Length > 0 ? calls : null
                };
            }
            default:
            {
                return new OpenAiChatMessage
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
    public static OpenAiChatMessage FromLegacyModel(ChatMessage message)
    {
        ArgumentNullException.ThrowIfNull(message);

        switch (message)
        {
            case ToolChatMessage tool:
            {
                var call = tool.Call as ToolsCallFuntion;
                return new OpenAiChatMessage
                {
                    Role       = MessageRole.Tool,
                    Content    = tool.Content,
                    ToolCallId = call?.Id,
                    Name       = call?.Name
                };
            }
            case ChatResponseMessage response:
            {
                var calls = response.ToolCalls.OfType<ToolsCallFuntion>()
                    .Select(OpenAiToolCall.FromLegacyModel)
                    .ToArray();
                return new OpenAiChatMessage
                {
                    Role      = MessageRole.Assistant,
                    Content   = response.Content,
                    ToolCalls = calls.Length > 0 ? calls : null
                };
            }
            default:
            {
                return new OpenAiChatMessage
                {
                    Role    = message.Role,
                    Content = message.Content
                };
            }
        }
    }
}
