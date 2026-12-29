#pragma warning disable CS0618
using System.Linq;
using iSukces.Llm.Common.Domain;
using iSukces.Llm.Common.Schema;
using ToolSpec = iSukces.Llm.Common.Domain.ToolSpec;

namespace iSukces.Llm.Common.Protocols.OpenAi;

/// <summary>
///     Żądanie rozmowy w formacie API OpenAI (POST /chat/completions).
/// </summary>
internal sealed class OpenAiChatRequest
{
    public required string            Model        { get; set; }
    public          OpenAiChatMessage[] Messages    { get; set; } = [];
    public          OpenAiToolDefinition[]? Tools   { get; set; }
    public          ToolChoice         ToolChoice  { get; set; }
    public          double?            Temperature { get; set; }

    /// <summary>
    ///     Żądanie odpowiedzi strukturalnej w formacie <c>json_schema</c>.
    /// </summary>
    public JObject? ResponseFormat { get; set; }

    /// <summary>
    ///     Flaga strumieniowej transmisji odpowiedzi. W trybie bezstrumieniowym
    ///     pole nie jest wysyłane - host sam wybiera tryb.
    /// </summary>
    public bool Stream { get; set; }

    public bool ShouldSerializeStream()
    {
        return Stream;
    }

    public bool ShouldSerializeTools()
    {
        return Tools is { Length: > 0 };
    }

    public bool ShouldSerializeToolChoice()
    {
        return ShouldSerializeTools() && ToolChoice != ToolChoice.Empty;
    }

    public bool ShouldSerializeTemperature()
    {
        return Temperature.HasValue;
    }

    public bool ShouldSerializeResponseFormat()
    {
        return ResponseFormat is not null;
    }

    /// <summary>
    ///     Buduje żądanie z modelu domenowego rozmowy.
    /// </summary>
    public static OpenAiChatRequest From(Conversation conversation)
    {
        ArgumentNullException.ThrowIfNull(conversation);

        var tools = conversation.Tools.Select(OpenAiToolDefinition.FromDomainModel).ToArray();

        return new OpenAiChatRequest
        {
            Model          = conversation.Model.Value,
            Messages       = conversation.Messages.Select(OpenAiChatMessage.FromDomainModel).ToArray(),
            Tools          = tools.Length > 0 ? tools : null,
            ToolChoice     = ResolveToolChoice(conversation.ToolChoice, tools.Length > 0),
            Temperature    = conversation.Temperature,
            ResponseFormat = ToResponseFormat(conversation.ResponseFormat)
        };
    }

    /// <summary>
    ///     Buduje żądanie strumieniowe z modelu domenowego rozmowy.
    /// </summary>
    public static OpenAiChatRequest FromStreaming(Conversation conversation)
    {
        var request = From(conversation);
        request.Stream = true;
        return request;
    }

    /// <summary>
    ///     Buduje żądanie z dotychczasowego modelu <see cref="ChatRequest" />.
    /// </summary>
    public static OpenAiChatRequest From(ChatRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var tools = request.Tools.Tools.OfType<ToolDefinitionFunction>()
            .Select(OpenAiToolDefinition.FromLegacyModel)
            .ToArray();

        return new OpenAiChatRequest
        {
            Model          = request.Model,
            Messages       = request.Messages.Select(OpenAiChatMessage.FromLegacyModel).ToArray(),
            Tools          = tools.Length > 0 ? tools : null,
            ToolChoice     = ResolveToolChoice(request.ToolChoice, tools.Length > 0),
            Temperature    = request.Temperature,
            ResponseFormat = ToResponseFormat(request.ExtraBody)
        };
    }

    private static ToolChoice ResolveToolChoice(ToolChoice requested, bool hasTools)
    {
        if (!hasTools)
            return ToolChoice.Empty;

        return requested == ToolChoice.Empty ? ToolChoice.Auto : requested;
    }

    private static JObject? ToResponseFormat(ResponseFormat? format)
    {
        if (format is null)
            return null;

        return ResponseFormatSerializer.ToJsonSchemaObject(format);
    }

    private static JObject? ToResponseFormat(IExtraBody? extraBody)
    {
        if (extraBody is ExtraBodyGuidedJson guided)
            return ResponseFormatSerializer.ToJsonSchemaObject(new ResponseFormat(guided.Schema));

        return null;
    }
}

#pragma warning restore CS0618
