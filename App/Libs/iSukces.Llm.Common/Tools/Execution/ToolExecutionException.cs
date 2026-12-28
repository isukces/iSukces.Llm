using iSukces.Llm.Common.Domain;

namespace iSukces.Llm.Common.Tools.Execution;

/// <summary>
///     Wyjątek zgłaszany, gdy polityka wykonania wymaga przerwania operacji.
/// </summary>
public sealed class ToolExecutionException : Exception
{
    public ToolExecutionException(ToolFailureKind kind, string message, ToolCall call)
        : base(message)
    {
        Kind = kind;
        Call = call;
    }

    public ToolExecutionException(ToolFailureKind kind, string message, ToolCall call, Exception innerException)
        : base(message, innerException)
    {
        Kind = kind;
        Call = call;
    }

    /// <summary>
    ///     Rodzaj niepowodzenia.
    /// </summary>
    public ToolFailureKind Kind { get; }

    /// <summary>
    ///     Wywołanie, którego dotyczy niepowodzenie.
    /// </summary>
    public ToolCall Call { get; }
}
