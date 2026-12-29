using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using iSukces.Llm.Common;
using iSukces.Llm.Common.Hosts;
using iSukces.Llm.Common.Recordings;
using Xunit;

namespace Llm.Integration.Tests;

/// <summary>
///     Testy aliasów modeli w warstwie testowej - rozwiązywanie aliasu wobec
///     katalogu modeli hosta oraz zapisywanie aliasu w metadanych nagrania.
/// </summary>
public class ModelAliasResolverTests
{
    [Fact]
    public void T01_Resolver_Should_Save_Resolved_Mapping()
    {
        var root = CreateTemporaryDirectory();
        try
        {
            var store = new LlmModelAliasStore(root);
            var registry = new LlmModelAliasRegistry(
            [
                new LlmModelAliasMapping(
                    new LlmModelAlias("default-chat"),
                    LlmModelAliasMatchKind.Prefix,
                    ["gpt-4o"])
            ]);
            store.Save(LlmHostKind.OpenAi, registry);

            var resolver = new IntegrationModelAliasResolver(store, LlmHostKind.OpenAi);
            var resolved = resolver.Resolve(new LlmModelAlias("default-chat"), ["gpt-4o-mini"]);

            Assert.NotNull(resolved);
            Assert.Equal("gpt-4o-mini", resolved);

            var reloaded = store.Load(LlmHostKind.OpenAi);
            var mapping = reloaded.Find(new LlmModelAlias("default-chat"));
            Assert.NotNull(mapping);
            Assert.Equal("gpt-4o-mini", mapping!.ResolvedModel!.Value.Value);
        }
        finally
        {
            DeleteDirectory(root);
        }
    }

    [Fact]
    public void T02_Resolver_Should_Return_Null_When_Alias_Is_Unknown()
    {
        var root = CreateTemporaryDirectory();
        try
        {
            var resolver = IntegrationModelAliasResolver.Create(root, LlmHostKind.OpenAi);

            var resolved = resolver.Resolve(new LlmModelAlias("default-chat"), ["gpt-4o-mini"]);

            Assert.Null(resolved);
        }
        finally
        {
            DeleteDirectory(root);
        }
    }

    [Fact]
    public void T03_Resolver_Should_Find_Alias_For_Model_Name()
    {
        var root = CreateTemporaryDirectory();
        try
        {
            var store = new LlmModelAliasStore(root);
            var registry = new LlmModelAliasRegistry(
            [
                new LlmModelAliasMapping(
                    new LlmModelAlias("default-chat"),
                    LlmModelAliasMatchKind.Prefix,
                    ["gpt-4o"])
            ]);
            store.Save(LlmHostKind.OpenAi, registry);

            var resolver = new IntegrationModelAliasResolver(store, LlmHostKind.OpenAi);
            var alias = resolver.FindAliasForModel("gpt-4o-mini");

            Assert.NotNull(alias);
            Assert.Equal("default-chat", alias!.Value.Value);
        }
        finally
        {
            DeleteDirectory(root);
        }
    }

    [Fact]
    public async Task T04_Recording_Transport_Should_Save_Alias_In_Metadata()
    {
        var root = CreateTemporaryDirectory();
        try
        {
            var store = new LlmRecordingStore(root);
            var inner = new StubTransport(HttpStatusCode.OK, "{}");
            var recording = new RecordingLlmTransport(
                inner,
                store,
                LlmHostKind.OpenAi,
                "chat-basic",
                null,
                new LlmModelAlias("default-chat"));

            var request = CreateRequest("""{"model":"gpt-4o-mini"}""");
            var response = await recording.SendAsync(request, CancellationToken.None);
            response.Dispose();

            var paths = store.ListRelativePaths();
            var exchange = store.Load(paths[0]);

            Assert.NotNull(exchange.Metadata.ModelAlias);
            Assert.Equal("default-chat", exchange.Metadata.ModelAlias!.Value.Value);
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
            new Uri("http://localhost:8000/v1/chat/completions"),
            headers,
            body);
    }

    private static string CreateTemporaryDirectory()
    {
        var path = Path.Combine(Path.GetTempPath(), "llm-alias-resolver-" + Guid.NewGuid().ToString("N"));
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
