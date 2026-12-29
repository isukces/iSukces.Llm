#pragma warning disable CS0618
using System.Linq;
using iSukces.Llm.Common.Domain;
using iSukces.Llm.Common.Schema;
using ToolSpec = iSukces.Llm.Common.Domain.ToolSpec;

namespace iSukces.Llm.Common.Protocols.Ollama;

/// <summary>
///     Żądanie rozmowy w natywnym formacie Ollama (POST /api/chat).
///     Różnice względem API OpenAI: brak <c>tool_choice</c>, opcje modelu w obiekcie
///     <c>options</c>, odpowiedź strukturalna w polu <c>format</c> oraz obowiązkowe
///     wyłączenie strumienia (<c>stream: false</c>) w trybie bezstrumieniowym.
/// </summary>
internal sealed class OllamaChatRequest
{
    public required string             Model     { get; set; }
    public          OllamaChatMessage[] Messages { get; set; } = [];

    /// <summary>
    ///     Definicje narzędzi udostępnianych modelowi.
    /// </summary>
    public OllamaToolDefinition[]? Tools { get; set; }

    /// <summary>
    ///     Schemat oczekiwanej odpowiedzi. Ollama przyjmuje obiekt JSON Schema bezpośrednio.
    /// </summary>
    public JObject? Format { get; set; }

    /// <summary>
    ///     Opcje modelu (np. temperatura).
    /// </summary>
    public OllamaOptions? Options { get; set; }

    /// <summary>
    ///     Ollama domyślnie przesyła odpowiedź strumieniowo. Tryb bezstrumieniowy
    ///     wymaga jawnego wyłączenia strumienia.
    /// </summary>
    public bool Stream { get; set; }

    public bool ShouldSerializeTools()
    {
        return Tools is { Length: > 0 };
    }

    public bool ShouldSerializeFormat()
    {
        return Format is not null;
    }

    public bool ShouldSerializeOptions()
    {
        return Options is not null;
    }

    /// <summary>
    ///     Buduje żądanie z modelu domenowego rozmowy.
    /// </summary>
    public static OllamaChatRequest From(Conversation conversation)
    {
        ArgumentNullException.ThrowIfNull(conversation);

        var tools = conversation.Tools.Select(OllamaToolDefinition.FromDomainModel).ToArray();

        return new OllamaChatRequest
        {
            Model     = conversation.Model.Value,
            Messages  = conversation.Messages.Select(OllamaChatMessage.FromDomainModel).ToArray(),
            Tools     = tools.Length > 0 ? tools : null,
            Format    = ToFormat(conversation.ResponseFormat),
            Options   = ToOptions(conversation.Temperature),
            Stream    = false
        };
    }

    /// <summary>
    ///     Buduje żądanie strumieniowe z modelu domenowego rozmowy.
    /// </summary>
    public static OllamaChatRequest FromStreaming(Conversation conversation)
    {
        var request = From(conversation);
        request.Stream = true;
        return request;
    }

    /// <summary>
    ///     Buduje żądanie z dotychczasowego modelu <see cref="ChatRequest" />.
    /// </summary>
    public static OllamaChatRequest From(ChatRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var tools = request.Tools.Tools.OfType<ToolDefinitionFunction>()
            .Select(OllamaToolDefinition.FromLegacyModel)
            .ToArray();

        return new OllamaChatRequest
        {
            Model    = request.Model,
            Messages = request.Messages.Select(OllamaChatMessage.FromLegacyModel).ToArray(),
            Tools    = tools.Length > 0 ? tools : null,
            Format   = ToFormat(request.ExtraBody),
            Options  = ToOptions(request.Temperature),
            Stream   = false
        };
    }

    private static JObject? ToFormat(ResponseFormat? format)
    {
        if (format is null)
            return null;

        return format.Schema.JObject;
    }

    private static JObject? ToFormat(IExtraBody? extraBody)
    {
        if (extraBody is ExtraBodyGuidedJson guided)
            return guided.Schema.JObject;

        return null;
    }

    private static OllamaOptions? ToOptions(double? temperature)
    {
        if (!temperature.HasValue)
            return null;

        return new OllamaOptions
        {
            Temperature = temperature
        };
    }
}

/// <summary>
///     Opcje modelu przekazywane w polu <c>options</c> żądania Ollama.
/// </summary>
internal sealed class OllamaOptions
{
    public double? Temperature { get; set; }

    public bool ShouldSerializeTemperature()
    {
        return Temperature.HasValue;
    }
}

#pragma warning restore CS0618
