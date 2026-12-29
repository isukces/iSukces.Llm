#pragma warning disable CS0618
using System.Collections.Generic;
using System.Linq;
using iSukces.Llm.Common.Domain;
using iSukces.Llm.Common.Hosts;
using iSukces.Llm.Common.Schema;
using iSukces.Llm.Common.Streaming;

namespace iSukces.Llm.Common.Protocols.Ollama;

/// <summary>
///     Adapter natywnego protokołu Ollama (POST /api/chat, GET /api/tags).
///     Ten adapter nie jest tym samym co wariant zgodny z API OpenAI udostępniany
///     przez Ollama pod <c>/v1</c> - różnią się ścieżkami, formatem odpowiedzi
///     (brak tablicy <c>choices</c>, osobne liczniki tokenów) oraz sposobem
///     wskazywania wyniku narzędzia.
/// </summary>
public sealed class OllamaProtocol : ILlmProtocol
{
    private readonly LlmHostProfile _hostProfile;

    /// <summary>
    ///     Tworzy adapter natywnego protokołu Ollama dla hosta o podanym profilu.
    /// </summary>
    public OllamaProtocol(LlmHostProfile? hostProfile = null)
    {
        _hostProfile = hostProfile ?? LlmHostProfiles.Ollama;
    }

    /// <inheritdoc />
    public LlmHostProfile HostProfile => _hostProfile;

    /// <summary>
    ///     Ścieżka wywołania rozmowy w natywnym API Ollama.
    /// </summary>
    public string ChatCompletionsPath => "/api/chat";

    /// <summary>
    ///     Ścieżka wywołania listy modeli w natywnym API Ollama.
    /// </summary>
    public string ModelsPath => "/api/tags";

    /// <summary>
    ///     Cechy generatora schematów JSON wymagane przez hosta.
    ///     Ollama akceptuje referencje <c>$ref</c> w schemacie, dlatego nie ograniczamy
    ///     generatora.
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

        var message = response.Message;
        var calls   = message?.ToolCalls?.Select((x, i) => ToLegacyToolCall(x, i)).ToArray() ?? [];

        return new TOut
        {
            Id      = string.Empty,
            Object  = "chat.completion",
            Created = 0,
            Model   = response.Model,
            Choices =
            [
                new ChatResponseChoice
                {
                    Index        = 0,
                    FinishReason = new AiFinishReason(ResolveFinishReason(response, calls.Length > 0)),
                    Message = new ChatResponseMessage
                    {
                        Role      = MessageRole.Assistant,
                        Content   = message?.Content ?? string.Empty,
                        ToolCalls = calls
                    }
                }
            ],
            Usage = new AiUsage
            {
                PromptTokens     = response.PromptEvalCount,
                CompletionTokens = response.EvalCount,
                TotalTokens      = response.PromptEvalCount + response.EvalCount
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
    ///     Deserializuje odpowiedź listy modeli w natywnym formacie Ollama.
    /// </summary>
    public List<LlmModel> DeserializeModels(string json)
    {
        ArgumentNullException.ThrowIfNull(json);

        var response = JsonConvert.DeserializeObject<OllamaModelsResponse>(json, LlmJsonUtils.DefaultSettings);
        if (response is null)
            throw new ArgumentNullException(nameof(json), "Odpowiedź hosta nie zawiera listy modeli.");

        return response.ToModelList();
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
                var proxy = OllamaChatRequest.From(request);
                return JsonConvert.SerializeObject(proxy, settings);
            }
            case Conversation conversation:
            {
                var proxy = OllamaChatRequest.From(conversation);
                return JsonConvert.SerializeObject(proxy, settings);
            }
            case ToolDefinitionFunction function:
            {
                var proxy = OllamaToolDefinition.FromLegacyModel(function);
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

        var proxy = OllamaChatRequest.From(conversation);
        return JsonConvert.SerializeObject(proxy, settings);
    }

    /// <summary>
    ///     Natywny protokół Ollama przesyła strumień jako kolejne obiekty JSON
    ///     rozdzielone znakiem nowej linii.
    /// </summary>
    public LlmStreamFraming StreamFraming => LlmStreamFraming.NewLineDelimitedJson;

    /// <summary>
    ///     Serializuje rozmowę do postaci żądania strumieniowego.
    /// </summary>
    public string SerializeStreaming(Conversation conversation, bool humanFriendly = false)
    {
        var settings = humanFriendly
            ? LlmJsonUtils.IndentedSettings
            : LlmJsonUtils.DefaultSettings;

        var proxy = OllamaChatRequest.FromStreaming(conversation);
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

        var chunk = JsonConvert.DeserializeObject<OllamaStreamChunk>(json, LlmJsonUtils.DefaultSettings);
        if (chunk is null)
            return [];

        return chunk.ToStreamEvents();
    }

    private static OllamaChatResponse Deserialize(string json)
    {
        ArgumentNullException.ThrowIfNull(json);

        var response = JsonConvert.DeserializeObject<OllamaChatResponse>(json, LlmJsonUtils.DefaultSettings);
        if (response is null)
            throw new ArgumentNullException(nameof(json), "Odpowiedź hosta nie zawiera obiektu rozmowy.");

        return response;
    }

    private static string ResolveFinishReason(OllamaChatResponse response, bool hasToolCalls)
    {
        if (hasToolCalls)
            return "tool_calls";

        return response.DoneReason ?? string.Empty;
    }

    private static ToolsCallFuntion ToLegacyToolCall(OllamaToolCall call, int index)
    {
        var name = call.Function.Name;

        return new ToolsCallFuntion
        {
            Id        = $"call_{name}_{index}",
            Name      = name,
            Arguments = call.Function.Arguments
        };
    }
}

#pragma warning restore CS0618
