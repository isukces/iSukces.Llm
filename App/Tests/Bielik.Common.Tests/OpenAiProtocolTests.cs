using System.Collections.Generic;
using System.Linq;
using iSukces.Llm.Common;
using iSukces.Llm.Common.Domain;
using iSukces.Llm.Common.Protocols.OpenAi;
using iSukces.Llm.Common.Schema;
using Newtonsoft.Json.Linq;
using Xunit;

namespace Bielik.Common.Tests;

/// <summary>
///     Testy kontraktowe adaptera OpenAI. Wszystkie testy działają offline -
///     korzystają z zapisanych przykładów żądań i odpowiedzi.
/// </summary>
public class OpenAiProtocolTests
{
    private const string ResponseWithoutToolCalls = """
    {
        "id": "chatcmpl-abc123",
        "object": "chat.completion",
        "created": 1699896916,
        "model": "gpt-4o-mini",
        "choices": [
            {
                "index": 0,
                "message": { "role": "assistant", "content": "Cześć!" },
                "finish_reason": "stop"
            }
        ],
        "usage": { "prompt_tokens": 9, "completion_tokens": 3, "total_tokens": 12 }
    }
    """;

    private const string ResponseWithToolCalls = """
    {
        "id": "chatcmpl-def456",
        "object": "chat.completion",
        "created": 1699896917,
        "model": "gpt-4o-mini",
        "choices": [
            {
                "index": 0,
                "message": {
                    "role": "assistant",
                    "content": null,
                    "tool_calls": [
                        {
                            "id": "call_abc123",
                            "type": "function",
                            "function": {
                                "name": "get_current_weather",
                                "arguments": "{\n\"location\": \"Boston, MA\"\n}"
                            }
                        }
                    ]
                },
                "finish_reason": "tool_calls"
            }
        ],
        "usage": { "prompt_tokens": 82, "completion_tokens": 17, "total_tokens": 99 }
    }
    """;

    private readonly OpenAiProtocol _protocol = new();

    [Fact]
    public void T01_Serialize_Conversation_Should_Produce_OpenAi_Request()
    {
        var conversation = new Conversation(new LlmModelId("gpt-4o-mini"),
        [
            ConversationMessage.System("Jesteś asystentem."),
            ConversationMessage.User("Cześć")
        ]);

        var json = JObject.Parse(_protocol.Serialize(conversation));
        var messages = (JArray)json["messages"]!;

        Assert.Equal("gpt-4o-mini", json["model"]!.Value<string>());
        Assert.Equal(2, messages.Count);
        Assert.Equal("system", messages[0]["role"]!.Value<string>());
        Assert.Equal("Jesteś asystentem.", messages[0]["content"]!.Value<string>());
        Assert.Equal("user", messages[1]["role"]!.Value<string>());
        Assert.Equal("Cześć", messages[1]["content"]!.Value<string>());
    }

    [Fact]
    public void T02_Serialize_Conversation_Should_Not_Emit_Empty_Optional_Fields()
    {
        var conversation = new Conversation(new LlmModelId("gpt-4o-mini"),
        [
            ConversationMessage.User("Cześć")
        ]);

        var json = JObject.Parse(_protocol.Serialize(conversation));

        Assert.Null(json["tools"]);
        Assert.Null(json["tool_choice"]);
        Assert.Null(json["temperature"]);
        Assert.Null(json["response_format"]);
    }

    [Fact]
    public void T03_Serialize_Conversation_With_Tools_Should_Emit_Tool_Choice_Auto()
    {
        var conversation = new Conversation(new LlmModelId("gpt-4o-mini"),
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
        Assert.Equal("auto", json["tool_choice"]!.Value<string>());
    }

    [Fact]
    public void T04_Serialize_Conversation_With_Tool_Result_Should_Emit_Tool_Call_Id()
    {
        var conversation = new Conversation(new LlmModelId("gpt-4o-mini"),
        [
            ConversationMessage.User("Jaka jest pogoda?"),
            new ToolResultMessage(new ToolCallId("call_abc123"), new ToolName("get_current_weather"), "12 C")
        ]);

        var json = JObject.Parse(_protocol.Serialize(conversation));
        var messages = (JArray)json["messages"]!;
        var last     = messages[messages.Count - 1];

        Assert.Equal("tool", last["role"]!.Value<string>());
        Assert.Equal("call_abc123", last["tool_call_id"]!.Value<string>());
        Assert.Equal("get_current_weather", last["name"]!.Value<string>());
        Assert.Equal("12 C", last["content"]!.Value<string>());
    }

    [Fact]
    public void T05_Serialize_Conversation_With_Assistant_Tool_Calls_Should_Emit_Tool_Calls()
    {
        var call = new ToolCall(new ToolCallId("call_abc123"), new ToolName("get_current_weather"),
            JObject.Parse("""{"location":"Boston, MA"}"""));

        var conversation = new Conversation(new LlmModelId("gpt-4o-mini"),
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
        Assert.Equal("call_abc123", toolCalls[0]["id"]!.Value<string>());
        Assert.Equal("function", toolCalls[0]["type"]!.Value<string>());
        Assert.Equal("get_current_weather", toolCalls[0]["function"]!["name"]!.Value<string>());
        Assert.Equal("""{"location":"Boston, MA"}""", toolCalls[0]["function"]!["arguments"]!.Value<string>());
    }

    [Fact]
    public void T06_Serialize_Conversation_With_Response_Format_Should_Emit_Json_Schema()
    {
        var schema = new JSchema(JObject.Parse("""{"type":"object","properties":{"name":{"type":"string"}}}"""));
        var conversation = new Conversation(new LlmModelId("gpt-4o-mini"),
        [
            ConversationMessage.User("Podaj imię")
        ])
        {
            ResponseFormat = new ResponseFormat(schema, true, "person")
        };

        var json = JObject.Parse(_protocol.Serialize(conversation));
        var responseFormat = json["response_format"]!;

        Assert.Equal("json_schema", responseFormat["type"]!.Value<string>());
        Assert.Equal("person", responseFormat["json_schema"]!["name"]!.Value<string>());
        Assert.True(responseFormat["json_schema"]!["strict"]!.Value<bool>());
        Assert.Equal("object", responseFormat["json_schema"]!["schema"]!["type"]!.Value<string>());
    }

    [Fact]
    public void T07_Deserialize_Response_Without_Tool_Calls_Should_Map_To_Domain_Model()
    {
        var response = _protocol.DeserializeConversationResponse(ResponseWithoutToolCalls);

        Assert.Equal("chatcmpl-abc123", response.Id);
        Assert.Equal("gpt-4o-mini", response.Model.Value);
        Assert.Single(response.Choices);

        var choice = response.Choices[0];
        Assert.Equal(0, choice.Index);
        Assert.Equal("Cześć!", choice.Message.Content);
        Assert.Empty(choice.Message.ToolCalls);
        Assert.Equal(FinishReasonKind.Stop, choice.FinishReason.Kind);
        Assert.Equal(9, response.Usage.PromptTokens);
        Assert.Equal(3, response.Usage.CompletionTokens);
        Assert.Equal(12, response.Usage.TotalTokens);
    }

    [Fact]
    public void T08_Deserialize_Response_With_Tool_Calls_Should_Map_Arguments_To_Json()
    {
        var response = _protocol.DeserializeConversationResponse(ResponseWithToolCalls);

        Assert.Single(response.Choices);

        var choice = response.Choices[0];
        Assert.Equal(FinishReasonKind.ToolCalls, choice.FinishReason.Kind);
        Assert.Single(choice.Message.ToolCalls);

        var call = choice.Message.ToolCalls[0];
        Assert.Equal("call_abc123", call.Id.Value);
        Assert.Equal("get_current_weather", call.Name.Value);
        Assert.Equal("Boston, MA", call.Arguments!["location"]!.Value<string>());
    }

    [Fact]
    public void T09_Deserialize_Response_Should_Map_To_Legacy_Model()
    {
        var response = _protocol.DeserializeChatResponse(ResponseWithToolCalls);

        Assert.Equal("chatcmpl-def456", response.Id);
        Assert.Equal("gpt-4o-mini", response.Model);
        Assert.Single(response.Choices);

        var choice = response.Choices[0];
        Assert.Equal(AiFinishReason.ToolsCall, choice.FinishReason);
        Assert.Single(choice.Message.ToolCalls);

        var call = Assert.IsType<ToolsCallFuntion>(choice.Message.ToolCalls[0]);
        Assert.Equal("call_abc123", call.Id);
        Assert.Equal("get_current_weather", call.Name);
        Assert.Equal("Boston, MA", call.Arguments!["location"]!.Value<string>());
    }

    [Fact]
    public void T10_Deserialize_Response_With_Unknown_Finish_Reason_Should_Not_Throw()
    {
        const string json = """
        {
            "id": "chatcmpl-1",
            "model": "gpt-4o-mini",
            "choices": [
                {
                    "index": 0,
                    "message": { "role": "assistant", "content": "x" },
                    "finish_reason": "function_call"
                }
            ]
        }
        """;

        var response = _protocol.DeserializeConversationResponse(json);

        Assert.Equal(FinishReasonKind.Unknown, response.Choices[0].FinishReason.Kind);
        Assert.Equal("function_call", response.Choices[0].FinishReason.RawValue);
    }

    [Fact]
    public void T11_Protocol_Should_Expose_OpenAi_Paths()
    {
        Assert.Equal("/chat/completions", _protocol.ChatCompletionsPath);
        Assert.Equal("/models", _protocol.ModelsPath);
    }

    [Fact]
    public void T12_GetFeatures_Should_Disable_References_In_Schema()
    {
        Assert.Equal(JSchemaFeatures.DoNotUseReferences, _protocol.GetFeatures());
    }

    [Fact]
    public void T13_Serialize_Legacy_ChatRequest_Should_Produce_OpenAi_Request()
    {
        var request = new ChatRequest
        {
            Model    = "gpt-4o-mini",
            Messages = [ChatMessage.User("Cześć")]
        };

        var json = JObject.Parse(_protocol.Serialize(request));

        Assert.Equal("gpt-4o-mini", json["model"]!.Value<string>());
        Assert.Single((JArray)json["messages"]!);
    }

    [Fact]
    public void T14_Serialize_Legacy_ChatRequest_With_Tools_Should_Emit_Tool_Choice_Auto()
    {
        var request = new ChatRequest
        {
            Model    = "gpt-4o-mini",
            Messages = [ChatMessage.User("Jaka jest pogoda?")]
        };
        request.Tools.Add(new ToolDefinitionFunction
        {
            Name        = "get_current_weather",
            Description = "Pogoda w mieście",
            Parameters  = new LlmToolParameters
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
            }
        });

        var json = JObject.Parse(_protocol.Serialize(request));
        var tools = (JArray)json["tools"]!;

        Assert.Single(tools);
        Assert.Equal("get_current_weather", tools[0]["function"]!["name"]!.Value<string>());
        Assert.Equal("object", tools[0]["function"]!["parameters"]!["type"]!.Value<string>());
        Assert.Equal("string", tools[0]["function"]!["parameters"]!["properties"]!["location"]!["type"]!.Value<string>());
        Assert.Equal("auto", json["tool_choice"]!.Value<string>());
    }

    [Fact]
    public void T15_Serialize_Conversation_With_Tool_Schema_Should_Use_Schema_As_Parameters()
    {
        var schema = new JSchema(JObject.Parse("""{"type":"object","properties":{"city":{"type":"string"}}}"""));
        var tool = new ToolSpec(new ToolName("get_weather"), "Pogoda", schema);

        var conversation = new Conversation(new LlmModelId("gpt-4o-mini"),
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
