using iSukces.Llm.Common.Domain;

namespace iSukces.Llm.Common.Tools.Execution;

/// <summary>
///     Narzędzie wykonywane przez delegatę. Najprostsza implementacja <see cref="IToolHandler" />.
/// </summary>
public sealed class ToolHandler : IToolHandler
{
    private readonly Func<ToolArguments, ToolResultValue> _invoke;

    public ToolHandler(ToolSpec spec, Func<ToolArguments, ToolResultValue> invoke)
    {
        Spec = spec ?? throw new ArgumentNullException(nameof(spec));
        _invoke = invoke ?? throw new ArgumentNullException(nameof(invoke));
    }

    /// <summary>
    ///     Definicja narzędzia udostępniana modelowi.
    /// </summary>
    public ToolSpec Spec { get; }

    /// <summary>
    ///     Wykonuje narzędzie dla podanych argumentów.
    /// </summary>
    public ToolResultValue Execute(ToolArguments arguments)
    {
        ArgumentNullException.ThrowIfNull(arguments);

        return _invoke(arguments);
    }
}
