using iSukces.Llm.Common;
using iSukces.Llm.Common.Domain;

namespace iSukces.Llm.Bielik.Model;

public class BielikChatResponseMessage
{
    internal ChatResponseMessage ToCommonModel()
    {
        return new ChatResponseMessage
        {
            Content   = Content,
            Role      = Role,
            ToolCalls = BielikModelConverter.ConvertToolsCalls(ToolCalls)
        };
    }

    /// <summary>
    ///     Buduje wiadomość modelu domenowego z wiadomości transportowej.
    /// </summary>
    internal AssistantMessage ToDomainModel()
    {
        var calls = BielikModelConverter.ConvertDomainToolCalls(ToolCalls);
        return new AssistantMessage(Content, calls);
    }

    public MessageRole   Role      { get; set; }
    public string           Content   { get; set; } = "";
    public BielikToolCall[] ToolCalls { get; set; }
}
