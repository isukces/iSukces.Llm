using System.Collections.Generic;
using System.Linq;
using iSukces.Llm.Common.Domain;
using ToolSpec = iSukces.Llm.Common.Domain.ToolSpec;

namespace iSukces.Llm.Common.Protocols.Ollama;

/// <summary>
///     Definicja narzędzia w natywnym formacie Ollama.
///     Format jest zgodny z API OpenAI: <c>type: function</c> oraz obiekt <c>function</c>.
/// </summary>
internal sealed class OllamaToolDefinition
{
    public string                Type     { get; set; } = "function";
    public required OllamaToolFunction Function { get; set; }

    /// <summary>
    ///     Buduje definicję transportową z definicji modelu domenowego.
    /// </summary>
    public static OllamaToolDefinition FromDomainModel(ToolSpec definition)
    {
        ArgumentNullException.ThrowIfNull(definition);

        return new OllamaToolDefinition
        {
            Function = new OllamaToolFunction
            {
                Name        = definition.Name.Value,
                Description = definition.Description,
                Parameters  = BuildParameters(definition)
            }
        };
    }

    /// <summary>
    ///     Buduje definicję transportową z dotychczasowego modelu definicji narzędzia.
    /// </summary>
    public static OllamaToolDefinition FromLegacyModel(ToolDefinitionFunction definition)
    {
        ArgumentNullException.ThrowIfNull(definition);

        return new OllamaToolDefinition
        {
            Function = new OllamaToolFunction
            {
                Name        = definition.Name,
                Description = definition.Description,
                Parameters  = BuildParameters(definition.Parameters)
            }
        };
    }

    private static JObject BuildParameters(ToolSpec definition)
    {
        if (definition.Schema is not null)
            return definition.Schema.JObject;

        return BuildParameters(definition.Parameters);
    }

    /// <summary>
    ///     Buduje uproszczony opis parametrów narzędzia w postaci JSON Schema.
    /// </summary>
    private static JObject BuildParameters(LlmToolParameters? parameters)
    {
        var properties = new JObject();
        foreach (var property in parameters?.Properties ?? new Dictionary<string, LlmToolParameterProperty>())
        {
            var item = new JObject
            {
                ["type"] = property.Value.Type.Value
            };
            if (!string.IsNullOrEmpty(property.Value.Description))
                item["description"] = property.Value.Description;

            properties[property.Key] = item;
        }

        var required = new JArray();
        foreach (var name in parameters?.Required ?? [])
            required.Add(name);

        return new JObject
        {
            ["type"]       = "object",
            ["properties"] = properties,
            ["required"]   = required
        };
    }
}

/// <summary>
///     Opis funkcji narzędzia w natywnym formacie Ollama.
/// </summary>
internal sealed class OllamaToolFunction
{
    public required string Name        { get; set; }
    public          string Description { get; set; } = string.Empty;
    public          JObject Parameters { get; set; } = new();
}
