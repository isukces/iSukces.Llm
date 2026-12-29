using System;
using System.Collections.Generic;
using System.IO;
using iSukces.Llm.Common;
using iSukces.Llm.Common.Hosts;
using iSukces.Llm.Common.Recordings;
using Xunit;

namespace Bielik.Common.Tests;

/// <summary>
///     Testy uporządkowanej struktury katalogów magazynu nagrań oraz zapisu
///     i odczytu nagrań w plikach JSON.
/// </summary>
public class RecordingStoreTests
{
    [Fact]
    public void T01_Path_Builder_Should_Use_Domain_Types_In_Segment_Names()
    {
        var metadata = CreateMetadata(LlmHostKind.Ollama, LlmProtocolVariant.NativeOllama, "0.40.26", "chat-basic", "llama3.2");

        var path = LlmRecordingPathBuilder.BuildRelativePath(metadata, "exchange-01");

        Assert.Equal("ollama/native_ollama/0.40.26/chat-basic/llama3.2/exchange-01.json", path);
    }

    [Fact]
    public void T02_Path_Builder_Should_Convert_Host_Kind_To_Snake_Case()
    {
        Assert.Equal("ollama_open_ai_compatible", LlmRecordingPathBuilder.ToSnakeCase("OllamaOpenAiCompatible"));
        Assert.Equal("open_ai_compatible", LlmRecordingPathBuilder.ToSnakeCase("OpenAiCompatible"));
        Assert.Equal("ollama", LlmRecordingPathBuilder.ToSnakeCase("Ollama"));
    }

    [Fact]
    public void T03_Path_Builder_Should_Sanitize_Model_Name()
    {
        var metadata = CreateMetadata(LlmHostKind.Ollama, LlmProtocolVariant.NativeOllama, "0.40.26", "chat-basic", "llama3.2:latest");

        var path = LlmRecordingPathBuilder.BuildRelativePath(metadata, "exchange-01");

        Assert.Equal("ollama/native_ollama/0.40.26/chat-basic/llama3.2-latest/exchange-01.json", path);
    }

    [Fact]
    public void T04_Path_Builder_Should_Build_Directory_Without_File_Name()
    {
        var metadata = CreateMetadata(LlmHostKind.OpenAi, LlmProtocolVariant.OpenAiCompatible, "2026-01", "chat-basic", "gpt-4o-mini");

        var directory = LlmRecordingPathBuilder.BuildRelativeDirectory(metadata);

        Assert.Equal("open_ai/open_ai_compatible/2026-01/chat-basic/gpt-4o-mini", directory);
    }

    [Fact]
    public void T05_Store_Should_Save_And_Load_Exchange()
    {
        var root = CreateTemporaryDirectory();
        try
        {
            var store = new LlmRecordingStore(root);
            var exchange = CreateExchange();

            var path = store.Save(exchange);

            Assert.True(File.Exists(path));
            var loaded = store.Load("ollama/native_ollama/0.40.26/chat-basic/llama3.2/exchange-01.json");
            Assert.Equal(exchange.ExchangeId, loaded.ExchangeId);
            Assert.Equal(exchange.Request.Path, loaded.Request.Path);
            Assert.Equal(exchange.Response.Body, loaded.Response.Body);
            Assert.Equal(exchange.Metadata.HostKind, loaded.Metadata.HostKind);
            Assert.Equal(exchange.Metadata.Model.Value, loaded.Metadata.Model.Value);
            Assert.Equal(exchange.Metadata.ScenarioId.Value, loaded.Metadata.ScenarioId.Value);
        }
        finally
        {
            DeleteDirectory(root);
        }
    }

    [Fact]
    public void T06_Store_Should_Report_Existence_Of_Exchange()
    {
        var root = CreateTemporaryDirectory();
        try
        {
            var store = new LlmRecordingStore(root);
            var exchange = CreateExchange();

            Assert.False(store.Exists(exchange.Metadata, exchange.ExchangeId));
            store.Save(exchange);
            Assert.True(store.Exists(exchange.Metadata, exchange.ExchangeId));
        }
        finally
        {
            DeleteDirectory(root);
        }
    }

    [Fact]
    public void T07_Store_Should_List_Only_Files_From_Requested_Host()
    {
        var root = CreateTemporaryDirectory();
        try
        {
            var store = new LlmRecordingStore(root);
            store.Save(CreateExchange());
            store.Save(CreateExchange("exchange-02", LlmHostKind.OpenAi, LlmProtocolVariant.OpenAiCompatible, "gpt-4o-mini"));

            var paths = store.ListRelativePaths();

            Assert.Equal(2, paths.Count);
            Assert.Contains("ollama/native_ollama/0.40.26/chat-basic/llama3.2/exchange-01.json", paths);
            Assert.Contains("open_ai/open_ai_compatible/0.40.26/chat-basic/gpt-4o-mini/exchange-02.json", paths);
        }
        finally
        {
            DeleteDirectory(root);
        }
    }

    [Fact]
    public void T08_Store_Should_Overwrite_Existing_Exchange()
    {
        var root = CreateTemporaryDirectory();
        try
        {
            var store = new LlmRecordingStore(root);
            store.Save(CreateExchange());

            var updated = new LlmRecordedExchange(
                "exchange-01",
                CreateMetadata(LlmHostKind.Ollama, LlmProtocolVariant.NativeOllama, "0.40.26", "chat-basic", "llama3.2"),
                new LlmRecordedRequest("POST", "/api/chat", new Dictionary<string, string>()),
                new LlmRecordedResponse(500, new Dictionary<string, string>(), "{}"));
            store.Save(updated);

            var loaded = store.Load("ollama/native_ollama/0.40.26/chat-basic/llama3.2/exchange-01.json");
            Assert.Equal(500, loaded.Response.StatusCode);
            Assert.Single(store.ListRelativePaths());
        }
        finally
        {
            DeleteDirectory(root);
        }
    }

    private static LlmRecordingMetadata CreateMetadata(
        LlmHostKind hostKind,
        LlmProtocolVariant protocolVariant,
        string hostVersion,
        string scenarioId,
        string model)
    {
        return new LlmRecordingMetadata(
            new DateTimeOffset(2026, 12, 29, 10, 0, 0, TimeSpan.Zero),
            hostKind,
            protocolVariant,
            hostVersion,
            new LlmModelId(model),
            new LlmScenarioId(scenarioId));
    }

    private static LlmRecordedExchange CreateExchange(
        string exchangeId = "exchange-01",
        LlmHostKind hostKind = LlmHostKind.Ollama,
        LlmProtocolVariant protocolVariant = LlmProtocolVariant.NativeOllama,
        string model = "llama3.2")
    {
        var metadata = CreateMetadata(hostKind, protocolVariant, "0.40.26", "chat-basic", model);
        var request = new LlmRecordedRequest(
            "POST",
            "/api/chat",
            new Dictionary<string, string> { ["Content-Type"] = "application/json" },
            """{"model":"llama3.2"}""");
        var response = new LlmRecordedResponse(
            200,
            new Dictionary<string, string> { ["Content-Type"] = "application/json" },
            """{"message":{"content":"cześć"}}""");
        return new LlmRecordedExchange(exchangeId, metadata, request, response);
    }

    private static string CreateTemporaryDirectory()
    {
        var path = Path.Combine(Path.GetTempPath(), "llm-recordings-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        return path;
    }

    private static void DeleteDirectory(string path)
    {
        if (Directory.Exists(path))
            Directory.Delete(path, true);
    }
}
