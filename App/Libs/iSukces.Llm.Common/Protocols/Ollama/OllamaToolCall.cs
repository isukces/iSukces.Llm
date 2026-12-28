using System.Globalization;
using System.Linq;
using iSukces.Llm.Common.Domain;

namespace iSukces.Llm.Common.Protocols.Ollama;

/// <summary>
///     Wywołanie narzędzia w natywnym formacie Ollama.
///     Różnica względem API OpenAI: Ollama nie nadaje wywołaniu identyfikatora,
///     a argumenty przesyła jako obiekt JSON (a nie tekst).
/// </summary>
internal sealed class OllamaToolCall
{
    public required OllamaToolCallFunction Function { get; set; }

    /// <summary>
    ///     Buduje wywołanie transportowe z wywołania modelu domenowego.
    /// </summary>
    public static OllamaToolCall FromDomainModel(ToolCall call)
    {
        ArgumentNullException.ThrowIfNull(call);

        return new OllamaToolCall
        {
            Function = new OllamaToolCallFunction
            {
                Name      = call.Name.Value,
                Arguments = ToArguments(call.Arguments)
            }
        };
    }

    /// <summary>
    ///     Buduje wywołanie transportowe z dotychczasowego modelu wywołania.
    /// </summary>
    public static OllamaToolCall FromLegacyModel(ToolsCallFuntion call)
    {
        ArgumentNullException.ThrowIfNull(call);

        return new OllamaToolCall
        {
            Function = new OllamaToolCallFunction
            {
                Name      = call.Name,
                Arguments = ToArguments(call.Arguments)
            }
        };
    }

    /// <summary>
    ///     Buduje wywołanie modelu domenowego z wywołania transportowego.
    ///     Ollama nie przesyła identyfikatora wywołania, więc jest on syntetyzowany
    ///     na podstawie nazwy narzędzia i pozycji wywołania w odpowiedzi.
    /// </summary>
    public ToolCall ToDomainModel(int index)
    {
        var name = new ToolName(Function.Name);
        var id   = new ToolCallId(SynthesizeId(name.Value, index));

        return new ToolCall(id, name, Function.Arguments);
    }

    /// <summary>
    ///     Argumenty wywołania w formacie Ollama - obiekt JSON.
    /// </summary>
    private static JObject ToArguments(JToken? arguments)
    {
        if (arguments is null)
            return new JObject();

        if (arguments is JObject obj)
            return obj;

        if (arguments.Type == JTokenType.String)
        {
            var text = arguments.Value<string>();
            if (string.IsNullOrWhiteSpace(text))
                return new JObject();

            try
            {
                var parsed = JToken.Parse(text);
                return parsed as JObject ?? new JObject { ["value"] = parsed };
            }
            catch (JsonReaderException)
            {
                // Host może zwrócić argumenty, które nie są poprawnym JSON-em.
                // W takiej sytuacji zachowujemy surową treść, aby nie gubić informacji.
                return new JObject { ["value"] = text };
            }
        }

        return new JObject { ["value"] = arguments };
    }

    private static string SynthesizeId(string toolName, int index)
    {
        return string.Create(CultureInfo.InvariantCulture, $"call_{toolName}_{index}");
    }
}

/// <summary>
///     Opis funkcji wywoływanej przez model w natywnym formacie Ollama.
/// </summary>
internal sealed class OllamaToolCallFunction
{
    public required string Name { get; set; }

    /// <summary>
    ///     Argumenty wywołania jako obiekt JSON.
    /// </summary>
    public JObject Arguments { get; set; } = new();
}
