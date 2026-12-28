using iSukces.Llm.Common;
using iSukces.Llm.Common.Domain;
using iSukces.Llm.Common.Tools.Execution;

namespace Demo.Common;

public static class DemoTools
{
    public static ToolDefinitionFunction CubeRoot()
    {
        return new ToolDefinitionFunction
        {
            Name        = "cube_root",
            Description = "Calculates cube root of a number",
            Invoke      = d =>
            {
                var n = d.GetDouble("a");
                return Math.Pow(n, 1.0 / 3.0);
            },
            Parameters = new LlmToolParametersBuilder()
                .WithParameterNumber("a", "Number to calculate cube root of", true)
                .Build()
        };
    }

    public static ToolDefinitionFunction GetDate()
    {
        return new ToolDefinitionFunction
        {
            Name        = "get_current_date",
            Description = "Get current date",
            Invoke      = _ => ToolResultValue.DateOnly(DateTime.Now)
        };
    }

    /// <summary>
    ///     Definicja narzędzia w modelu domenowym - bez mechanizmu wykonania.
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
    ///     Definicja narzędzia w modelu domenowym wraz z mechanizmem wykonania.
    /// </summary>
    public static IToolHandler CubeRootHandler()
    {
        return new ToolHandler(CubeRootSpec(), d =>
        {
            var n = d.GetDouble("a");
            return Math.Pow(n, 1.0 / 3.0);
        });
    }
}
