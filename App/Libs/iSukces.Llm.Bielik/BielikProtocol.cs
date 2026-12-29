#pragma warning disable CS0618
using iSukces.Llm.Bielik.Model;
using iSukces.Llm.Common;
using iSukces.Llm.Common.Domain;
using iSukces.Llm.Common.Hosts;
using iSukces.Llm.Common.Schema;

namespace iSukces.Llm.Bielik;

public sealed class BielikProtocol : ILlmProtocol
{
    public BielikProtocol(ServerType serverType = ServerType.Unknown)
    {
        ServerType = serverType;
    }

    public ServerType ServerType { get; set; }

    /// <summary>
    ///     Ten adapter nie implementuje strumieniowej odpowiedzi - strumień obsługują
    ///     adaptery protokołu OpenAI i natywnego protokołu Ollama.
    /// </summary>
    public bool SupportsStreaming => false;

    /// <summary>
    ///     Profil hosta obsługiwanego przez ten adapter. Wariant LM Studio korzysta z profilu
    ///     LM Studio, wariant ogólny - z profilu hosta zgodnego z API OpenAI.
    /// </summary>
    public LlmHostProfile HostProfile => ServerType == ServerType.LmStudio
        ? LlmHostProfiles.LmStudio
        : LlmHostProfiles.OpenAiCompatible;
    /*private static LlmChatResponseChoiceMessageToolsCallFuntion? Convert(BielikLlmChatResponseChoiceMessageToolsCallFuntion? src)
    {
        if (src is null) return null;
        return new LlmChatResponseChoiceMessageToolsCallFuntion
        {
            Name      = src.Name,
            Arguments = DeserializeToToken(src.Arguments)
        };
    }*/

    private static JToken? DeserializeToToken(string? src)
    {
        if (string.IsNullOrEmpty(src))
            return null;
        return LlmJsonUtils.Deserialize<JToken>(src);
    }

    public TOut DeserializeChatResponse(string json)
    {
        var b = JsonConvert.DeserializeObject<BielikLlmChatResponse>(json, LlmJsonUtils.DefaultSettings);
        if (b is null)
            throw new ArgumentNullException(nameof(b));
        return new TOut
        {
            Created = b.Created,
            Id      = b.Id,
            Model   = b.Model,
            Object  = b.Object,
            Choices = BielikModelConverter.ConvertBielikChatResponseChoices(b.Choices),
            Usage   = b.Usage
        };
    }

    /// <summary>
    ///     Deserializuje odpowiedź hosta do postaci modelu domenowego.
    /// </summary>
    public ConversationResponse DeserializeConversationResponse(string json)
    {
        var b = JsonConvert.DeserializeObject<BielikLlmChatResponse>(json, LlmJsonUtils.DefaultSettings);
        if (b is null)
            throw new ArgumentNullException(nameof(b));

        var choices = b.Choices.Select(x => x.ToDomainModel()).ToArray();
        var usage   = new TokenUsage(b.Usage.PromptTokens, b.Usage.CompletionTokens, b.Usage.TotalTokens);

        return new ConversationResponse(b.Id, new LlmModelId(b.Model), choices, usage);
    }


    public string Serialize<T>(T obj, bool humanFriendly = false)
    {
        var settings = humanFriendly
            ? LlmJsonUtils.IndentedSettings
            : LlmJsonUtils.DefaultSettings;
        switch (obj)
        {
            case ChatRequest r:
            {
                var proxy = BielikLlmChatRequest.From(r, ServerType);
                return JsonConvert.SerializeObject(proxy, settings);
            }
            case Conversation c:
            {
                var proxy = BielikLlmChatRequest.From(c, ServerType);
                return JsonConvert.SerializeObject(proxy, settings);
            }
            case ToolDefinitionFunction f:
            {
                var proxy = BielikToolDefinition.FromCommonModel(f);
                return JsonConvert.SerializeObject(proxy, settings);
            }
            default:
            {
                var json = JsonConvert.SerializeObject(obj, settings);
                return json;
            }
        }
    }

    /// <summary>
    ///     Serializuje rozmowę do postaci żądania zrozumiałej dla hosta.
    /// </summary>
    public string Serialize(Conversation conversation, bool humanFriendly = false)
    {
        var settings = humanFriendly
            ? LlmJsonUtils.IndentedSettings
            : LlmJsonUtils.DefaultSettings;
        var proxy = BielikLlmChatRequest.From(conversation, ServerType);
        return JsonConvert.SerializeObject(proxy, settings);
    }

    public JSchemaFeatures GetFeatures()
    {
        return HostProfile.SchemaFeatures;
    }
}

public enum ServerType
{
    Unknown,
    LmStudio
}

#pragma warning restore CS0618
