using iSukces.Llm.Bielik;
using iSukces.Llm.Common;
using iSukces.Llm.Common.Domain;
using Newtonsoft.Json;
using Xunit;
using DomainConversation = iSukces.Llm.Common.Domain.Conversation;

namespace Bielik.Common.Tests;

/// <summary>
///     Testy zgodności wartości na granicy protokołu: typy wartościowe muszą przejść
///     przez granicę JSON/HTTP bez zmiany znaczenia.
/// </summary>
public class DomainValueTests
{
    [Fact]
    public void T01_LlmModelId_Should_reject_too_long_value()
    {
        var value = new string('a', 257);

        Assert.Throws<ArgumentException>(() => new LlmModelId(value));
    }

    [Fact]
    public void T02_LlmModelId_Should_accept_value_at_length_limit()
    {
        var value = new string('a', 256);

        var id = new LlmModelId(value);

        Assert.Equal(value, id.Value);
    }

    [Fact]
    public void T03_ToolCallId_Should_reject_too_long_value()
    {
        var value = new string('b', 129);

        Assert.Throws<ArgumentException>(() => new ToolCallId(value));
    }

    [Fact]
    public void T04_ToolName_Should_reject_invalid_characters()
    {
        Assert.Throws<ArgumentException>(() => new ToolName("invalid name"));
    }

    [Fact]
    public void T05_ToolName_Should_accept_valid_name()
    {
        var name = new ToolName("cube_root");

        Assert.Equal("cube_root", name.Value);
    }

    [Fact]
    public void T06_ToolName_Should_trim_surrounding_whitespace()
    {
        var name = new ToolName("  cube_root  ");

        Assert.Equal("cube_root", name.Value);
    }

    [Fact]
    public void T07_LlmModelId_Should_survive_json_roundtrip()
    {
        var id = new LlmModelId("bielik-model");

        var json = JsonConvert.SerializeObject(id);
        var back = JsonConvert.DeserializeObject<LlmModelId>(json);

        Assert.Equal("\"bielik-model\"", json);
        Assert.Equal(id, back);
    }

    [Fact]
    public void T08_ToolCallId_Should_survive_json_roundtrip()
    {
        var id = new ToolCallId("call_1");

        var json = JsonConvert.SerializeObject(id);
        var back = JsonConvert.DeserializeObject<ToolCallId>(json);

        Assert.Equal("\"call_1\"", json);
        Assert.Equal(id, back);
    }

    [Fact]
    public void T09_ToolName_Should_survive_json_roundtrip()
    {
        var name = new ToolName("get_current_date");

        var json = JsonConvert.SerializeObject(name);
        var back = JsonConvert.DeserializeObject<ToolName>(json);

        Assert.Equal("\"get_current_date\"", json);
        Assert.Equal(name, back);
    }

    [Fact]
    public void T10_Conversation_Should_serialize_to_same_json_as_legacy_request()
    {
        var protocol = new BielikProtocol();

        var legacy = new ChatRequest
        {
            Model      = "test-model",
            Messages   = [ChatMessage.User("Hello")],
            Temperature = 0.7
        };

        var conversation = legacy.ToConversation();

        var legacyJson = protocol.Serialize(legacy);
        var domainJson = protocol.Serialize(conversation);

        Assert.Equal(legacyJson, domainJson);
    }

    [Fact]
    public void T11_Conversation_Should_keep_tool_call_id_and_name()
    {
        var protocol = new BielikProtocol();

        var conversation = new DomainConversation(new LlmModelId("test-model"), [ConversationMessage.User("Hello")])
        {
            Tools = [new ToolSpec(new ToolName("get_weather"), "Pogoda")]
        };

        var json = protocol.Serialize(conversation);

        Assert.Contains("\"name\":\"get_weather\"", json);
        Assert.Contains("\"description\":\"Pogoda\"", json);
    }

    [Fact]
    public void T12_ConversationResponse_Should_map_finish_reason_and_tool_calls()
    {
        const string json = """
        {
            "id": "chatcmpl-123",
            "object": "chat.completion",
            "created": 123456789,
            "model": "bielik-model",
            "choices": [
                {
                    "index": 0,
                    "message": {
                        "role": "assistant",
                        "content": "Hello world",
                        "tool_calls": [
                            {
                                "id": "call_1",
                                "type": "function",
                                "function": {
                                    "name": "get_weather",
                                    "arguments": "{\"location\":\"Warsaw\"}"
                                }
                            }
                        ]
                    },
                    "finish_reason": "tool_calls"
                }
            ],
            "usage": { "prompt_tokens": 10, "completion_tokens": 20, "total_tokens": 30 }
        }
        """;

        var protocol = new BielikProtocol();
        var response = protocol.DeserializeConversationResponse(json);

        Assert.Equal("chatcmpl-123", response.Id);
        Assert.Equal("bielik-model", response.Model.Value);
        Assert.Equal(30, response.Usage.TotalTokens);

        var choice = Assert.Single(response.Choices);
        Assert.Equal(FinishReasonKind.ToolCalls, choice.FinishReason.Kind);
        Assert.Equal("tool_calls", choice.FinishReason.RawValue);

        var call = Assert.Single(choice.Message.ToolCalls);
        Assert.Equal("call_1", call.Id.Value);
        Assert.Equal("get_weather", call.Name.Value);
    }

    [Fact]
    public void T13_ConversationResponse_Should_map_unknown_finish_reason_without_exception()
    {
        const string json = """
        {
            "id": "chatcmpl-456",
            "model": "bielik-model",
            "choices": [
                {
                    "index": 0,
                    "message": { "role": "assistant", "content": "Hello" },
                    "finish_reason": "brand_new_reason"
                }
            ],
            "usage": { "prompt_tokens": 1, "completion_tokens": 2, "total_tokens": 3 }
        }
        """;

        var protocol = new BielikProtocol();
        var response = protocol.DeserializeConversationResponse(json);

        var choice = Assert.Single(response.Choices);
        Assert.Equal(FinishReasonKind.Unknown, choice.FinishReason.Kind);
        Assert.Equal("brand_new_reason", choice.FinishReason.RawValue);
    }

    [Fact]
    public void T14_ConversationResponse_Should_roundtrip_through_legacy_response()
    {
        const string json = """
        {
            "id": "chatcmpl-789",
            "model": "bielik-model",
            "choices": [
                {
                    "index": 0,
                    "message": { "role": "assistant", "content": "Hello" },
                    "finish_reason": "stop"
                }
            ],
            "usage": { "prompt_tokens": 1, "completion_tokens": 2, "total_tokens": 3 }
        }
        """;

        var protocol = new BielikProtocol();
        var legacy  = protocol.DeserializeChatResponse(json);
        var domain  = protocol.DeserializeConversationResponse(json);

        var back = domain.ToTOut();

        Assert.Equal(legacy.Id, back.Id);
        Assert.Equal(legacy.Model, back.Model);
        Assert.Equal(legacy.Usage.TotalTokens, back.Usage.TotalTokens);
        Assert.Equal(legacy.Choices[0].FinishReason.Value, back.Choices[0].FinishReason.Value);
        Assert.Equal(legacy.Choices[0].Message.Content, back.Choices[0].Message.Content);
    }

    [Fact]
    public void T15_Conversation_Should_roundtrip_through_legacy_request()
    {
        var legacy = new ChatRequest
        {
            Model    = "test-model",
            Messages = [ChatMessage.System("Sys"), ChatMessage.User("Hello")]
        };

        var conversation = legacy.ToConversation();
        var back         = conversation.ToChatRequest();

        Assert.Equal(legacy.Model, back.Model);
        Assert.Equal(legacy.Messages.Length, back.Messages.Length);
        Assert.Equal(MessageRole.System, back.Messages[0].Role);
        Assert.Equal("Hello", back.Messages[1].Content);
    }
}
