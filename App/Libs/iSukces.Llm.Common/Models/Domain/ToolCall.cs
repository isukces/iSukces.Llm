using System.Collections.Generic;
using System.Linq;
namespace iSukces.Llm.Common.Domain;

/// <summary>
///     Wywołanie narzędzia zgłoszone przez model.
/// </summary>
public sealed class ToolCall
{
    public ToolCall(ToolCallId id, ToolName name, JToken? arguments = null)
    {
        Id        = id;
        Name      = name;
        Arguments = arguments;
    }

    /// <summary>
    ///     Identyfikator wywołania - łączy wywołanie z jego wynikiem.
    /// </summary>
    public ToolCallId Id { get; }

    /// <summary>
    ///     Nazwa wywoływanego narzędzia.
    /// </summary>
    public ToolName Name { get; }

    /// <summary>
    ///     Argumenty wywołania w postaci surowego JSON.
    /// </summary>
    public JToken? Arguments { get; }
}

/// <summary>
///     Wynik wykonania narzędzia.
/// </summary>
public sealed class ToolResult
{
    public ToolResult(ToolCallId id, ToolName name, ToolResultValue content, bool isError = false)
    {
        Id      = id;
        Name    = name;
        Content = content;
        IsError = isError;
    }

    /// <summary>
    ///     Identyfikator wywołania, którego dotyczy wynik.
    /// </summary>
    public ToolCallId Id { get; }

    /// <summary>
    ///     Nazwa narzędzia, które wywołanie dotyczy.
    /// </summary>
    public ToolName Name { get; }

    /// <summary>
    ///     Treść wyniku.
    /// </summary>
    public ToolResultValue Content { get; }

    /// <summary>
    ///     Informacja, czy wynik opisuje błąd wykonania narzędzia.
    /// </summary>
    public bool IsError { get; }
}
