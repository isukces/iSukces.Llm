using System;
using iSukces.Llm.Common.Hosts;
using Xunit;

namespace Llm.Integration.Tests;

/// <summary>
///     Testy konfiguracji trybu pracy testów integracyjnych.
/// </summary>
public class IntegrationRunOptionsTests
{
    [Fact]
    public void T01_Effective_Mode_Should_Apply_Mode_To_All_Hosts_When_List_Is_Empty()
    {
        var options = CreateOptions(IntegrationRunMode.Replay, []);

        Assert.Equal(IntegrationRunMode.Replay, options.EffectiveMode(LlmHostKind.Ollama));
        Assert.Equal(IntegrationRunMode.Replay, options.EffectiveMode(LlmHostKind.OpenAi));
    }

    [Fact]
    public void T02_Effective_Mode_Should_Apply_Mode_Only_To_Listed_Hosts()
    {
        var options = CreateOptions(IntegrationRunMode.Replay, [LlmHostKind.Ollama]);

        Assert.Equal(IntegrationRunMode.Replay, options.EffectiveMode(LlmHostKind.Ollama));
        Assert.Equal(IntegrationRunMode.Live, options.EffectiveMode(LlmHostKind.LmStudio));
    }

    [Fact]
    public void T03_Effective_Mode_Should_Always_Be_Live_For_Live_Mode()
    {
        var options = CreateOptions(IntegrationRunMode.Live, [LlmHostKind.Ollama]);

        Assert.Equal(IntegrationRunMode.Live, options.EffectiveMode(LlmHostKind.Ollama));
        Assert.Equal(IntegrationRunMode.Live, options.EffectiveMode(LlmHostKind.OpenAi));
    }

    [Fact]
    public void T04_Effective_Mode_Should_Support_Record_Mode()
    {
        var options = CreateOptions(IntegrationRunMode.Record, [LlmHostKind.Ollama]);

        Assert.Equal(IntegrationRunMode.Record, options.EffectiveMode(LlmHostKind.Ollama));
        Assert.Equal(IntegrationRunMode.Live, options.EffectiveMode(LlmHostKind.OpenAi));
    }

    [Fact]
    public void T05_Options_Should_Keep_Model_And_Recordings_Root()
    {
        var options = CreateOptions(IntegrationRunMode.Replay, []);

        Assert.Equal("recordings-root", options.RecordingsRoot);
        Assert.Null(options.Model);
    }

    [Fact]
    public void T06_Is_Scenario_Enabled_Should_Accept_All_Scenarios_When_List_Is_Empty()
    {
        var options = CreateOptions(IntegrationRunMode.Replay, []);

        Assert.True(options.IsScenarioEnabled("chat-basic"));
        Assert.True(options.IsScenarioEnabled("tool-call"));
    }

    [Fact]
    public void T07_Is_Scenario_Enabled_Should_Accept_Only_Listed_Scenarios()
    {
        var options = new IntegrationRunOptions(
            IntegrationRunMode.Replay,
            [],
            ["chat-basic"],
            null,
            "recordings-root");

        Assert.True(options.IsScenarioEnabled("chat-basic"));
        Assert.False(options.IsScenarioEnabled("tool-call"));
    }

    private static IntegrationRunOptions CreateOptions(
        IntegrationRunMode mode,
        LlmHostKind[] hosts)
    {
        return new IntegrationRunOptions(mode, hosts, [], null, "recordings-root");
    }
}
