using System.Collections.Generic;
using System.Linq;
namespace iSukces.Llm.Common.Domain;

/// <summary>
///     Zgłoszenie rozmowy z modelem: treść rozmowy, opcje i zbiór narzędzi.
/// </summary>
public sealed class Conversation
{
    public Conversation(LlmModelId model, IEnumerable<ConversationMessage> messages)
    {
        Model    = model;
        Messages = messages?.ToArray() ?? [];
    }

    /// <summary>
    ///     Model, z którym prowadzona jest rozmowa.
    /// </summary>
    public LlmModelId Model { get; }

    /// <summary>
    ///     Wiadomości tworzące rozmowę.
    /// </summary>
    public ConversationMessage[] Messages { get; }

    /// <summary>
    ///     Definicje narzędzi udostępnianych modelowi.
    /// </summary>
    public ToolSpec[] Tools { get; init; } = [];

    /// <summary>
    ///     Sposób wyboru narzędzia przez model.
    /// </summary>
    public ToolChoice ToolChoice { get; init; }

    /// <summary>
    ///     Jawne wskazanie sposobu wyboru narzędzia. Uzupełnia <see cref="ToolChoice" />
    ///     w przypadkach, gdy host wymaga wskazania konkretnej funkcji - wtedy
    ///     wskazanie jest obiektem, a nie napisem.
    /// </summary>
    public ToolChoiceSelection? ToolSelection { get; init; }

    /// <summary>
    ///     Temperatura generowania odpowiedzi.
    /// </summary>
    public double? Temperature { get; init; }

    /// <summary>
    ///     Żądanie odpowiedzi strukturalnej.
    /// </summary>
    public ResponseFormat? ResponseFormat { get; init; }

    /// <summary>
    ///     Dodaje wiadomość na końcu rozmowy.
    /// </summary>
    public Conversation Append(ConversationMessage message)
    {
        var messages = new ConversationMessage[Messages.Length + 1];
        Array.Copy(Messages, messages, Messages.Length);
        messages[Messages.Length] = message;
        return new Conversation(Model, messages)
        {
            Tools          = Tools,
            ToolChoice     = ToolChoice,
            ToolSelection  = ToolSelection,
            Temperature    = Temperature,
            ResponseFormat = ResponseFormat
        };
    }
}
