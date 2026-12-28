using iSukces.Llm.Common.Domain;

namespace iSukces.Llm.Common.Tools.Execution;

/// <summary>
///     Mechanizm wykonania pojedynczego narzędzia.
///     Definicja narzędzia (opis przekazywany modelowi) jest oddzielona od sposobu jego wykonania.
/// </summary>
public interface IToolHandler
{
    /// <summary>
    ///     Definicja narzędzia udostępniana modelowi.
    /// </summary>
    ToolSpec Spec { get; }

    /// <summary>
    ///     Nazwa narzędzia.
    /// </summary>
    ToolName Name => Spec.Name;

    /// <summary>
    ///     Wykonuje narzędzie dla podanych argumentów i zwraca treść wyniku.
    ///     Wyjątek zgłoszony przez implementację jest interpretowany przez <see cref="ToolExecutor" />.
    /// </summary>
    ToolResultValue Execute(ToolArguments arguments);
}
