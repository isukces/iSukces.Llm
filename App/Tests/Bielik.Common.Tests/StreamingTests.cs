using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using iSukces.Llm.Bielik;
using iSukces.Llm.Common;
using iSukces.Llm.Common.Domain;
using iSukces.Llm.Common.Hosts;
using iSukces.Llm.Common.Protocols.Ollama;
using iSukces.Llm.Common.Protocols.OpenAi;
using iSukces.Llm.Common.Streaming;
using Newtonsoft.Json.Linq;
using Xunit;

namespace Bielik.Common.Tests;

/// <summary>
///     Testy strumieniowej odpowiedzi: parsowanie fragmentów obu protokołów, składanie
///     fragmentów do odpowiedzi końcowej oraz rozróżnienie zakończenia, anulowania
///     i błędu.
/// </summary>
public class StreamingTests
{
    private const string OpenAiStream = """
    data: {"id":"chatcmpl-1","model":"gpt-4o-mini","choices":[{"index":0,"delta":{"role":"assistant","content":"Cze"}}]}

    data: {"id":"chatcmpl-1","model":"gpt-4o-mini","choices":[{"index":0,"delta":{"content":"ść!"}}]}

    data: {"id":"chatcmpl-1","model":"gpt-4o-mini","choices":[{"index":0,"delta":{},"finish_reason":"stop"}],"usage":{"prompt_tokens":9,"completion_tokens":3,"total_tokens":12}}

    data: [DONE]

    """;

    private const string OpenAiToolStream = """
    data: {"id":"chatcmpl-2","model":"gpt-4o-mini","choices":[{"index":0,"delta":{"tool_calls":[{"index":0,"id":"call_1","type":"function","function":{"name":"get_current_weather","arguments":""}}]}}]}

    data: {"id":"chatcmpl-2","model":"gpt-4o-mini","choices":[{"index":0,"delta":{"tool_calls":[{"index":0,"function":{"arguments":"{\"location\":"}}]}}]}

    data: {"id":"chatcmpl-2","model":"gpt-4o-mini","choices":[{"index":0,"delta":{"tool_calls":[{"index":0,"function":{"arguments":"\"Boston\"}"}}]}}]}

    data: {"id":"chatcmpl-2","model":"gpt-4o-mini","choices":[{"index":0,"delta":{},"finish_reason":"tool_calls"}]}

    data: [DONE]

    """;

    private const string OllamaStream = """
    {"model":"llama3.2","message":{"role":"assistant","content":"Cze"},"done":false}
    {"model":"llama3.2","message":{"role":"assistant","content":"ść!"},"done":false}
    {"model":"llama3.2","message":{"role":"assistant","content":""},"done":true,"done_reason":"stop","prompt_eval_count":9,"eval_count":3}
    """;

    private const string OllamaToolStream = """
    {"model":"llama3.2","message":{"role":"assistant","content":"","tool_calls":[{"function":{"name":"get_current_weather","arguments":{"location":"Boston"}}}]},"done":true,"done_reason":"stop"}
    """;

    [Fact]
    public void T01_OpenAi_Protocol_Should_Use_Server_Sent_Events_Framing()
    {
        ILlmProtocol protocol = new OpenAiProtocol();

        Assert.Equal(LlmStreamFraming.ServerSentEvents, protocol.StreamFraming);
    }

    [Fact]
    public void T02_Ollama_Protocol_Should_Use_New_Line_Delimited_Json_Framing()
    {
        ILlmProtocol protocol = new OllamaProtocol();

        Assert.Equal(LlmStreamFraming.NewLineDelimitedJson, protocol.StreamFraming);
    }

    [Fact]
    public void T03_Serialize_Streaming_Should_Set_Stream_Flag()
    {
        var conversation = CreateConversation();

        var openAi = JObject.Parse(new OpenAiProtocol().SerializeStreaming(conversation));
        var ollama = JObject.Parse(new OllamaProtocol().SerializeStreaming(conversation));

        Assert.True(openAi["stream"]!.Value<bool>());
        Assert.True(ollama["stream"]!.Value<bool>());
    }

    [Fact]
    public void T04_Serialize_Non_Streaming_Should_Not_Set_Stream_Flag()
    {
        var conversation = CreateConversation();

        var openAi = JObject.Parse(new OpenAiProtocol().Serialize(conversation));
        var ollama = JObject.Parse(new OllamaProtocol().Serialize(conversation));

        Assert.Null(openAi["stream"]);
        Assert.False(ollama["stream"]!.Value<bool>());
    }

    [Fact]
    public void T05_OpenAi_Parse_Should_Map_Content_Deltas()
    {
        ILlmProtocol protocol = new OpenAiProtocol();

        var events = protocol.ParseStreamChunk("""{"id":"chatcmpl-1","model":"gpt-4o-mini","choices":[{"index":0,"delta":{"content":"Cze"}}]}""").ToArray();

        var delta = Assert.IsType<LlmContentDeltaEvent>(Assert.Single(events));
        Assert.Equal("Cze", delta.Text);
    }

    [Fact]
    public void T06_OpenAi_Parse_Should_Map_Completion_Event()
    {
        ILlmProtocol protocol = new OpenAiProtocol();

        var json = """{"id":"chatcmpl-1","model":"gpt-4o-mini","choices":[{"index":0,"delta":{},"finish_reason":"stop"}],"usage":{"prompt_tokens":9,"completion_tokens":3,"total_tokens":12}}""";

        var completed = Assert.IsType<LlmCompletedEvent>(Assert.Single(protocol.ParseStreamChunk(json)));

        Assert.Equal(FinishReasonKind.Stop, completed.FinishReason.Kind);
        Assert.Equal(9, completed.Usage.PromptTokens);
        Assert.Equal(12, completed.Usage.TotalTokens);
        Assert.Equal("chatcmpl-1", completed.Id);
        Assert.Equal("gpt-4o-mini", completed.Model.Value);
    }

    [Fact]
    public void T07_OpenAi_Parse_Should_Map_Tool_Call_Deltas()
    {
        ILlmProtocol protocol = new OpenAiProtocol();

        var json = """{"id":"chatcmpl-2","model":"gpt-4o-mini","choices":[{"index":0,"delta":{"tool_calls":[{"index":0,"id":"call_1","function":{"name":"get_current_weather","arguments":"{}"}}]}}]}""";

        var delta = Assert.IsType<LlmToolCallDeltaEvent>(Assert.Single(protocol.ParseStreamChunk(json)));

        Assert.Equal(0, delta.Index);
        Assert.Equal("call_1", delta.Id.Value);
        Assert.Equal("get_current_weather", delta.Name.Value);
        Assert.Equal("{}", delta.ArgumentsDelta);
    }

    [Fact]
    public void T08_Ollama_Parse_Should_Map_Content_Deltas()
    {
        ILlmProtocol protocol = new OllamaProtocol();

        var json = """{"model":"llama3.2","message":{"role":"assistant","content":"Cze"},"done":false}""";

        var delta = Assert.IsType<LlmContentDeltaEvent>(Assert.Single(protocol.ParseStreamChunk(json)));
        Assert.Equal("Cze", delta.Text);
    }

    [Fact]
    public void T09_Ollama_Parse_Should_Map_Completion_Event()
    {
        ILlmProtocol protocol = new OllamaProtocol();

        var json = """{"model":"llama3.2","message":{"role":"assistant","content":""},"done":true,"done_reason":"stop","prompt_eval_count":9,"eval_count":3}""";

        var completed = Assert.IsType<LlmCompletedEvent>(Assert.Single(protocol.ParseStreamChunk(json)));

        Assert.Equal(FinishReasonKind.Stop, completed.FinishReason.Kind);
        Assert.Equal(9, completed.Usage.PromptTokens);
        Assert.Equal(3, completed.Usage.CompletionTokens);
    }

    [Fact]
    public void T10_Ollama_Parse_Should_Map_Tool_Call_As_ToolCalls_Finish_Reason()
    {
        ILlmProtocol protocol = new OllamaProtocol();

        var events = protocol.ParseStreamChunk(OllamaToolStream).ToArray();

        var delta = Assert.IsType<LlmToolCallDeltaEvent>(events[0]);
        Assert.Equal("get_current_weather", delta.Name.Value);
        Assert.Contains("Boston", delta.ArgumentsDelta);

        var completed = Assert.IsType<LlmCompletedEvent>(events[1]);
        Assert.Equal(FinishReasonKind.ToolCalls, completed.FinishReason.Kind);
    }

    [Fact]
    public void T11_Accumulator_Should_Join_Content_Deltas()
    {
        var accumulator = new LlmStreamAccumulator();

        accumulator.Add(new LlmContentDeltaEvent("Cze"));
        accumulator.Add(new LlmContentDeltaEvent("ść!"));

        Assert.Equal("Cześć!", accumulator.Content);
    }

    [Fact]
    public void T12_Accumulator_Should_Join_Tool_Call_Fragments()
    {
        var accumulator = new LlmStreamAccumulator();

        accumulator.Add(new LlmToolCallDeltaEvent(0, new ToolCallId("call_1"), new ToolName("get_current_weather"), "{\"location\":"));
        accumulator.Add(new LlmToolCallDeltaEvent(0, ToolCallId.Empty, ToolName.Empty, "\"Boston\"}"));

        var call = Assert.Single(accumulator.ToolCalls);
        Assert.Equal("call_1", call.Id.Value);
        Assert.Equal("get_current_weather", call.Name.Value);
        Assert.Equal("Boston", call.Arguments!["location"]!.Value<string>());
    }

    [Fact]
    public void T13_Accumulator_Should_Keep_Tool_Call_Order()
    {
        var accumulator = new LlmStreamAccumulator();

        accumulator.Add(new LlmToolCallDeltaEvent(1, new ToolCallId("call_2"), new ToolName("second"), "{}"));
        accumulator.Add(new LlmToolCallDeltaEvent(0, new ToolCallId("call_1"), new ToolName("first"), "{}"));

        var calls = accumulator.ToolCalls;

        Assert.Equal(2, calls.Count);
        Assert.Equal("first", calls[0].Name.Value);
        Assert.Equal("second", calls[1].Name.Value);
    }

    [Fact]
    public async Task T14_Client_Should_Stream_OpenAi_Response()
    {
        var handler = new StreamHandler(OpenAiStream);
        using var client = CreateClient("http://localhost:1234/v1", new OpenAiProtocol(), handler);

        var events = new List<LlmStreamEvent>();
        await foreach (var streamEvent in client.CallCompletionsStreamAsync(CreateConversation()))
            events.Add(streamEvent);

        Assert.Equal(2, events.Count(x => x.Kind == LlmStreamEventKind.ContentDelta));
        Assert.Single(events.Where(x => x.Kind == LlmStreamEventKind.Completed));
    }

    [Fact]
    public async Task T15_Client_Should_Stream_Ollama_Response()
    {
        var handler = new StreamHandler(OllamaStream);
        using var client = CreateClient("http://localhost:11434", new OllamaProtocol(), handler);

        var events = new List<LlmStreamEvent>();
        await foreach (var streamEvent in client.CallCompletionsStreamAsync(CreateConversation()))
            events.Add(streamEvent);

        Assert.Equal(2, events.Count(x => x.Kind == LlmStreamEventKind.ContentDelta));
        Assert.Single(events.Where(x => x.Kind == LlmStreamEventKind.Completed));
    }

    [Fact]
    public async Task T16_Client_Should_Assemble_Stream_Into_Response()
    {
        var handler = new StreamHandler(OpenAiStream);
        using var client = CreateClient("http://localhost:1234/v1", new OpenAiProtocol(), handler);

        var result = await client.CallCompletionsStreamingAsync(CreateConversation());

        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Response);

        var choice = Assert.Single(result.Response!.Choices);
        Assert.Equal("Cześć!", choice.Message.Content);
        Assert.Equal(FinishReasonKind.Stop, choice.FinishReason.Kind);
        Assert.Equal(12, result.Response.Usage.TotalTokens);
    }

    [Fact]
    public async Task T17_Client_Should_Assemble_Ollama_Stream_Into_Response()
    {
        var handler = new StreamHandler(OllamaStream);
        using var client = CreateClient("http://localhost:11434", new OllamaProtocol(), handler);

        var result = await client.CallCompletionsStreamingAsync(CreateConversation());

        Assert.True(result.IsSuccess);
        var choice = Assert.Single(result.Response!.Choices);
        Assert.Equal("Cześć!", choice.Message.Content);
        Assert.Equal(FinishReasonKind.Stop, choice.FinishReason.Kind);
    }

    [Fact]
    public async Task T18_Client_Should_Assemble_Tool_Call_Stream()
    {
        var handler = new StreamHandler(OpenAiToolStream);
        using var client = CreateClient("http://localhost:1234/v1", new OpenAiProtocol(), handler);

        var result = await client.CallCompletionsStreamingAsync(CreateConversation());

        Assert.True(result.IsSuccess);
        var choice = Assert.Single(result.Response!.Choices);
        Assert.Equal(FinishReasonKind.ToolCalls, choice.FinishReason.Kind);

        var call = Assert.Single(choice.Message.ToolCalls);
        Assert.Equal("call_1", call.Id.Value);
        Assert.Equal("get_current_weather", call.Name.Value);
        Assert.Equal("Boston", call.Arguments!["location"]!.Value<string>());
    }

    [Fact]
    public async Task T19_Client_Should_Report_Cancellation_As_Cancelled()
    {
        var handler = new StreamHandler(OpenAiStream);
        using var client = CreateClient("http://localhost:1234/v1", new OpenAiProtocol(), handler);
        using var cancellation = new CancellationTokenSource();

        await cancellation.CancelAsync();

        var result = await client.CallCompletionsStreamingAsync(CreateConversation(), cancellation.Token);

        Assert.Equal(LlmStreamOutcome.Cancelled, result.Outcome);
        Assert.False(result.IsSuccess);
        Assert.Null(result.Response);
    }

    [Fact]
    public async Task T20_Client_Should_Report_Http_Error_As_Failed()
    {
        var handler = new StreamHandler("""{"error":"bad model"}""", HttpStatusCode.BadRequest);
        using var client = CreateClient("http://localhost:1234/v1", new OpenAiProtocol(), handler);

        var result = await client.CallCompletionsStreamingAsync(CreateConversation());

        Assert.Equal(LlmStreamOutcome.Failed, result.Outcome);
        Assert.False(result.IsSuccess);
        Assert.IsType<LlmTransportException>(result.Error);
    }

    [Fact]
    public async Task T21_Client_Should_Reject_Streaming_For_Protocol_Without_Support()
    {
        var handler = new StreamHandler(OpenAiStream);
        using var client = CreateClient("http://localhost:1234/v1", new BielikProtocol(), handler);

        await Assert.ThrowsAsync<LlmUnsupportedFeatureException>(
            () => client.CallCompletionsStreamingAsync(CreateConversation()));
    }

    [Fact]
    public async Task T22_Client_Should_Reject_Streaming_For_Profile_Without_Capability()
    {
        var profile = new LlmHostProfile(
            LlmHostKind.OpenAiCompatible,
            "Host testowy",
            "http://localhost:9999/v1",
            LlmHostCapabilities.Chat,
            iSukces.Llm.Common.Schema.JSchemaFeatures.Default,
            "test",
            false,
            false,
            "Profil utworzony na potrzeby testu.");

        var handler = new StreamHandler(OpenAiStream);
        using var client = CreateClient("http://localhost:1234/v1", new OpenAiProtocol(profile), handler);

        await Assert.ThrowsAsync<LlmUnsupportedFeatureException>(
            () => client.CallCompletionsStreamingAsync(CreateConversation()));
    }

    [Fact]
    public async Task T23_Client_Should_Send_Stream_Request_To_Protocol_Path()
    {
        var handler = new StreamHandler(OpenAiStream);
        using var client = CreateClient("http://localhost:1234/v1", new OpenAiProtocol(), handler);

        await client.CallCompletionsStreamingAsync(CreateConversation());

        Assert.Equal("http://localhost:1234/v1/chat/completions", handler.LastUri!.ToString());
    }

    private static Conversation CreateConversation()
    {
        return new Conversation(new LlmModelId("gpt-4o-mini"),
        [
            ConversationMessage.User("Cześć")
        ]);
    }

    private static LlmClient CreateClient(string baseAddress, ILlmProtocol protocol, HttpMessageHandler handler)
    {
        return new LlmClient(LlmClientOptions.ForAddress(baseAddress), protocol, new HttpClient(handler));
    }

    private sealed class StreamHandler : HttpMessageHandler
    {
        private readonly string _content;
        private readonly HttpStatusCode _statusCode;

        public StreamHandler(string content, HttpStatusCode statusCode = HttpStatusCode.OK)
        {
            _content    = content;
            _statusCode = statusCode;
        }

        public Uri? LastUri { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            LastUri = request.RequestUri;

            var response = new HttpResponseMessage(_statusCode)
            {
                Content = new StringContent(_content, Encoding.UTF8, "text/event-stream")
            };

            return Task.FromResult(response);
        }
    }
}
