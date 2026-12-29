using System;
using System.Collections.Generic;
using System.IO;
using iSukces.Llm.Common;
using iSukces.Llm.Common.Hosts;
using iSukces.Llm.Common.Recordings;
using Xunit;

namespace Bielik.Common.Tests;

/// <summary>
///     Testy raportu świeżości nagrań. Raport ma dwa niezależne sygnały - wiek nagrania
///     oraz zgodność deklaracji profilu hosta - i sam w sobie nie unieważnia nagrania.
/// </summary>
public class RecordingFreshnessTests
{
    private static readonly DateTimeOffset ReferenceMoment = new(2026, 12, 29, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void T01_Policy_Should_Evaluate_Freshness_Level_From_Age()
    {
        var policy = new LlmRecordingFreshnessPolicy(
            LlmHostKind.Ollama,
            TimeSpan.FromDays(30),
            TimeSpan.FromDays(180));

        Assert.Equal(LlmRecordingFreshnessLevel.Fresh, policy.Evaluate(TimeSpan.FromDays(1)));
        Assert.Equal(LlmRecordingFreshnessLevel.Aging, policy.Evaluate(TimeSpan.FromDays(45)));
        Assert.Equal(LlmRecordingFreshnessLevel.Stale, policy.Evaluate(TimeSpan.FromDays(200)));
    }

    [Fact]
    public void T02_Policy_Should_Reject_Invalid_Thresholds()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new LlmRecordingFreshnessPolicy(LlmHostKind.Ollama, TimeSpan.Zero, TimeSpan.FromDays(1)));

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new LlmRecordingFreshnessPolicy(LlmHostKind.Ollama, TimeSpan.FromDays(10), TimeSpan.FromDays(5)));
    }

    [Fact]
    public void T03_Options_Should_Use_Default_Threshold_For_Host_Without_Policy()
    {
        var options = new LlmRecordingFreshnessOptions(ReferenceMoment);

        var policy = options.GetPolicy(LlmHostKind.Ollama);

        Assert.Equal(LlmRecordingFreshnessOptions.DefaultFreshThreshold, policy.FreshThreshold);
        Assert.Equal(LlmRecordingFreshnessOptions.DefaultStaleThreshold, policy.StaleThreshold);
    }

    [Fact]
    public void T04_Options_Should_Use_Host_Specific_Threshold()
    {
        var options = LlmRecordingFreshnessOptions.CreateDefault(ReferenceMoment);

        var policy = options.GetPolicy(LlmHostKind.OpenAi);

        Assert.Equal(TimeSpan.FromDays(14), policy.FreshThreshold);
        Assert.Equal(TimeSpan.FromDays(90), policy.StaleThreshold);
    }

    [Fact]
    public void T05_Analyzer_Should_Report_Stale_Recordings_Without_Failing()
    {
        var root = CreateTemporaryDirectory();
        try
        {
            var store = new LlmRecordingStore(root);
            store.Save(CreateExchange("old-exchange", ReferenceMoment.AddDays(-400)));

            var options = new LlmRecordingFreshnessOptions(ReferenceMoment);
            var analyzer = new LlmRecordingFreshnessAnalyzer(store, options);

            var report = analyzer.Analyze();

            Assert.Equal(1, report.TotalCount);
            Assert.Single(report.StaleEntries);
            Assert.True(report.HasRefreshSuggestions);
        }
        finally
        {
            DeleteDirectory(root);
        }
    }

    [Fact]
    public void T06_Analyzer_Should_Report_Fresh_Recordings_Without_Refresh_Suggestion()
    {
        var root = CreateTemporaryDirectory();
        try
        {
            var store = new LlmRecordingStore(root);
            store.Save(CreateExchange("new-exchange", ReferenceMoment.AddDays(-1)));

            var options = new LlmRecordingFreshnessOptions(ReferenceMoment);
            var analyzer = new LlmRecordingFreshnessAnalyzer(store, options);

            var report = analyzer.Analyze();

            Assert.Single(report.Filter(LlmRecordingFreshnessLevel.Fresh));
            Assert.False(report.HasRefreshSuggestions);
        }
        finally
        {
            DeleteDirectory(root);
        }
    }

    [Fact]
    public void T07_Analyzer_Should_Detect_Version_Mismatch_Against_Host_Profile()
    {
        var root = CreateTemporaryDirectory();
        try
        {
            var store = new LlmRecordingStore(root);
            store.Save(CreateExchange("mismatch-exchange", ReferenceMoment.AddDays(-1), hostVersion: "0.1.0"));

            var options = new LlmRecordingFreshnessOptions(ReferenceMoment);
            var analyzer = new LlmRecordingFreshnessAnalyzer(store, options);

            var report = analyzer.Analyze();

            var entry = Assert.Single(report.Entries);
            Assert.Equal(LlmRecordingDeclarationStatus.VersionMismatch, entry.DeclarationStatus);
            Assert.True(entry.RequiresRefresh);
        }
        finally
        {
            DeleteDirectory(root);
        }
    }

    [Fact]
    public void T08_Analyzer_Should_Report_Unconfirmed_Declaration_For_Unconfirmed_Profile()
    {
        var root = CreateTemporaryDirectory();
        try
        {
            var store = new LlmRecordingStore(root);
            store.Save(CreateExchange(
                "unconfirmed-exchange",
                ReferenceMoment.AddDays(-1),
                hostKind: LlmHostKind.OpenAi,
                protocolVariant: LlmProtocolVariant.OpenAiCompatible,
                hostVersion: "2026-12"));

            var options = new LlmRecordingFreshnessOptions(ReferenceMoment);
            var analyzer = new LlmRecordingFreshnessAnalyzer(store, options);

            var report = analyzer.Analyze();

            var entry = Assert.Single(report.Entries);
            Assert.Equal(LlmRecordingDeclarationStatus.Unconfirmed, entry.DeclarationStatus);
        }
        finally
        {
            DeleteDirectory(root);
        }
    }

    [Fact]
    public void T09_Analyzer_Should_Filter_Report_By_Host()
    {
        var root = CreateTemporaryDirectory();
        try
        {
            var store = new LlmRecordingStore(root);
            store.Save(CreateExchange("ollama-exchange", ReferenceMoment.AddDays(-1)));
            store.Save(CreateExchange(
                "openai-exchange",
                ReferenceMoment.AddDays(-1),
                hostKind: LlmHostKind.OpenAi,
                protocolVariant: LlmProtocolVariant.OpenAiCompatible,
                hostVersion: "2026-12"));

            var options = new LlmRecordingFreshnessOptions(ReferenceMoment);
            var analyzer = new LlmRecordingFreshnessAnalyzer(store, options);

            var report = analyzer.Analyze(LlmHostKind.OpenAi);

            Assert.Equal(1, report.TotalCount);
            Assert.Equal(LlmHostKind.OpenAi, report.Entries[0].Metadata.HostKind);
        }
        finally
        {
            DeleteDirectory(root);
        }
    }

    private static LlmRecordedExchange CreateExchange(
        string exchangeId,
        DateTimeOffset capturedAt,
        LlmHostKind hostKind = LlmHostKind.Ollama,
        LlmProtocolVariant protocolVariant = LlmProtocolVariant.NativeOllama,
        string hostVersion = "0.40.26")
    {
        var metadata = new LlmRecordingMetadata(
            capturedAt,
            hostKind,
            protocolVariant,
            hostVersion,
            new LlmModelId("llama3.2"),
            new LlmScenarioId("chat-basic"));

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
        var path = Path.Combine(Path.GetTempPath(), "llm-freshness-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        return path;
    }

    private static void DeleteDirectory(string path)
    {
        if (Directory.Exists(path))
            Directory.Delete(path, true);
    }
}
