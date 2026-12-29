#pragma warning disable CS0618
using iSukces.Llm.Bielik;
using iSukces.Llm.Common;
using iSukces.Llm.Common.Schema;
using Newtonsoft.Json.Linq;
using Xunit;

namespace Bielik.Common.Tests;

public class RegressionTests
{
    [Fact]
    public void T01_Regression_Bielik_ChatRequest_Serialization()
    {
        var protocol = new BielikProtocol();
        var request = new ChatRequest
        {
            Model = "test-model",
            Messages = [ChatMessage.User("Hello")],
            Temperature = 0.7
        };

        var json = protocol.Serialize(request);

        Assert.Contains("\"model\":\"test-model\"", json);
        Assert.Contains("\"temperature\":0.7", json);
        Assert.Contains("\"role\":\"user\"", json);
        Assert.Contains("\"content\":\"Hello\"", json);
    }

    [Fact]
    public void T02_Regression_Bielik_LmStudio_Request_Format()
    {
        var protocol = new BielikProtocol(ServerType.LmStudio);
        var request = new ChatRequest
        {
            Model = "test-model",
            Messages = [ChatMessage.User("Hello")],
            ExtraBody = new ExtraBodyGuidedJson(new JSchema(new JObject { ["type"] = "object" }))
        };

        var json = protocol.Serialize(request);

        // LM Studio wymaga response_format w formacie json_schema
        Assert.Contains("\"response_format\":", json);
        Assert.Contains("\"type\":\"json_schema\"", json);
        Assert.Contains("\"json_schema\":", json);
        Assert.Contains("\"strict\":true", json);
    }

    [Fact]
    public void T03_Regression_Bielik_ToolDefinition_Serialization()
    {
        var protocol = new BielikProtocol();
        var tool = new ToolDefinitionFunction
        {
            Name = "test_tool",
            Description = "test desc",
            Parameters = new LlmToolParametersBuilder()
                .WithParameterNumber("val", "value desc", true)
                .Build()
        };

        var json = protocol.Serialize(tool);

        Assert.Contains("\"type\":\"function\"", json);
        Assert.Contains("\"name\":\"test_tool\"", json);
        Assert.Contains("\"description\":\"test desc\"", json);
        Assert.Contains("\"type\":\"object\"", json);
        Assert.Contains("\"val\"", json);
        Assert.Contains("\"required\":[", json);
    }

    [Fact]
    public void T04_Regression_Bielik_ChatResponse_Deserialization()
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
        var response = protocol.DeserializeChatResponse(json);

        Assert.Equal("chatcmpl-123", response.Id);
        Assert.Single(response.Choices);
        Assert.Equal(MessageRole.Assistant, response.Choices[0].Message.Role);
        Assert.Single(response.Choices[0].Message.ToolCalls);
        var tool = response.Choices[0].Message.ToolCalls[0];
        if (tool is ToolsCallFuntion f)
        {
            Assert.Equal("get_weather", f.Name);
        }
        else
        {
            Assert.Fail("Tool call is not of type ToolsCallFuntion");
        }
    }

    [Fact]
    public void T05_Regression_Bielik_ChatResponse_WithoutToolCalls()
    {
        const string json = """
        {
            "id": "chatcmpl-456",
            "object": "chat.completion",
            "created": 123456789,
            "model": "bielik-model",
            "choices": [
                {
                    "index": 0,
                    "message": {
                        "role": "assistant",
                        "content": "Hello world"
                    },
                    "finish_reason": "stop"
                }
            ],
            "usage": { "prompt_tokens": 10, "completion_tokens": 20, "total_tokens": 30 }
        }
        """;

        var protocol = new BielikProtocol();
        var response = protocol.DeserializeChatResponse(json);

        Assert.Equal("chatcmpl-456", response.Id);
        Assert.Single(response.Choices);
        Assert.Equal("Hello world", response.Choices[0].Message.Content);
        Assert.Empty(response.Choices[0].Message.ToolCalls);
        Assert.Equal(AiFinishReason.Stop, response.Choices[0].FinishReason);
    }

    [Fact]
    public void T06_Regression_Bielik_GetFeatures_ForLmStudio()
    {
        var lmStudio = new BielikProtocol(ServerType.LmStudio);
        var generic  = new BielikProtocol(ServerType.Unknown);

        Assert.Equal(JSchemaFeatures.DoNotUseReferences, lmStudio.GetFeatures());
        Assert.Equal(JSchemaFeatures.Default, generic.GetFeatures());
    }

    /*
    SCENARIUSZE NIEMOŻLIWE DO SPRAWDZENIA BEZ SERWERA:
    1. Rzeczywista odpowiedź hosta na błędny schemat JSON (czy host zwraca błąd 400 czy ignoruje schemat).
    2. Zachowanie streamingu (częściowe pakiety JSON).
    3. Weryfikacja poprawności tokenów uwierzytelniających (Bearer Token) przez serwer.
    4. Rzeczywista obsługa "tool_calls" przez model (czy model generuje poprawne argumenty zgodne ze schematem).
    5. Czas odpowiedzi, timeouty i zachowanie przy niedostępnym hoście.
    6. Zgodność listy modeli z rzeczywistym stanem hosta.
    */
}

#pragma warning restore CS0618
