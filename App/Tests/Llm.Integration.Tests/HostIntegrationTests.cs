using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using iSukces.Llm.Common;
using iSukces.Llm.Common.Domain;
using iSukces.Llm.Common.Hosts;
using iSukces.Llm.Common.Schema;
using iSukces.Llm.Common.Streaming;
using iSukces.Llm.Common.Tools.Execution;
using Xunit;

namespace Llm.Integration.Tests;

/// <summary>
///     Testy integracyjne przeciwko lokalnie uruchomionemu hostowi LLM.
///     Testy pomijają się, gdy host nie jest dostępny - wynik takiego pominięcia
///     nie jest potwierdzeniem możliwości hosta.
/// </summary>
public class HostIntegrationTests
{
    [Fact]
    public async Task T01_Should_list_models_of_available_host()
    {
        await SkipIfHostUnavailableAsync();

        using var client = IntegrationSettings.CreateClient();
        var models = await client.GetModelsAsync(CancellationToken.None);

        Assert.NotEmpty(models);
        Assert.All(models, model => Assert.False(string.IsNullOrWhiteSpace(model.Id)));
    }

    [Fact]
    public async Task T02_Should_complete_simple_conversation()
    {
        await SkipIfHostUnavailableAsync();

        var model = await IntegrationSettings.ResolveModelAsync();

        var conversation = new Conversation(new LlmModelId(model),
        [
            ConversationMessage.System("Odpowiadasz jednym krótkim zdaniem."),
            ConversationMessage.User("Czym jest rekurencja?")
        ]);

        var response = await IntegrationSettings.ExecuteWithRetryAsync(
            client => client.CallCompletionsAsync(conversation, CancellationToken.None));

        Assert.NotEmpty(response.Choices);
        var choice = response.Choices[0];
        Assert.False(string.IsNullOrWhiteSpace(choice.Message.Content));
        Assert.Equal(FinishReasonKind.Stop, choice.FinishReason.Kind);
    }

    [Fact]
    public async Task T03_Should_report_transport_error_for_unavailable_host()
    {
        var options = LlmClientOptions.ForAddress("http://127.0.0.1:1/v1");
        options.Timeout = TimeSpan.FromSeconds(5);

        using var client = new LlmClient(options, LlmHostFactory.CreateProtocol(LlmHostKind.OpenAiCompatible));

        var exception = await Assert.ThrowsAsync<LlmTransportException>(
            () => client.GetModelsAsync(CancellationToken.None));

        Assert.NotNull(exception.Message);
    }

    [Fact]
    public async Task T04_Should_call_tool_and_return_result()
    {
        await SkipIfHostUnavailableAsync();

        var profile = LlmHostProfiles.Get(IntegrationSettings.HostKind);
        if (!profile.Supports(LlmHostCapabilities.Tools))
            Assert.Skip($"Host {profile.Name} nie udostępnia narzędzi.");

        var model = await IntegrationSettings.ResolveModelAsync();

        var spec = new ToolSpec(new ToolName("get_current_date"), "Zwraca bieżącą datę.");
        var executor = new ToolExecutor([new ToolHandler(spec, _ => ToolResultValue.DateOnly(DateTime.Now))]);

        var conversation = new Conversation(new LlmModelId(model),
        [
            ConversationMessage.System("Użyj narzędzia get_current_date, aby odpowiedzieć na pytanie."),
            ConversationMessage.User("Jaki jest dzisiejszy dzień?")
        ])
        {
            Tools = [spec]
        };

        var response = await IntegrationSettings.ExecuteWithRetryAsync(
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

    [Fact]
    public async Task T05_Should_return_structured_response_matching_schema()
    {
        await SkipIfHostUnavailableAsync();

        var profile = LlmHostProfiles.Get(IntegrationSettings.HostKind);
        if (!profile.Supports(LlmHostCapabilities.StructuredResponse))
            Assert.Skip($"Host {profile.Name} nie udostępnia odpowiedzi strukturalnej.");

        var model = await IntegrationSettings.ResolveModelAsync();

        var schema = SimpleJsonSchemaBuilder
            .Create<City>()
            .Build(profile.SchemaFeatures);

        var conversation = new Conversation(new LlmModelId(model),
        [
            ConversationMessage.User("Podaj miasto w Polsce i liczbę jego mieszkańców.")
        ])
        {
            ResponseFormat = new ResponseFormat(schema)
        };

        var response = await IntegrationSettings.ExecuteWithRetryAsync(
            client => client.CallCompletionsAsync(conversation, CancellationToken.None));
        var content = response.Choices[0].Message.Content;

        Assert.False(string.IsNullOrWhiteSpace(content));

        var city = Newtonsoft.Json.JsonConvert.DeserializeObject<City>(content);
        Assert.NotNull(city);
        Assert.False(string.IsNullOrWhiteSpace(city!.Name));
    }

    [Fact]
    public async Task T06_Should_stream_response_and_assemble_content()
    {
        await SkipIfHostUnavailableAsync();

        var profile = LlmHostProfiles.Get(IntegrationSettings.HostKind);
        if (!profile.Supports(LlmHostCapabilities.Streaming))
            Assert.Skip($"Host {profile.Name} nie udostępnia strumienia.");

        var model = await IntegrationSettings.ResolveModelAsync();

        var conversation = new Conversation(new LlmModelId(model),
        [
            ConversationMessage.User("Wymien trzy kolory. Odpowiadaj krótko.")
        ]);

        var result = await IntegrationSettings.ExecuteWithRetryAsync(
            client => client.CallCompletionsStreamingAsync(conversation, CancellationToken.None));

        Assert.True(result.IsSuccess, result.Error?.Message);
        Assert.NotNull(result.Response);
        Assert.False(string.IsNullOrWhiteSpace(result.Response!.Choices[0].Message.Content));
    }

    [Fact]
    public async Task T07_Should_cancel_streaming_by_user()
    {
        await SkipIfHostUnavailableAsync();

        var profile = LlmHostProfiles.Get(IntegrationSettings.HostKind);
        if (!profile.Supports(LlmHostCapabilities.Streaming))
            Assert.Skip($"Host {profile.Name} nie udostępnia strumienia.");

        var model = await IntegrationSettings.ResolveModelAsync();

        using var client = IntegrationSettings.CreateClient();
        var conversation = new Conversation(new LlmModelId(model),
        [
            ConversationMessage.User("Napisz bardzo długi tekst po polsku.")
        ]);

        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        var result = await client.CallCompletionsStreamingAsync(conversation, cancellation.Token);

        Assert.Equal(LlmStreamOutcome.Cancelled, result.Outcome);
    }

    [Fact]
    public async Task T08_Should_reject_feature_not_supported_by_host()
    {
        var profile = LlmHostProfiles.Get(IntegrationSettings.HostKind);
        if (profile.Supports(LlmHostCapabilities.ToolChoice))
            Assert.Skip($"Host {profile.Name} udostępnia jawne wskazanie narzędzia.");

        using var client = IntegrationSettings.CreateClient();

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

    private static async Task SkipIfHostUnavailableAsync()
    {
        var reason = await IntegrationSettings.CheckAvailabilityAsync();
        if (reason is not null)
            Assert.Skip(reason);
    }
}
