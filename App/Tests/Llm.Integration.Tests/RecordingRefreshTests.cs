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
///     Testy częściowego odświeżania nagrań. Odświeżenie jednego hosta nie może
///     naruszać nagrań pozostałych hostów ani nagrań spoza wybranego filtra.
/// </summary>
public class RecordingRefreshTests
{
    [Fact]
    public void T01_Filter_Should_Match_Only_Requested_Host()
    {
        var metadata = CreateMetadata(LlmHostKind.Ollama, "chat-basic", "llama3.2");

        var filter = new LlmRecordingRefreshFilter(LlmHostKind.Ollama);
        Assert.True(filter.Matches(metadata));

        var other = new LlmRecordingRefreshFilter(LlmHostKind.LmStudio);
        Assert.False(other.Matches(metadata));
    }

    [Fact]
    public void T02_Filter_Should_Match_Only_Requested_Scenario_And_Model()
    {
        var metadata = CreateMetadata(LlmHostKind.Ollama, "chat-basic", "llama3.2");

        Assert.True(new LlmRecordingRefreshFilter(scenarioId: new LlmScenarioId("chat-basic")).Matches(metadata));
        Assert.False(new LlmRecordingRefreshFilter(scenarioId: new LlmScenarioId("tool-call")).Matches(metadata));
        Assert.True(new LlmRecordingRefreshFilter(model: new LlmModelId("llama3.2")).Matches(metadata));
        Assert.False(new LlmRecordingRefreshFilter(model: new LlmModelId("qwen")).Matches(metadata));
    }

    [Fact]
    public async Task T03_Refreshing_Transport_Should_Overwrite_Existing_Recording_In_Place()
    {
        var root = CreateTemporaryDirectory();
        try
        {
            var store = new LlmRecordingStore(root);
            var request = CreateRequest("""{"model":"llama3.2"}""");

            var recording = new RecordingLlmTransport(
                new StubTransport(HttpStatusCode.OK, """{"old":true}"""),
                store,
                LlmHostKind.Ollama,
                "chat-basic");

            var first = await recording.SendAsync(request, CancellationToken.None);
            first.Dispose();

            var pathsBefore = store.ListRelativePaths();
            Assert.Single(pathsBefore);

            var refreshing = new RefreshingLlmTransport(
                new StubTransport(HttpStatusCode.OK, """{"new":true}"""),
                store,
                new LlmRecordingRefreshFilter(LlmHostKind.Ollama),
                LlmRecordingRefreshMode.Overwrite,
                LlmHostKind.Ollama,
                "chat-basic");

            var second = await refreshing.SendAsync(request, CancellationToken.None);
            var body = await second.ReadAsStringAsync(CancellationToken.None);
            second.Dispose();

            Assert.Equal("""{"new":true}""", body);

            var pathsAfter = store.ListRelativePaths();
            Assert.Single(pathsAfter);
            Assert.Equal(pathsBefore[0], pathsAfter[0]);

            var exchange = store.Load(pathsAfter[0]);
            Assert.Equal("""{"new":true}""", exchange.Response.Body);
        }
        finally
        {
            DeleteDirectory(root);
        }
    }

    [Fact]
    public async Task T04_Refreshing_Transport_Should_Not_Overwrite_In_Missing_Only_Mode()
    {
        var root = CreateTemporaryDirectory();
        try
        {
            var store = new LlmRecordingStore(root);
            var request = CreateRequest("""{"model":"llama3.2"}""");

            var recording = new RecordingLlmTransport(
                new StubTransport(HttpStatusCode.OK, """{"old":true}"""),
                store,
                LlmHostKind.Ollama,
                "chat-basic");

            var first = await recording.SendAsync(request, CancellationToken.None);
            first.Dispose();

            var refreshing = new RefreshingLlmTransport(
                new StubTransport(HttpStatusCode.OK, """{"new":true}"""),
                store,
                new LlmRecordingRefreshFilter(LlmHostKind.Ollama),
                LlmRecordingRefreshMode.MissingOnly,
                LlmHostKind.Ollama,
                "chat-basic");

            var second = await refreshing.SendAsync(request, CancellationToken.None);
            second.Dispose();

            var paths = store.ListRelativePaths();
            Assert.Single(paths);

            var exchange = store.Load(paths[0]);
            Assert.Equal("""{"old":true}""", exchange.Response.Body);
        }
        finally
        {
            DeleteDirectory(root);
        }
    }

    [Fact]
    public async Task T05_Refreshing_Transport_Should_Not_Touch_Recordings_Of_Other_Hosts()
    {
        var root = CreateTemporaryDirectory();
        try
        {
            var store = new LlmRecordingStore(root);
            var request = CreateRequest("""{"model":"llama3.2"}""");

            var ollama = new RecordingLlmTransport(
                new StubTransport(HttpStatusCode.OK, """{"ollama":true}"""),
                store,
                LlmHostKind.Ollama,
                "chat-basic");

            var ollamaResponse = await ollama.SendAsync(request, CancellationToken.None);
            ollamaResponse.Dispose();

            var lmStudio = new RecordingLlmTransport(
                new StubTransport(HttpStatusCode.OK, """{"lmstudio":true}"""),
                store,
                LlmHostKind.LmStudio,
                "chat-basic");

            var lmStudioResponse = await lmStudio.SendAsync(request, CancellationToken.None);
            lmStudioResponse.Dispose();

            var refreshing = new RefreshingLlmTransport(
                new StubTransport(HttpStatusCode.OK, """{"ollama-new":true}"""),
                store,
                new LlmRecordingRefreshFilter(LlmHostKind.Ollama),
                LlmRecordingRefreshMode.Overwrite,
                LlmHostKind.Ollama,
                "chat-basic");

            var refreshed = await refreshing.SendAsync(request, CancellationToken.None);
            refreshed.Dispose();

            var paths = store.ListRelativePaths();
            Assert.Equal(2, paths.Count);

            foreach (var path in paths)
            {
                var exchange = store.Load(path);
                if (exchange.Metadata.HostKind == LlmHostKind.LmStudio)
                    Assert.Equal("""{"lmstudio":true}""", exchange.Response.Body);
                else
                    Assert.Equal("""{"ollama-new":true}""", exchange.Response.Body);
            }
        }
        finally
        {
            DeleteDirectory(root);
        }
    }

    private static LlmRecordingMetadata CreateMetadata(
        LlmHostKind hostKind,
        string scenarioId,
        string model)
    {
        return new LlmRecordingMetadata(
            DateTimeOffset.UtcNow,
            hostKind,
            hostKind.FromHostKind(),
            "1.0",
            new LlmModelId(model),
            new LlmScenarioId(scenarioId));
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
        var path = Path.Combine(Path.GetTempPath(), "llm-refresh-" + Guid.NewGuid().ToString("N"));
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
