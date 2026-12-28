using System.Collections.Generic;
using System.Linq;
using iSukces.Llm.Common.Domain;

namespace iSukces.Llm.Common.Tools.Execution;

/// <summary>
///     Adapter pozwalający wykonywać dotychczasowe wywołania narzędzi (typy <c>ToolsCall</c>)
///     za pomocą mechanizmu <see cref="ToolExecutor" />.
///     Adapter zostanie usunięty wraz z wycofaniem dotychczasowego API.
/// </summary>
public static class LegacyToolExecutor
{
    /// <summary>
    ///     Tworzy wykonawcę na podstawie dotychczasowej kolekcji narzędzi.
    /// </summary>
    public static ToolExecutor FromTools(ToolsCollection tools, ToolExecutionPolicy? policy = null)
    {
        ArgumentNullException.ThrowIfNull(tools);

        var handlers = tools.Tools
            .OfType<ToolDefinitionFunction>()
            .Select(a => (IToolHandler)new LegacyToolHandler(a))
            .ToArray();

        return new ToolExecutor(handlers, policy);
    }

    /// <summary>
    ///     Wykonuje dotychczasowe wywołania narzędzi i zwraca wiadomości gotowe do dołączenia do żądania.
    /// </summary>
    public static ToolChatMessage[] Execute(ToolExecutor executor, IEnumerable<ToolsCall> calls)
    {
        ArgumentNullException.ThrowIfNull(executor);
        ArgumentNullException.ThrowIfNull(calls);

        var results = new List<ToolChatMessage>();

        foreach (var call in calls)
        {
            if (call is not ToolsCallFuntion function)
                throw new NotSupportedException($"Nieobsługiwany typ wywołania narzędzia: {call.GetType().FullName}");

            var domainCall = new ToolCall(new ToolCallId(function.Id), new ToolName(function.Name), function.Arguments);
            var result      = executor.Execute(domainCall);

            results.Add(new ToolChatMessage
            {
                Call    = function,
                Content = result.Content.Value
            });
        }

        return results.ToArray();
    }
}
