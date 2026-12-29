#pragma warning disable CS0618
using System;
using System.Collections.Generic;
using System.Linq;
using iSukces.Llm.Common.Domain;
using iSukces.Llm.Common.Hosts;
using iSukces.Llm.Common.Schema;
using iSukces.Llm.Common.Streaming;

namespace iSukces.Llm.Common.Protocols.OpenAi;

/// <summary>
///     Adapter protokołu zgodnego z API OpenAI (POST /chat/completions, GET /models).
///     Obsługuje rozmowę, listę modeli, narzędzia oraz odpowiedzi strukturalne w formacie
///     <c>json_schema</c>. Zakres operacji odpowiada udokumentowanemu interfejsowi
///     <c>POST /v1/chat/completions</c> oraz <c>GET /v1/models</c>.
/// </summary>
public sealed class OpenAiProtocol : ILlmProtocol
{
    private readonly LlmHostProfile _hostProfile;

    /// <summary>
    ///     Tworzy adapter protokołu zgodnego z API OpenAI dla hosta o podanym profilu.
    ///     Domyślnie używany jest profil oficjalnego API OpenAI.
    /// </summary>
    public OpenAiProtocol(LlmHostProfile? hostProfile = null)
    {
        _hostProfile = hostProfile ?? LlmHostProfiles.OpenAi;
    }

    /// <inheritdoc />
    public LlmHostProfile HostProfile => _hostProfile;

    /// <summary>
    ///     Ścieżka wywołania rozmowy.
    /// </summary>
    public string ChatCompletionsPath => "/chat/completions";

    /// <summary>
    ///     Ścieżka wywołania listy modeli.
    /// </summary>
    public string ModelsPath => "/models";

    /// <summary>
    ///     Cechy generatora schematów JSON wymagane przez hosta.
    ///     API OpenAI nie akceptuje referencji <c>$ref</c> w schemacie odpowiedzi strukturalnej.
    /// </summary>
    public JSchemaFeatures GetFeatures()
    {
        return _hostProfile.SchemaFeatures;
    }

    /// <summary>
    ///     Deserializuje odpowiedź hosta do postaci dotychczasowego modelu.
    /// </summary>
    public TOut DeserializeChatResponse(string json)
    {
        var response = Deserialize(json);

        return new TOut
        {
            Id      = response.Id,
            Object  = response.Object,
            Created = response.Created,
            Model   = response.Model,
            Choices = response.Choices.Select(ToLegacyChoice).ToArray(),
            Usage   = new AiUsage
            {
                PromptTokens     = response.Usage.PromptTokens,
                CompletionTokens = response.Usage.CompletionTokens,
                TotalTokens      = response.Usage.TotalTokens
            }
        };
    }

    /// <summary>
    ///     Deserializuje odpowiedź hosta do postaci modelu domenowego.
    /// </summary>
    public ConversationResponse DeserializeConversationResponse(string json)
    {
        return Deserialize(json).ToDomainModel();
    }

    /// <summary>
    ///     Serializuje obiekt do postaci żądania zrozumiałej dla hosta.
    /// </summary>
    public string Serialize<T>(T obj, bool humanFriendly = false)
    {
        var settings = humanFriendly
            ? LlmJsonUtils.IndentedSettings
            : LlmJsonUtils.DefaultSettings;

        switch (obj)
        {
            case ChatRequest request:
            {
                var proxy = OpenAiChatRequest.From(request);
                return JsonConvert.SerializeObject(proxy, settings);
            }
            case Conversation conversation:
            {
                var proxy = OpenAiChatRequest.From(conversation);
                return JsonConvert.SerializeObject(proxy, settings);
            }
            case ToolDefinitionFunction function:
            {
                var proxy = OpenAiToolDefinition.FromLegacyModel(function);
                return JsonConvert.SerializeObject(proxy, settings);
            }
            default:
            {
                return JsonConvert.SerializeObject(obj, settings);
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

        var proxy = OpenAiChatRequest.From(conversation);
        return JsonConvert.SerializeObject(proxy, settings);
    }

    /// <summary>
    ///     Serializuje rozmowę do postaci żądania strumieniowego.
    /// </summary>
    public string SerializeStreaming(Conversation conversation, bool humanFriendly = false)
    {
        var settings = humanFriendly
            ? LlmJsonUtils.IndentedSettings
            : LlmJsonUtils.DefaultSettings;

        var proxy = OpenAiChatRequest.FromStreaming(conversation);
        return JsonConvert.SerializeObject(proxy, settings);
    }

    /// <summary>
    ///     Parsuje fragment strumienia odpowiedzi do zdarzeń modelu domenowego.
    /// </summary>
    public IEnumerable<LlmStreamEvent> ParseStreamChunk(string json)
    {
        ArgumentNullException.ThrowIfNull(json);

        if (string.IsNullOrWhiteSpace(json))
            return [];

        var chunk = JsonConvert.DeserializeObject<OpenAiStreamChunk>(json, LlmJsonUtils.DefaultSettings);
        if (chunk is null)
            return [];

        return chunk.ToStreamEvents();
    }

    private static OpenAiChatResponse Deserialize(string json)
    {
        ArgumentNullException.ThrowIfNull(json);

        var response = JsonConvert.DeserializeObject<OpenAiChatResponse>(json, LlmJsonUtils.DefaultSettings);
        if (response is null)
            throw new ArgumentNullException(nameof(json), "Odpowiedź hosta nie zawiera obiektu rozmowy.");

        return response;
    }

    private static ChatResponseChoice ToLegacyChoice(OpenAiChatResponseChoice choice)
    {
        var message = choice.Message;

        return new ChatResponseChoice
        {
            Index = choice.Index,
            FinishReason = new AiFinishReason(choice.FinishReason),
            Message = new ChatResponseMessage
            {
                Role      = MessageRole.Assistant,
                Content   = message?.Content ?? string.Empty,
                ToolCalls = message?.ToolCalls?.Select(ToLegacyToolCall).ToArray() ?? []
            }
        };
    }

    private static ToolsCallFuntion ToLegacyToolCall(OpenAiToolCall call)
    {
        return new ToolsCallFuntion
        {
            Id        = call.Id,
            Name      = call.Function.Name,
            Arguments = call.Function.ParseArguments()
        };
    }
}

#pragma warning restore CS0618
