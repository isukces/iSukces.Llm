using iSukces.Llm.Common.Domain;

namespace iSukces.Llm.Common.Tools.Execution;

/// <summary>
///     Wynik sprawdzenia argumentów wywołania narzędzia.
/// </summary>
public sealed class ToolArgumentValidationResult
{
    private ToolArgumentValidationResult(bool isValid, string? error)
    {
        IsValid = isValid;
        Error   = error;
    }

    /// <summary>
    ///     Informacja, czy argumenty spełniają zadeklarowane wymagania.
    /// </summary>
    public bool IsValid { get; }

    /// <summary>
    ///     Opis błędu. Uzupełniony tylko dla argumentów niespełniających wymagań.
    /// </summary>
    public string? Error { get; }

    public static ToolArgumentValidationResult Valid { get; } = new(true, null);

    public static ToolArgumentValidationResult Invalid(string error)
    {
        return new ToolArgumentValidationResult(false, error);
    }
}

/// <summary>
///     Sprawdza, czy argumenty wywołania narzędzia są zgodne z deklarowanym schematem parametrów.
///     Sprawdzenie obejmuje obecność wymaganych właściwości; nie obejmuje walidacji typów wartości,
///     ponieważ hosty zwracają argumenty jako surowy JSON.
/// </summary>
public static class ToolArgumentValidator
{
    public static ToolArgumentValidationResult Validate(ToolSpec spec, ToolArguments arguments)
    {
        ArgumentNullException.ThrowIfNull(spec);
        ArgumentNullException.ThrowIfNull(arguments);

        var parameters = spec.Parameters;
        if (parameters is null)
            return ToolArgumentValidationResult.Valid;

        var values = arguments.ToDictionary();

        foreach (var required in parameters.Required)
        {
            if (!values.ContainsKey(required))
            {
                var message = $"Brak wymaganego argumentu '{required}' narzędzia '{spec.Name.Value}'.";
                return ToolArgumentValidationResult.Invalid(message);
            }
        }

        foreach (var property in parameters.Properties)
        {
            if (!values.TryGetValue(property.Key, out var value))
                continue;

            if (value is null)
            {
                var message = $"Argument '{property.Key}' narzędzia '{spec.Name.Value}' nie może mieć wartości null.";
                return ToolArgumentValidationResult.Invalid(message);
            }
        }

        return ToolArgumentValidationResult.Valid;
    }
}
