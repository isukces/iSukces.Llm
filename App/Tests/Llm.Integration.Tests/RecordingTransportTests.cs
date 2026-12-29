using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using iSukces.Llm.Common;
using iSukces.Llm.Common.Hosts;
using iSukces.Llm.Common.Recordings;
using Xunit;

namespace Llm.Integration.Tests;

/// <summary>
///     Testy przełączania trybów pracy na poziomie warstwy transportu - nagranie
///     odpowiedzi i jej odtworzenie z magazynu.
/// </summary>
public class RecordingTransportTests
{
    [Fact]
    public async Task T01_Recording_Transport_Should_Save_Exchange_And_Replay_It()
    {
        var root = CreateTemporaryDirectory();
        try
        {
            var store = new LlmRecordingStore(root);
            var inner = new StubTransport(HttpStatusCode.OK, """{"message":{"content":"cześć"}}""");
            var recording = new RecordingLlmTransport(inner, store, LlmHostKind.Ollama, "chat-basic");

            var request = CreateRequest("""{"model":"llama3.2"}""");
            var response = await recording.SendAsync(request, CancellationToken.None);
            var body = await response.ReadAsStringAsync(CancellationToken.None);
            response.Dispose();

            Assert.Equal("""{"message":{"content":"cześć"}}""", body);
            Assert.Single(store.ListRelativePaths());

            var replay = new ReplayLlmTransport(store, LlmHostKind.Ollama, "chat-basic");
            var replayed = await replay.SendAsync(request, CancellationToken.None);
            var replayedBody = await replayed.ReadAsStringAsync(CancellationToken.None);
            replayed.Dispose();

            Assert.Equal(body, replayedBody);
        }
        finally
        {
            DeleteDirectory(root);
        }
    }

    [Fact]
    public async Task T02_Recording_Transport_Should_Redact_Secret_Headers()
    {
        var root = CreateTemporaryDirectory();
        try
        {
            var store = new LlmRecordingStore(root);
            var inner = new StubTransport(HttpStatusCode.OK, "{}");
            var recording = new RecordingLlmTransport(inner, store, LlmHostKind.Ollama, "chat-basic");

            var request = CreateRequest("""{"model":"llama3.2"}""");
            var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["Authorization"] = "Bearer sekret"
            };

            var requestWithSecret = new LlmTransportRequest(request.Method, request.Uri, headers, request.JsonBody);
            var response = await recording.SendAsync(requestWithSecret, CancellationToken.None);
            response.Dispose();

            var paths = store.ListRelativePaths();
            var exchange = store.Load(paths[0]);

            Assert.Equal(LlmRecordingRedactor.Placeholder, exchange.Request.Headers["Authorization"]);
        }
        finally
        {
            DeleteDirectory(root);
        }
    }

    [Fact]
    public async Task T03_Replay_Transport_Should_Throw_When_Recording_Is_Missing()
    {
        var root = CreateTemporaryDirectory();
        try
        {
            var store = new LlmRecordingStore(root);
            var replay = new ReplayLlmTransport(store, LlmHostKind.Ollama, "chat-basic");

            var request = CreateRequest("""{"model":"llama3.2"}""");

            await Assert.ThrowsAsync<LlmTransportException>(
                () => replay.SendAsync(request, CancellationToken.None));
        }
        finally
        {
            DeleteDirectory(root);
        }
    }

    private static LlmTransportRequest CreateRequest(string body)
    {
        var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        return new LlmTransportRequest(
            HttpMethod.Post,
            new Uri("http://localhost:11434/api/chat"),
            headers,
            body);
    }

    private static string CreateTemporaryDirectory()
    {
        var path = Path.Combine(Path.GetTempPath(), "llm-modes-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        return path;
    }

    private static void DeleteDirectory(string path)
    {
        if (Directory.Exists(path))
            Directory.Delete(path, true);
    }

    /// <summary>
    ///     Warstwa transportu zwracająca z góry ustaloną odpowiedź.
    /// </summary>
    private sealed class StubTransport : ILlmTransport
    {
        private readonly HttpStatusCode _statusCode;
        private readonly string _body;

        public StubTransport(HttpStatusCode statusCode, string body)
        {
            _statusCode = statusCode;
            _body       = body;
        }

        public Task<LlmTransportResponse> SendAsync(LlmTransportRequest request, CancellationToken cancellationToken)
        {
            var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["Content-Type"] = "application/json"
            };

            var content = new MemoryStream(Encoding.UTF8.GetBytes(_body));
            var response = new LlmTransportResponse(_statusCode, headers, content);
            return Task.FromResult(response);
        }
    }
}
