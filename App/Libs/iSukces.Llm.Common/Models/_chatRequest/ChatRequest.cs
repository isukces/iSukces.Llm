using System.Linq;

namespace iSukces.Llm.Common;

/// <summary>
///     Dotychczasowy model żądania rozmowy. Zastąpiony przez model domenowy
///     <see cref="Conversation" />. Typ pozostaje dostępny w celu etapowej migracji.
/// </summary>
[Obsolete("Użyj modelu domenowego Conversation. Typ zostanie usunięty w kolejnej wersji głównej.")]
public class ChatRequest
{
    public void AppendMessage(ChatMessage message)
    {
        if (Messages.Length == 0)
            Messages = [message];
        else
            Messages = Messages.Append(message).ToArray();
    }

    /// <summary>
    ///     Wykonuje wywołania narzędzi zgłoszone przez model i dołącza ich wyniki
    ///     do rozmowy. Zastąpione przez <see cref="Tools.Execution.ToolExecutor" />.
    /// </summary>
    [Obsolete("Użyj ToolExecutor wraz z modelem domenowym rozmowy.")]
    public void EvaluateToolsCalls(ChatResponseMessage message)
    {
        foreach (var call in message.ToolCalls)
        {
            if (call is ToolsCallFuntion function)
            {
                var func       = Tools.Find(function);
                var funcResult = func.Invoke(new ToolArguments(function.Arguments));
                var m          = function.CreateToolMessage(funcResult);
                AppendMessage(m);
            }
            else
                throw new NotImplementedException();
        }
    }

    public required string        Model    { get; set; }
    public required ChatMessage[] Messages { get; set; }

    public ToolsCollection Tools       { get; set; } = new();
    public ToolChoice      ToolChoice  { get; set; }
    public double?         Temperature { get; set; }
    
    public IExtraBody? ExtraBody { get; set; }
}
