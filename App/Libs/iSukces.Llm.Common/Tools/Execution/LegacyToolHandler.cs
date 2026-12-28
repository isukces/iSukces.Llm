using iSukces.Llm.Common.Domain;

namespace iSukces.Llm.Common.Tools.Execution;

/// <summary>
///     Adapter pozwalający użyć dotychczasowej definicji narzędzia (z mechanizmem wykonania)
///     w mechanizmie opartym na <see cref="IToolHandler" />.
///     Adapter zostanie usunięty wraz z wycofaniem dotychczasowego API.
/// </summary>
public sealed class LegacyToolHandler : IToolHandler
{
    public LegacyToolHandler(ToolDefinitionFunction definition)
    {
        ArgumentNullException.ThrowIfNull(definition);

        Definition = definition;
        Spec       = new ToolSpec(new ToolName(definition.Name), definition.Description, definition.Parameters);
    }

    /// <summary>
    ///     Dotychczasowa definicja narzędzia wraz z delegatą wykonania.
    /// </summary>
    public ToolDefinitionFunction Definition { get; }

    /// <summary>
    ///     Definicja narzędzia udostępniana modelowi.
    /// </summary>
    public ToolSpec Spec { get; }

    /// <summary>
    ///     Wykonuje narzędzie dla podanych argumentów.
    /// </summary>
    public ToolResultValue Execute(ToolArguments arguments)
    {
        return Definition.Invoke(arguments);
    }
}
