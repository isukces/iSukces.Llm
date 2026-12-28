using System.Collections.Generic;
using System.Linq;
using iSukces.Llm.Common;
using iSukces.Llm.Common.Domain;
using iSukces.Llm.Common.Protocols.Ollama;
using iSukces.Llm.Common.Schema;
using Newtonsoft.Json.Linq;
using Xunit;

namespace Bielik.Common.Tests;

/// <summary>
///     Testy kontraktowe natywnego adaptera Ollama. Wszystkie testy działają offline -
///     korzystają z zapisanych przykładów żądań i odpowiedzi.
/// </summary>
public class OllamaProtocolTests
{
    private const string ResponseWithoutToolCalls = """
    {
        "model": "llama3.2",
        "created_at": "2025-07-07T20:22:19.184789Z",
        "message": {
            "role": "assistant",
            "content": "Cześć!"
        },
        "done": true,
        "done_reason": "stop",
        "total_duration": 182242375,
        "load_duration": 41295167,
        "prompt_eval_count": 11,
        "prompt_eval_duration": 13074791,
        "eval_count": 18,
        "eval_duration": 115959084
    }
    """;

    private const string ResponseWithToolCalls = """
    {
        "model": "llama3.2",
        "created_at": "2025-07-07T20:22:19.184789Z",
        "message": {
            "role": "assistant",
            "content": "",
            "tool_calls": [
                {
                    "function": {
                        "name": "get_weather",
                        "arguments": { "city": "Tokyo" }
                    }
                }
            ]
        },
        "done": true,
        "done_reason": "stop",
        "prompt_eval_count": 169,
        "eval_count": 15
    }
    """;

    private const string ModelsResponse = """
    {
        "models": [
            {
                "name": "llama3.2:latest",
                "model": "llama3.2:latest",
                "modified_at": "2025-10-03T23:34:03.409490317-07:00",
                "size": 2019393189,
                "digest": "c6eb396dbd5992bbe3f5cdb947e8bbc0ee413d7c17e2beaae69f5d569cf982eb",
                "details": {
                    "format": "gguf",
                    "family": "llama",
                    "families": [ "llama" ],
                    "parameter_size": "3.2B",
                    "quantization_level": "Q4_K_M"
                }
            }
        ]
    }
    """;

    private readonly OllamaProtocol _protocol = new();

    [Fact]
    public void T01_Protocol_Should_Expose_Native_Ollama_Paths()
    {
        Assert.Equal("/api/chat", _protocol.ChatCompletionsPath);
        Assert.Equal("/api/tags", _protocol.ModelsPath);
    }

    [Fact]
    public void T02_Serialize_Conversation_Should_Produce_Native_Ollama_Request()
    {
        var conversation = new Conversation(new LlmModelId("llama3.2"),
        [
            ConversationMessage.System("Jesteś asystentem."),
            ConversationMessage.User("Cześć")
        ]);

        var json = JObject.Parse(_protocol.Serialize(conversation));
        var messages = (JArray)json["messages"]!;

        Assert.Equal("llama3.2", json["model"]!.Value<string>());
        Assert.Equal(2, messages.Count);
        Assert.Equal("system", messages[0]["role"]!.Value<string>());
        Assert.Equal("Jesteś asystentem.", messages[0]["content"]!.Value<string>());
        Assert.Equal("user", messages[1]["role"]!.Value<string>());
        Assert.Equal("Cześć", messages[1]["content"]!.Value<string>());
    }

    [Fact]
    public void T03_Serialize_Conversation_Should_Disable_Streaming()
    {
        var conversation = new Conversation(new LlmModelId("llama3.2"),
        [
            ConversationMessage.User("Cześć")
        ]);

        var json = JObject.Parse(_protocol.Serialize(conversation));

        Assert.False(json["stream"]!.Value<bool>());
    }

    [Fact]
    public void T04_Serialize_Conversation_Should_Not_Emit_Empty_Optional_Fields()
    {
        var conversation = new Conversation(new LlmModelId("llama3.2"),
        [
            ConversationMessage.User("Cześć")
        ]);

        var json = JObject.Parse(_protocol.Serialize(conversation));

        Assert.Null(json["tools"]);
        Assert.Null(json["format"]);
        Assert.Null(json["options"]);
    }

    [Fact]
    public void T05_Serialize_Conversation_Should_Not_Emit_Tool_Choice()
    {
        var conversation = new Conversation(new LlmModelId("llama3.2"),
        [
            ConversationMessage.User("Jaka jest pogoda?")
        ])
        {
            Tools = [CreateWeatherTool()]
        };

        var json = JObject.Parse(_protocol.Serialize(conversation));

        // Natywny protokół Ollama nie przewiduje pola tool_choice.
        Assert.Null(json["tool_choice"]);
    }

    [Fact]
    public void T06_Serialize_Conversation_With_Tools_Should_Emit_Function_Definitions()
    {
        var conversation = new Conversation(new LlmModelId("llama3.2"),
        [
            ConversationMessage.User("Jaka jest pogoda?")
        ])
        {
            Tools = [CreateWeatherTool()]
        };

        var json = JObject.Parse(_protocol.Serialize(conversation));
        var tools = (JArray)json["tools"]!;

        Assert.Single(tools);
        Assert.Equal("function", tools[0]["type"]!.Value<string>());
        Assert.Equal("get_current_weather", tools[0]["function"]!["name"]!.Value<string>());
        Assert.Equal("object", tools[0]["function"]!["parameters"]!["type"]!.Value<string>());
        Assert.Equal("string", tools[0]["function"]!["parameters"]!["properties"]!["location"]!["type"]!.Value<string>());
    }

    [Fact]
    public void T07_Serialize_Conversation_With_Temperature_Should_Emit_Options()
    {
        var conversation = new Conversation(new LlmModelId("llama3.2"),
        [
            ConversationMessage.User("Cześć")
        ])
        {
            Temperature = 0.25
        };

        var json = JObject.Parse(_protocol.Serialize(conversation));

        Assert.Equal(0.25, json["options"]!["temperature"]!.Value<double>());
    }

    [Fact]
    public void T08_Serialize_Conversation_With_Response_Format_Should_Emit_Schema_As_Format()
    {
        var schema = new JSchema(JObject.Parse("""{"type":"object","properties":{"name":{"type":"string"}}}"""));
        var conversation = new Conversation(new LlmModelId("llama3.2"),
        [
            ConversationMessage.User("Podaj imię")
        ])
        {
            ResponseFormat = new ResponseFormat(schema, true, "person")
        };

        var json = JObject.Parse(_protocol.Serialize(conversation));
        var format = json["format"]!;

        // Ollama przyjmuje sam schemat JSON, bez opakowania json_schema.
        Assert.Equal("object", format["type"]!.Value<string>());
        Assert.Equal("string", format["properties"]!["name"]!["type"]!.Value<string>());
        Assert.Null(format["json_schema"]);
    }

    [Fact]
    public void T09_Serialize_Conversation_With_Tool_Result_Should_Emit_Tool_Name()
    {
        var conversation = new Conversation(new LlmModelId("llama3.2"),
        [
            ConversationMessage.User("Jaka jest pogoda?"),
            new ToolResultMessage(new ToolCallId("call_abc123"), new ToolName("get_current_weather"), "12 C")
        ]);

        var json = JObject.Parse(_protocol.Serialize(conversation));
        var messages = (JArray)json["messages"]!;
        var last     = messages[messages.Count - 1];

        Assert.Equal("tool", last["role"]!.Value<string>());
        Assert.Equal("get_current_weather", last["tool_name"]!.Value<string>());
        Assert.Equal("12 C", last["content"]!.Value<string>());
        Assert.Null(last["tool_call_id"]);
    }

    [Fact]
    public void T10_Serialize_Conversation_With_Assistant_Tool_Calls_Should_Emit_Object_Arguments()
    {
        var call = new ToolCall(new ToolCallId("call_abc123"), new ToolName("get_current_weather"),
            JObject.Parse("""{"location":"Boston, MA"}"""));

        var conversation = new Conversation(new LlmModelId("llama3.2"),
        [
            ConversationMessage.User("Jaka jest pogoda?"),
            new AssistantMessage(string.Empty, [call])
        ]);

        var json = JObject.Parse(_protocol.Serialize(conversation));
        var messages = (JArray)json["messages"]!;
        var assistant = messages[messages.Count - 1];
        var toolCalls = (JArray)assistant["tool_calls"]!;

        Assert.Equal("assistant", assistant["role"]!.Value<string>());
        Assert.Single(toolCalls);
        Assert.Equal("get_current_weather", toolCalls[0]["function"]!["name"]!.Value<string>());

        // Argumenty w Ollama są obiektem JSON, a nie tekstem.
        Assert.Equal(JTokenType.Object, toolCalls[0]["function"]!["arguments"]!.Type);
        Assert.Equal("Boston, MA", toolCalls[0]["function"]!["arguments"]!["location"]!.Value<string>());
    }

    [Fact]
    public void T11_Deserialize_Response_Without_Tool_Calls_Should_Map_To_Domain_Model()
    {
        var response = _protocol.DeserializeConversationResponse(ResponseWithoutToolCalls);

        Assert.Equal("llama3.2", response.Model.Value);
        Assert.Single(response.Choices);

        var choice = response.Choices[0];
        Assert.Equal(0, choice.Index);
        Assert.Equal("Cześć!", choice.Message.Content);
        Assert.Empty(choice.Message.ToolCalls);
        Assert.Equal(FinishReasonKind.Stop, choice.FinishReason.Kind);
        Assert.Equal(11, response.Usage.PromptTokens);
        Assert.Equal(18, response.Usage.CompletionTokens);
        Assert.Equal(29, response.Usage.TotalTokens);
    }

    [Fact]
    public void T12_Deserialize_Response_With_Tool_Calls_Should_Map_Arguments_To_Json()
    {
        var response = _protocol.DeserializeConversationResponse(ResponseWithToolCalls);

        Assert.Single(response.Choices);

        var choice = response.Choices[0];
        Assert.Equal(FinishReasonKind.ToolCalls, choice.FinishReason.Kind);
        Assert.Single(choice.Message.ToolCalls);

        var call = choice.Message.ToolCalls[0];
        Assert.Equal("get_weather", call.Name.Value);
        Assert.Equal("Tokyo", call.Arguments!["city"]!.Value<string>());
    }

    [Fact]
    public void T13_Deserialize_Response_Should_Map_To_Legacy_Model()
    {
        var response = _protocol.DeserializeChatResponse(ResponseWithToolCalls);

        Assert.Equal("llama3.2", response.Model);
        Assert.Single(response.Choices);

        var choice = response.Choices[0];
        Assert.Equal(AiFinishReason.ToolsCall, choice.FinishReason);
        Assert.Single(choice.Message.ToolCalls);

        var call = Assert.IsType<ToolsCallFuntion>(choice.Message.ToolCalls[0]);
        Assert.Equal("get_weather", call.Name);
        Assert.Equal("Tokyo", call.Arguments!["city"]!.Value<string>());
    }

    [Fact]
    public void T14_Deserialize_Response_With_Unknown_Done_Reason_Should_Not_Throw()
    {
        const string json = """
        {
            "model": "llama3.2",
            "message": { "role": "assistant", "content": "x" },
            "done": true,
            "done_reason": "unknown_reason"
        }
        """;

        var response = _protocol.DeserializeConversationResponse(json);

        Assert.Equal(FinishReasonKind.Unknown, response.Choices[0].FinishReason.Kind);
        Assert.Equal("unknown_reason", response.Choices[0].FinishReason.RawValue);
    }

    [Fact]
    public void T15_Deserialize_Models_Should_Map_Native_Model_List()
    {
        var models = _protocol.DeserializeModels(ModelsResponse);

        Assert.Single(models);
        Assert.Equal("llama3.2:latest", models[0].Id);
        Assert.Equal("llama", models[0].OwnedBy);
    }

    [Fact]
    public void T16_GetFeatures_Should_Allow_References_In_Schema()
    {
        Assert.Equal(JSchemaFeatures.Default, _protocol.GetFeatures());
    }

    [Fact]
    public void T17_Serialize_Legacy_ChatRequest_Should_Produce_Native_Ollama_Request()
    {
        var request = new ChatRequest
        {
            Model    = "llama3.2",
            Messages = [ChatMessage.User("Cześć")]
        };

        var json = JObject.Parse(_protocol.Serialize(request));

        Assert.Equal("llama3.2", json["model"]!.Value<string>());
        Assert.Single((JArray)json["messages"]!);
        Assert.False(json["stream"]!.Value<bool>());
    }

    [Fact]
    public void T18_Serialize_Conversation_With_Tool_Schema_Should_Use_Schema_As_Parameters()
    {
        var schema = new JSchema(JObject.Parse("""{"type":"object","properties":{"city":{"type":"string"}}}"""));
        var tool = new ToolSpec(new ToolName("get_weather"), "Pogoda", schema);

        var conversation = new Conversation(new LlmModelId("llama3.2"),
        [
            ConversationMessage.User("Jaka jest pogoda?")
        ])
        {
            Tools = [tool]
        };

        var json = JObject.Parse(_protocol.Serialize(conversation));
        var tools = (JArray)json["tools"]!;

        Assert.Equal("object", tools[0]["function"]!["parameters"]!["type"]!.Value<string>());
        Assert.Equal("string", tools[0]["function"]!["parameters"]!["properties"]!["city"]!["type"]!.Value<string>());
    }

    [Fact]
    public void T19_Native_And_OpenAi_Compatible_Variants_Should_Not_Share_Paths()
    {
        var openAi = new iSukces.Llm.Common.Protocols.OpenAi.OpenAiProtocol();

        Assert.NotEqual(openAi.ChatCompletionsPath, _protocol.ChatCompletionsPath);
        Assert.NotEqual(openAi.ModelsPath, _protocol.ModelsPath);
    }

    private static ToolSpec CreateWeatherTool()
    {
        var parameters = new LlmToolParameters
        {
            Properties = new Dictionary<string, LlmToolParameterProperty>
            {
                ["location"] = new LlmToolParameterProperty
                {
                    Type        = LlmToolParameterType.String,
                    Description = "Miasto"
                }
            },
            Required = ["location"]
        };

        return new ToolSpec(new ToolName("get_current_weather"), "Pogoda w mieście", parameters);
    }
}
