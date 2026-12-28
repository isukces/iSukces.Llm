// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable AutoPropertyCanBeMadeGetOnly.Global

using iSukces.Llm.Common;
using iSukces.Llm.Common.Domain;

namespace iSukces.Llm.Bielik.Model;

public class BielikChatResponseChoice
{
    public ChatResponseChoice ToCommonModel()
    {
        return new ChatResponseChoice
        {
            FinishReason = FinishReason,
            Index        = Index,
            Message      = Message?.ToCommonModel()
        };
    }

    /// <summary>
    ///     Buduje wariant modelu domenowego z wariantu transportowego.
    /// </summary>
    internal ResponseChoice ToDomainModel()
    {
        var message = Message?.ToDomainModel() ?? new AssistantMessage(string.Empty);
        return new ResponseChoice(Index, message, iSukces.Llm.Common.Domain.FinishReason.FromRaw(FinishReason.Value));
    }

    public BielikChatResponseMessage? Message      { get; set; }
    public int                                 Index        { get; set; }
    public AiFinishReason                      FinishReason { get; set; }
}
