using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading;
using System.Threading.Tasks;
using iSukces.Llm.Bielik;
using iSukces.Llm.Common;
using Xunit;

namespace Bielik.Common.Tests;

public class TransportTests
{
    private const string ModelsJson = """
    {
        "object": "list",
        "data": [
            { "id": "model-a", "object": "model", "owned_by": "local" },
            { "id": "model-b", "object": "model", "owned_by": "local" }
        ]
    }
    """;

    private const string ChatJson = """
    {
        "id": "chatcmpl-1",
        "object": "chat.completion",
        "created": 1,
        "model": "test-model",
        "choices": [
            {
                "index": 0,
                "message": { "role": "assistant", "content": "Hi" },
                "finish_reason": "stop"
            }
        ],
        "usage": { "prompt_tokens": 1, "completion_tokens": 2, "total_tokens": 3 }
    }
    """;

    [Fact]
    public void T01_BuildRequestUri_Should_Keep_BaseAddress_Path()
    {
        using var client = CreateClient("http://localhost:1234/v1", new BielikProtocol());

        var uri = client.BuildRequestUri("/chat/completions");

        Assert.Equal("http://localhost:1234/v1/chat/completions", uri.ToString());
    }

    [Fact]
    public void T02_BuildRequestUri_Should_Handle_BaseAddress_Without_Path()
    {
        using var client = CreateClient("http://localhost:1234", new BielikProtocol());

        var uri = client.BuildRequestUri("/models");

        Assert.Equal("http://localhost:1234/models", uri.ToString());
    }

    [Fact]
    public void T03_BuildRequestUri_Should_Handle_Trailing_Slash()
    {
        using var client = CreateClient("http://localhost:1234/v1/", new BielikProtocol());

        var uri = client.BuildRequestUri("/models");

        Assert.Equal("http://localhost:1234/v1/models", uri.ToString());
    }

    [Fact]
    public async Task T04_CallCompletions_Should_Use_Protocol_Path()
    {
        var handler = new RecordingHandler(_ => Task.FromResult(Json(ChatJson)));
        using var client = CreateClient("http://localhost:1234/v1", new BielikProtocol(), handler);

        var request = new ChatRequest
        {
            Model    = "test-model",
            Messages = [ChatMessage.User("Hello")]
        };

        var response = await client.CallCompletionsAsync(request, CancellationToken.None);

        Assert.Equal("chatcmpl-1", response.Id);
        Assert.Equal(1, handler.Requests.Count);
        Assert.Equal(HttpMethod.Post, handler.Requests[0].Method);
        Assert.Equal("http://localhost:1234/v1/chat/completions", handler.Requests[0].Uri.ToString());
    }

    [Fact]
    public async Task T05_GetModelsAsync_Should_Use_Protocol_Path()
    {
        var handler = new RecordingHandler(_ => Task.FromResult(Json(ModelsJson)));
        using var client = CreateClient("http://localhost:1234/v1", new BielikProtocol(), handler);

        var models = await client.GetModelsAsync(CancellationToken.None);

        Assert.Equal(2, models.Count);
        Assert.Equal("model-a", models[0].Id);
        Assert.Equal("http://localhost:1234/v1/models", handler.Requests[0].Uri.ToString());
    }

    [Fact]
    public async Task T06_Custom_Protocol_Should_Define_Own_Paths()
    {
        var handler = new RecordingHandler(_ => Task.FromResult(Json(ModelsJson)));
        using var client = CreateClient("http://localhost:11434", new OllamaLikeProtocol(), handler);

        await client.GetModelsAsync(CancellationToken.None);

        Assert.Equal("http://localhost:11434/api/tags", handler.Requests[0].Uri.ToString());
    }

    [Fact]
    public async Task T07_Error_Response_Should_Throw_LlmTransportException_With_Status()
    {
        var handler = new RecordingHandler(_ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.BadRequest)
        {
            Content = new StringContent("{\"error\":\"bad model\"}")
        }));
        using var client = CreateClient("http://localhost:1234/v1", new BielikProtocol(), handler);

        var request = new ChatRequest
        {
            Model    = "test-model",
            Messages = [ChatMessage.User("Hello")]
        };

        var exception = await Assert.ThrowsAsync<LlmTransportException>(
            () => client.CallCompletionsAsync(request, CancellationToken.None));

        Assert.Equal(HttpStatusCode.BadRequest, exception.StatusCode);
        Assert.Contains("bad model", exception.ResponseBody);
        Assert.False(exception.IsTimeout);
    }

    [Fact]
    public async Task T08_ApiKey_Should_Be_Sent_As_Bearer_Token()
    {
        var handler = new RecordingHandler(_ => Task.FromResult(Json(ModelsJson)));
        var options = LlmClientOptions.ForAddress("http://localhost:1234/v1");
        options.ApiKey = "super-secret";
        using var client = new LlmClient(options, new BielikProtocol(), new HttpClient(handler));

        await client.GetModelsAsync(CancellationToken.None);

        var authorization = handler.Requests[0].Headers.Authorization;
        Assert.NotNull(authorization);
        Assert.Equal("Bearer", authorization.Scheme);
        Assert.Equal("super-secret", authorization.Parameter);
    }

    [Fact]
    public async Task T09_Diagnostics_Should_Not_Contain_Secrets()
    {
        var handler = new RecordingHandler(_ => Task.FromResult(Json(ModelsJson)));
        var options = LlmClientOptions.ForAddress("http://localhost:1234/v1");
        options.ApiKey = "super-secret";
        using var client = new LlmClient(options, new BielikProtocol(), new HttpClient(handler));

        LlmDiagnosticEvent? captured = null;
        client.Diagnostic += (_, e) => captured = e;

        await client.GetModelsAsync(CancellationToken.None);

        Assert.NotNull(captured);
        Assert.True(captured.IsSuccess);
        Assert.Equal(HttpStatusCode.OK, captured.StatusCode);
        Assert.DoesNotContain("super-secret", captured.RequestUri);
        Assert.Null(captured.ErrorMessage);
    }

    [Fact]
    public async Task T10_Timeout_Should_Throw_LlmTransportException_With_Timeout_Flag()
    {
        var handler = new RecordingHandler(async (_, token) =>
        {
            await Task.Delay(TimeSpan.FromSeconds(30), token);
            return Json(ModelsJson);
        });
        var options = LlmClientOptions.ForAddress("http://localhost:1234/v1");
        options.Timeout = TimeSpan.FromMilliseconds(100);
        using var client = new LlmClient(options, new BielikProtocol(), new HttpClient(handler));

        var exception = await Assert.ThrowsAsync<LlmTransportException>(
            () => client.GetModelsAsync(CancellationToken.None));

        Assert.True(exception.IsTimeout);
    }

    [Fact]
    public async Task T11_Cancellation_Should_Propagate_OperationCanceledException()
    {
        var handler = new RecordingHandler(async (_, token) =>
        {
            await Task.Delay(TimeSpan.FromSeconds(30), token);
            return Json(ModelsJson);
        });
        using var client = CreateClient("http://localhost:1234/v1", new BielikProtocol(), handler);
        using var cancellation = new CancellationTokenSource();

        var task = client.GetModelsAsync(cancellation.Token);
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => task);
    }

    [Fact]
    public async Task T12_Client_Should_Be_Reusable_For_Multiple_Calls()
    {
        var handler = new RecordingHandler(_ => Task.FromResult(Json(ModelsJson)));
        using var client = CreateClient("http://localhost:1234/v1", new BielikProtocol(), handler);

        await client.GetModelsAsync(CancellationToken.None);
        await client.GetModelsAsync(CancellationToken.None);
        await client.GetModelsAsync(CancellationToken.None);

        Assert.Equal(3, handler.Requests.Count);
    }

    [Fact]
    public void T13_Empty_BaseAddress_Should_Throw()
    {
        var options = new LlmClientOptions { BaseAddress = "  " };

        Assert.Throws<ArgumentException>(() => new LlmClient(options, new BielikProtocol()));
    }

    [Fact]
    public async Task T14_Client_Should_Use_Injected_Transport()
    {
        var transport = new FakeTransport(Json(ModelsJson));
        using var client = new LlmClient(
            LlmClientOptions.ForAddress("http://localhost:1234/v1"),
            new BielikProtocol(),
            transport);

        var models = await client.GetModelsAsync(CancellationToken.None);

        Assert.Equal(2, models.Count);
        Assert.NotNull(transport.LastRequest);
        Assert.Equal(HttpMethod.Get, transport.LastRequest!.Method);
        Assert.Equal("http://localhost:1234/v1/models", transport.LastRequest.Uri.ToString());
    }

    [Fact]
    public async Task T15_Client_Should_Pass_ApiKey_And_Body_To_Transport()
    {
        var transport = new FakeTransport(Json(ChatJson));
        var options = LlmClientOptions.ForAddress("http://localhost:1234/v1");
        options.ApiKey = "super-secret";
        using var client = new LlmClient(options, new BielikProtocol(), transport);

        var request = new ChatRequest
        {
            Model    = "test-model",
            Messages = [ChatMessage.User("Hello")]
        };

        await client.CallCompletionsAsync(request, CancellationToken.None);

        Assert.NotNull(transport.LastRequest);
        Assert.Equal("Bearer super-secret", transport.LastRequest!.Headers["Authorization"]);
        Assert.Contains("test-model", transport.LastRequest.JsonBody);
    }

    [Fact]
    public async Task T16_Transport_Error_Status_Should_Throw_LlmTransportException()
    {
        var transport = new FakeTransport(new HttpResponseMessage(HttpStatusCode.BadRequest)
        {
            Content = new StringContent("{\"error\":\"bad model\"}")
        });
        using var client = new LlmClient(
            LlmClientOptions.ForAddress("http://localhost:1234/v1"),
            new BielikProtocol(),
            transport);

        var exception = await Assert.ThrowsAsync<LlmTransportException>(
            () => client.GetModelsAsync(CancellationToken.None));

        Assert.Equal(HttpStatusCode.BadRequest, exception.StatusCode);
        Assert.Contains("bad model", exception.ResponseBody);
    }

    private static LlmClient CreateClient(string baseAddress, ILlmProtocol protocol, HttpMessageHandler? handler = null)
    {
        if (handler is null)
            return new LlmClient(LlmClientOptions.ForAddress(baseAddress), protocol);

        return new LlmClient(LlmClientOptions.ForAddress(baseAddress), protocol, new HttpClient(handler));
    }

    private static HttpResponseMessage Json(string content)
    {
        return new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(content, System.Text.Encoding.UTF8, "application/json")
        };
    }

    private sealed class OllamaLikeProtocol : ILlmProtocol
    {
        public string ModelsPath => "/api/tags";

        public TOut DeserializeChatResponse(string json)
        {
            throw new NotSupportedException();
        }

        public string Serialize<T>(T obj, bool humanFriendly = false)
        {
            throw new NotSupportedException();
        }
    }

    private sealed class RecordingHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> _responder;

        public RecordingHandler(Func<HttpRequestMessage, Task<HttpResponseMessage>> responder)
        {
            _responder = (request, _) => responder(request);
        }

        public RecordingHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> responder)
        {
            _responder = responder;
        }

        public List<RecordedRequest> Requests { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add(new RecordedRequest(request.Method, request.RequestUri!, request.Headers));
            return await _responder(request, cancellationToken);
        }
    }

    private sealed record RecordedRequest(HttpMethod Method, Uri Uri, HttpRequestHeaders Headers);

    private sealed class FakeTransport : ILlmTransport
    {
        private readonly HttpResponseMessage _response;

        public FakeTransport(HttpResponseMessage response)
        {
            _response = response;
        }

        public LlmTransportRequest? LastRequest { get; private set; }

        public async Task<LlmTransportResponse> SendAsync(LlmTransportRequest request, CancellationToken cancellationToken)
        {
            LastRequest = request;

            var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var header in _response.Headers)
                headers[header.Key] = string.Join(",", header.Value);

            var stream = await _response.Content.ReadAsStreamAsync(cancellationToken);
            return new LlmTransportResponse(_response.StatusCode, headers, stream, _response);
        }
    }
}
