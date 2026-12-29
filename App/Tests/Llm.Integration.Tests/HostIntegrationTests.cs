using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using iSukces.Llm.Common;
using iSukces.Llm.Common.Domain;
using iSukces.Llm.Common.Hosts;
using iSukces.Llm.Common.Streaming;
using iSukces.Llm.Common.Tools.Execution;
using Xunit;

namespace Llm.Integration.Tests;

/// <summary>
///     Testy integracyjne przeciwko lokalnie uruchomionemu hostowi LLM.
///     Testy są parametryzowane scenariuszami z katalogu scenariuszy, a pomijanie
///     wynika z trybu pracy i z profilu hosta, a nie z osobnych wywołań w każdym teście.
///     Wynik pominięcia nie jest potwierdzeniem możliwości hosta.
/// </summary>
public class HostIntegrationTests
{
    /// <summary>
    ///     Scenariusze wykonywane wobec hosta wskazanego w konfiguracji.
    /// </summary>
    public static TheoryData<IntegrationScenario> Scenarios => new(
        IntegrationScenarioCatalog.For(IntegrationSettings.HostKind));

    [Theory]
    [MemberData(nameof(Scenarios))]
    public async Task T01_Should_fulfill_scenario_expectation(IntegrationScenario scenario)
    {
        var context = IntegrationSettings.CreateContext(scenario);

        var reason = await context.GetSkipReasonAsync();
        if (reason is not null)
            Assert.Skip(reason);

        switch (scenario.Expectation)
        {
            case IntegrationExpectation.ModelsListed:
                await AssertModelsListedAsync(context);
                break;
            case IntegrationExpectation.ChatResponse:
                await AssertChatResponseAsync(context, scenario);
                break;
            case IntegrationExpectation.ToolCall:
                await AssertToolCallAsync(context, scenario);
                break;
            case IntegrationExpectation.StructuredResponse:
                await AssertStructuredResponseAsync(context, scenario);
                break;
            case IntegrationExpectation.StreamedResponse:
                await AssertStreamedResponseAsync(context, scenario);
                break;
            case IntegrationExpectation.TransportError:
                await AssertTransportErrorAsync();
                break;
            case IntegrationExpectation.UnsupportedFeature:
                await AssertUnsupportedFeatureAsync(context);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(scenario), scenario.Expectation, "Nieznane oczekiwanie scenariusza.");
        }
    }

    private static async Task AssertModelsListedAsync(IntegrationRunContext context)
    {
        using var client = context.CreateClient();
        var models = await client.GetModelsAsync(CancellationToken.None);

        Assert.NotEmpty(models);
        Assert.All(models, model => Assert.False(string.IsNullOrWhiteSpace(model.Id)));
    }

    private static async Task AssertChatResponseAsync(IntegrationRunContext context, IntegrationScenario scenario)
    {
        var model = await context.ResolveModelAsync();
        var conversation = scenario.CreateConversation(context.Profile, model);

        var response = await context.ExecuteWithRetryAsync(
            client => client.CallCompletionsAsync(conversation, CancellationToken.None));

        Assert.NotEmpty(response.Choices);
        var choice = response.Choices[0];
        Assert.False(string.IsNullOrWhiteSpace(choice.Message.Content));
        Assert.Equal(FinishReasonKind.Stop, choice.FinishReason.Kind);
    }

    private static async Task AssertToolCallAsync(IntegrationRunContext context, IntegrationScenario scenario)
    {
        var model = await context.ResolveModelAsync();
        var conversation = scenario.CreateConversation(context.Profile, model);

        var spec = IntegrationScenarioCatalog.DateTool;
        var executor = new ToolExecutor([new ToolHandler(spec, _ => ToolResultValue.DateOnly(DateTime.Now))]);

        var response = await context.ExecuteWithRetryAsync(
            client => client.CallCompletionsAsync(conversation, CancellationToken.None));
        var choice = response.Choices[0];

        if (choice.FinishReason.Kind != FinishReasonKind.ToolCalls)
            Assert.Skip("Model nie zgłosił wywołania narzędzia - test nie jest miarodajny.");

        var call = choice.Message.ToolCalls.Single();
        Assert.Equal(spec.Name, call.Name);

        var result = executor.Execute(call);
        Assert.False(result.IsError);
        Assert.False(string.IsNullOrWhiteSpace(result.Content.Value));
    }

    private static async Task AssertStructuredResponseAsync(IntegrationRunContext context, IntegrationScenario scenario)
    {
        var model = await context.ResolveModelAsync();
        var conversation = scenario.CreateConversation(context.Profile, model);

        var response = await context.ExecuteWithRetryAsync(
            client => client.CallCompletionsAsync(conversation, CancellationToken.None));
        var content = response.Choices[0].Message.Content;

        Assert.False(string.IsNullOrWhiteSpace(content));

        var city = Newtonsoft.Json.JsonConvert.DeserializeObject<City>(content);
        Assert.NotNull(city);
        Assert.False(string.IsNullOrWhiteSpace(city!.Name));
    }

    private static async Task AssertStreamedResponseAsync(IntegrationRunContext context, IntegrationScenario scenario)
    {
        var model = await context.ResolveModelAsync();
        var conversation = scenario.CreateConversation(context.Profile, model);

        var result = await context.ExecuteWithRetryAsync(
            client => client.CallCompletionsStreamingAsync(conversation, CancellationToken.None));

        Assert.True(result.IsSuccess, result.Error?.Message);
        Assert.NotNull(result.Response);
        Assert.False(string.IsNullOrWhiteSpace(result.Response!.Choices[0].Message.Content));
    }

    private static async Task AssertTransportErrorAsync()
    {
        var options = LlmClientOptions.ForAddress("http://127.0.0.1:1/v1");
        options.Timeout = TimeSpan.FromSeconds(5);

        using var client = new LlmClient(options, LlmHostFactory.CreateProtocol(LlmHostKind.OpenAiCompatible));

        var exception = await Assert.ThrowsAsync<LlmTransportException>(
            () => client.GetModelsAsync(CancellationToken.None));

        Assert.NotNull(exception.Message);
    }

    private static async Task AssertUnsupportedFeatureAsync(IntegrationRunContext context)
    {
        var profile = context.Profile;
        if (profile.Supports(LlmHostCapabilities.ToolChoice))
            Assert.Skip($"Host {profile.Name} udostępnia jawne wskazanie narzędzia.");

        using var client = context.CreateClient();

        var conversation = new Conversation(new LlmModelId("test"),
        [
            ConversationMessage.User("Cześć")
        ])
        {
            ToolChoice = ToolChoice.Auto
        };

        await Assert.ThrowsAsync<LlmUnsupportedFeatureException>(
            () => client.CallCompletionsAsync(conversation, CancellationToken.None));
    }
}
