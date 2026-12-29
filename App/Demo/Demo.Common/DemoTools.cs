using iSukces.Llm.Common;
using iSukces.Llm.Common.Domain;
using iSukces.Llm.Common.Tools.Execution;

namespace Demo.Common;

/// <summary>
///     Definicje narzędzi używane w przykładach. Definicja (opis przekazywany modelowi)
///     jest oddzielona od mechanizmu wykonania.
/// </summary>
public static class DemoTools
{
    /// <summary>
    ///     Definicja narzędzia obliczającego pierwiastek sześcienny.
    /// </summary>
    public static ToolSpec CubeRootSpec()
    {
        return new ToolSpec(new ToolName("cube_root"), "Calculates cube root of a number", new LlmToolParameters
        {
            Type = LlmToolParameterType.Object,
            Properties = new Dictionary<string, LlmToolParameterProperty>
            {
                ["a"] = new()
                {
                    Type        = LlmToolParameterType.Number,
                    Description = "Number to calculate cube root of"
                }
            },
            Required = ["a"]
        });
    }

    /// <summary>
    ///     Definicja narzędzia zwracającego bieżącą datę.
    /// </summary>
    public static ToolSpec GetDateSpec()
    {
        return new ToolSpec(new ToolName("get_current_date"), "Get current date");
    }

    /// <summary>
    ///     Narzędzie obliczające pierwiastek sześcienny wraz z mechanizmem wykonania.
    /// </summary>
    public static IToolHandler CubeRootHandler()
    {
        return new ToolHandler(CubeRootSpec(), d =>
        {
            var n = d.GetDouble("a");
            return Math.Pow(n, 1.0 / 3.0);
        });
    }

    /// <summary>
    ///     Narzędzie zwracające bieżącą datę wraz z mechanizmem wykonania.
    /// </summary>
    public static IToolHandler GetDateHandler()
    {
        return new ToolHandler(GetDateSpec(), _ => ToolResultValue.DateOnly(DateTime.Now));
    }
}
