using System;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using iSukces.Llm.Common;
using iSukces.Llm.Common.Domain;
using iSukces.Llm.Common.Hosts;
using iSukces.Llm.Common.Tools.Execution;
using Xunit;

namespace Llm.Integration.Tests;

/// <summary>
///     Wykonuje scenariusz integracyjny wobec hosta. Logika wykonania jest wspólna
///     dla testu i dla odświeżania nagrań, dzięki czemu nagranie powstaje z dokładnie
///     takiego samego przebiegu, jaki weryfikuje test.
/// </summary>
public static class IntegrationScenarioRunner
{
    /// <summary>
    ///     Wykonuje scenariusz i sprawdza jego oczekiwanie.
    /// </summary>
    /// <param name="context">Kontekst wykonania scenariusza.</param>
    /// <param name="scenario">Definicja scenariusza.</param>
    public static async Task RunAsync(IntegrationRunContext context, IntegrationScenario scenario)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(scenario);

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
            case IntegrationExpectation.HostRejectsRequest:
                await AssertHostRejectsRequestAsync(context, scenario);
                break;
            case IntegrationExpectation.ToolResultInConversation:
                await AssertToolResultInConversationAsync(context, scenario);
                break;
            case IntegrationExpectation.StructuredResponseWithTool:
                await AssertStructuredResponseWithToolAsync(context, scenario);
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

        var spec = ResolveToolSpec(scenario);
        var executor = CreateExecutor(scenario, spec);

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

    /// <summary>
    ///     Sprawdza, że host świadomie odrzuca żądanie. Odrzucenie jest sygnałem
    ///     rozumianym przez hosta, a nie awarią - dlatego oczekiwany jest błąd HTTP,
    ///     a nie wyjątek transportowy.
    /// </summary>
    private static async Task AssertHostRejectsRequestAsync(IntegrationRunContext context, IntegrationScenario scenario)
    {
        var model = await context.ResolveModelAsync();
        var conversation = scenario.CreateConversation(context.Profile, model);

        var operation = new Func<Task>(async () =>
        {
            await context.ExecuteWithRetryAsync(
                client => client.CallCompletionsAsync(conversation, CancellationToken.None));
        });

        var exception = await Assert.ThrowsAsync<LlmTransportException>(operation);

        Assert.NotNull(exception.StatusCode);
        Assert.NotEqual(HttpStatusCode.OK, exception.StatusCode);
    }

    /// <summary>
    ///     Sprawdza, że wynik narzędzia wraca do rozmowy i model odpowiada na jego
    ///     podstawie. Ścieżka przechodzi przez wykonanie narzędzia, dokładanie wyniku
    ///     do rozmowy i drugie wywołanie hosta.
    /// </summary>
    private static async Task AssertToolResultInConversationAsync(IntegrationRunContext context, IntegrationScenario scenario)
    {
        var model = await context.ResolveModelAsync();
        var conversation = scenario.CreateConversation(context.Profile, model);

        var spec = ResolveToolSpec(scenario);
        var executor = CreateExecutor(scenario, spec);

        var response = await context.ExecuteWithRetryAsync(
            client => client.CallCompletionsAsync(conversation, CancellationToken.None));
        var choice = response.Choices[0];

        if (choice.FinishReason.Kind != FinishReasonKind.ToolCalls)
            Assert.Skip("Model nie zgłosił wywołania narzędzia - test nie jest miarodajny.");

        var call = choice.Message.ToolCalls.Single();
        var result = executor.Execute(call);
        Assert.False(result.IsError);

        var toolMessage = new ToolResultMessage(result.Id, result.Name, result.Content.Value);
        var continued = conversation.Append(toolMessage);

        var finalResponse = await context.ExecuteWithRetryAsync(
            client => client.CallCompletionsAsync(continued, CancellationToken.None));

        Assert.NotEmpty(finalResponse.Choices);
        var finalChoice = finalResponse.Choices[0];
        Assert.False(string.IsNullOrWhiteSpace(finalChoice.Message.Content));
    }

    /// <summary>
    ///     Sprawdza, że host obsługuje odpowiedź strukturalną i wywołanie narzędzia
    ///     w jednym żądaniu. Host może odpowiedzieć jednym z dwóch sposobów, więc
    ///     wystarczy, że poprawnie obsługuje jedno z nich.
    /// </summary>
    private static async Task AssertStructuredResponseWithToolAsync(IntegrationRunContext context, IntegrationScenario scenario)
    {
        var model = await context.ResolveModelAsync();
        var conversation = scenario.CreateConversation(context.Profile, model);

        var response = await context.ExecuteWithRetryAsync(
            client => client.CallCompletionsAsync(conversation, CancellationToken.None));

        Assert.NotEmpty(response.Choices);
        var choice = response.Choices[0];

        var hasToolCall = choice.Message.ToolCalls.Length > 0;
        var hasContent = !string.IsNullOrWhiteSpace(choice.Message.Content);

        Assert.True(hasToolCall || hasContent,
            "Host nie zwrócił ani wywołania narzędzia, ani treści odpowiedzi.");
    }

    private static ToolSpec ResolveToolSpec(IntegrationScenario scenario)
    {
        if (scenario.Tools.Length == 0)
            throw new InvalidOperationException($"Scenariusz '{scenario.Id.Value}' nie definiuje narzędzi.");

        return scenario.Tools[0];
    }

    private static ToolExecutor CreateExecutor(IntegrationScenario scenario, ToolSpec spec)
    {
        var result = scenario.ToolResult;
        var handler = new ToolHandler(spec, _ => result);
        return new ToolExecutor([handler]);
    }
}
