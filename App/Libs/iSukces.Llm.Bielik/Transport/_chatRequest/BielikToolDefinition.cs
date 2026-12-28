using iSukces.Llm.Common;
using iSukces.Llm.Common.Schema;
using ToolSpec = iSukces.Llm.Common.Domain.ToolSpec;

namespace iSukces.Llm.Bielik.Model;

internal class BielikToolDefinition
{
    public static BielikToolDefinition FromCommonModel(ToolDefinition definition)
    {
        if (definition is ToolDefinitionFunction function)
        {
            return new BielikToolDefinition
            {
                Type     = ToolType.Function,
                Function = ToolFunction.From(function)
            };
        }

        throw new NotImplementedException();
    }

    /// <summary>
    ///     Buduje definicję transportową z definicji modelu domenowego.
    /// </summary>
    public static BielikToolDefinition FromDomainModel(ToolSpec definition)
    {
        return new BielikToolDefinition
        {
            Type     = ToolType.Function,
            Function = new ToolFunction
            {
                Name        = definition.Name.Value,
                Description = definition.Description,
                Parameters  = BielikParameter.From(definition)
            }
        };
    }

    public ToolType     Type     { get; set; }
    public ToolFunction Function { get; set; }

    public class ToolFunction
    {
        public static ToolFunction From(ToolDefinitionFunction src)
        {
            return new ToolFunction
            {
                Name        = src.Name,
                Description = src.Description,
                Parameters  = BielikParameter.From(src.Parameters),
            };
        }

        public required string Name        { get; set; }
        public required string Description { get; set; }


        public JObject Parameters { get; set; }

        // public LlmToolParameterType Type { get; set; }
    }

    /// <summary>
    ///     Opis parametrów narzędzia w postaci JSON Schema.
    ///     Schemat JSON ma pierwszeństwo przed uproszczonym opisem parametrów.
    /// </summary>
    public static class BielikParameter
    {
        /// <summary>
        ///     Buduje opis parametrów z definicji modelu domenowego.
        /// </summary>
        public static JObject From(ToolSpec src)
        {
            if (src.Schema is not null)
                return FromSchema(src.Schema);

            return From(src.Parameters);
        }

        /// <summary>
        ///     Buduje uproszczony opis parametrów.
        /// </summary>
        public static JObject From(LlmToolParameters? src)
        {
            var parameters = new SimplifiedParameters
            {
                Required   = src?.Required ?? [],
                Properties = src?.Properties ?? [],
                Type       = LlmToolParameterType.Object
            };

            return JObject.FromObject(parameters, JsonSerializer.Create(LlmJsonUtils.DefaultSettings));
        }

        /// <summary>
        ///     Buduje opis parametrów na podstawie schematu JSON.
        /// </summary>
        public static JObject FromSchema(JSchema schema)
        {
            return schema.JObject;
        }

        private sealed class SimplifiedParameters
        {
            public LlmToolParameterType Type { get; set; }

            public Dictionary<string, LlmToolParameterProperty> Properties { get; set; } = [];

            public string[] Required { get; set; } = [];
        }
    }
}
