namespace iSukces.Llm.Common.Tools.Execution;

/// <summary>
///     Sposób postępowania w razie niepowodzenia wykonania narzędzia.
/// </summary>
public enum ToolFailureBehavior
{
    /// <summary>
    ///     Niepowodzenie jest opisywane w wyniku narzędzia i przekazywane modelowi.
    /// </summary>
    ReturnError,

    /// <summary>
    ///     Niepowodzenie powoduje wyjątek <see cref="ToolExecutionException" />.
    /// </summary>
    Throw
}

/// <summary>
///     Rodzaj niepowodzenia wykonania narzędzia.
/// </summary>
public enum ToolFailureKind
{
    /// <summary>
    ///     Model poprosił o narzędzie, które nie zostało zarejestrowane.
    /// </summary>
    UnknownTool,

    /// <summary>
    ///     Argumenty wywołania nie spełniają zadeklarowanych wymagań.
    /// </summary>
    InvalidArguments,

    /// <summary>
    ///     Wykonanie narzędzia zakończyło się wyjątkiem.
    /// </summary>
    HandlerError
}

/// <summary>
///     Polityka postępowania przy niepowodzeniach wykonania narzędzi.
/// </summary>
public sealed class ToolExecutionPolicy
{
    /// <summary>
    ///     Polityka domyślna - niepowodzenie jest opisywane w wyniku narzędzia.
    /// </summary>
    public static ToolExecutionPolicy Default { get; } = new();

    /// <summary>
    ///     Postępowanie dla narzędzia nieznanego.
    /// </summary>
    public ToolFailureBehavior UnknownTool { get; init; } = ToolFailureBehavior.ReturnError;

    /// <summary>
    ///     Postępowanie dla błędnych argumentów wywołania.
    /// </summary>
    public ToolFailureBehavior InvalidArguments { get; init; } = ToolFailureBehavior.ReturnError;

    /// <summary>
    ///     Postępowanie dla wyjątku zgłoszonego przez narzędzie.
    /// </summary>
    public ToolFailureBehavior HandlerError { get; init; } = ToolFailureBehavior.ReturnError;
}
