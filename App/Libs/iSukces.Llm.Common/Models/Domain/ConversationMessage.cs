using System.Collections.Generic;
using System.Linq;

namespace iSukces.Llm.Common.Domain;

/// <summary>
///     Wiadomość rozmowy niezależna od protokołu transportowego.
/// </summary>
public class ConversationMessage
{
    protected ConversationMessage(MessageRole role, string content)
    {
        Role    = role;
        Content = content ?? string.Empty;
    }

    /// <summary>
    ///     Rola autora wiadomości.
    /// </summary>
    public MessageRole Role { get; }

    /// <summary>
    ///     Treść wiadomości.
    /// </summary>
    public string Content { get; }

    /// <summary>
    ///     Tworzy wiadomość o podanej roli. Używane przez adaptery przejściowe.
    /// </summary>
    public static ConversationMessage Create(MessageRole role, string content)
    {
        return new ConversationMessage(role, content);
    }

    public static ConversationMessage System(string content)
    {
        return new ConversationMessage(MessageRole.System, content);
    }

    public static ConversationMessage User(string content)
    {
        return new ConversationMessage(MessageRole.User, content);
    }
}

/// <summary>
///     Wiadomość asystenta: treść oraz wywołania narzędzi, o które poprosił model.
/// </summary>
public sealed class AssistantMessage : ConversationMessage
{
    public AssistantMessage(string content, IEnumerable<ToolCall>? toolCalls = null)
        : base(MessageRole.Assistant, content)
    {
        ToolCalls = toolCalls?.ToArray() ?? [];
    }

    /// <summary>
    ///     Wywołania narzędzi zgłoszone przez model.
    /// </summary>
    public ToolCall[] ToolCalls { get; }
}

/// <summary>
///     Wiadomość z wynikiem wykonania narzędzia.
/// </summary>
public sealed class ToolResultMessage : ConversationMessage
{
    public ToolResultMessage(ToolCallId toolCallId, ToolName toolName, string content, bool isError = false)
        : base(MessageRole.Tool, content)
    {
        ToolCallId = toolCallId;
        ToolName   = toolName;
        IsError    = isError;
    }

    /// <summary>
    ///     Identyfikator wywołania, którego dotyczy wynik.
    /// </summary>
    public ToolCallId ToolCallId { get; }

    /// <summary>
    ///     Nazwa narzędzia, które wywołanie dotyczy.
    /// </summary>
    public ToolName ToolName { get; }

    /// <summary>
    ///     Informacja, czy wynik opisuje błąd wykonania narzędzia.
    /// </summary>
    public bool IsError { get; }
}
