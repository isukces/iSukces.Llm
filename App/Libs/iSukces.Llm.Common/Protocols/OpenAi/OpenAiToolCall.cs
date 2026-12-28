using iSukces.Llm.Common.Domain;

namespace iSukces.Llm.Common.Protocols.OpenAi;

/// <summary>
///     Wywołanie narzędzia w formacie API OpenAI.
/// </summary>
internal sealed class OpenAiToolCall
{
    public required string                Id       { get; set; }
    public          string                Type     { get; set; } = "function";
    public required OpenAiToolCallFunction Function { get; set; }

    /// <summary>
    ///     Buduje wywołanie transportowe z wywołania modelu domenowego.
    /// </summary>
    public static OpenAiToolCall FromDomainModel(ToolCall call)
    {
        ArgumentNullException.ThrowIfNull(call);

        return new OpenAiToolCall
        {
            Id       = call.Id.Value,
            Function = new OpenAiToolCallFunction
            {
                Name      = call.Name.Value,
                Arguments = ToArgumentsString(call.Arguments)
            }
        };
    }

    /// <summary>
    ///     Buduje wywołanie transportowe z dotychczasowego modelu wywołania.
    /// </summary>
    public static OpenAiToolCall FromLegacyModel(ToolsCallFuntion call)
    {
        ArgumentNullException.ThrowIfNull(call);

        return new OpenAiToolCall
        {
            Id       = call.Id,
            Function = new OpenAiToolCallFunction
            {
                Name      = call.Name,
                Arguments = ToArgumentsString(call.Arguments)
            }
        };
    }

    /// <summary>
    ///     Buduje wywołanie modelu domenowego z wywołania transportowego.
    /// </summary>
    public ToolCall ToDomainModel()
    {
        return new ToolCall(
            new ToolCallId(Id),
            new ToolName(Function.Name),
            Function.ParseArguments());
    }

    /// <summary>
    ///     Argumenty wywołania w formacie API OpenAI - obiekt JSON zakodowany jako tekst.
    /// </summary>
    private static string ToArgumentsString(JToken? arguments)
    {
        if (arguments is null)
            return "{}";

        if (arguments.Type == JTokenType.String)
        {
            var text = arguments.Value<string>();
            return string.IsNullOrWhiteSpace(text) ? "{}" : text;
        }

        return arguments.ToString(Formatting.None);
    }
}

/// <summary>
///     Opis funkcji wywoływanej przez model w formacie API OpenAI.
/// </summary>
internal sealed class OpenAiToolCallFunction
{
    public required string Name { get; set; }

    /// <summary>
    ///     Argumenty wywołania zakodowane jako tekst JSON.
    /// </summary>
    public string Arguments { get; set; } = "{}";

    /// <summary>
    ///     Odczytuje argumenty wywołania jako drzewo JSON.
    /// </summary>
    public JToken? ParseArguments()
    {
        if (string.IsNullOrWhiteSpace(Arguments))
            return null;

        try
        {
            return JToken.Parse(Arguments);
        }
        catch (JsonReaderException)
        {
            // Host może zwrócić argumenty, które nie są poprawnym JSON-em.
            // W takiej sytuacji zachowujemy surową treść, aby nie gubić informacji.
            return new JValue(Arguments);
        }
    }
}
