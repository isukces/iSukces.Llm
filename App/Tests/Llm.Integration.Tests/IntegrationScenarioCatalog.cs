using System;
using System.Collections.Generic;
using iSukces.Llm.Common;
using iSukces.Llm.Common.Domain;
using iSukces.Llm.Common.Hosts;
using iSukces.Llm.Common.Schema;

namespace Llm.Integration.Tests;

/// <summary>
///     Katalog scenariuszy testów integracyjnych. Scenariusze są opisane raz,
///     niezależnie od hosta, wobec którego są wykonywane - różnice między hostami
///     wynikają z ich profili, a nie z definicji scenariusza.
/// </summary>
public static class IntegrationScenarioCatalog
{
    /// <summary>
    ///     Scenariusz listowania modeli udostępnianych przez hosta.
    /// </summary>
    public const string ModelsScenarioId = "models-list";

    /// <summary>
    ///     Scenariusz prostej rozmowy z modelem.
    /// </summary>
    public const string ChatScenarioId = "chat-basic";

    /// <summary>
    ///     Scenariusz wywołania narzędzia przez model.
    /// </summary>
    public const string ToolCallScenarioId = "tool-call";

    /// <summary>
    ///     Scenariusz odpowiedzi strukturalnej zgodnej ze schematem JSON.
    /// </summary>
    public const string StructuredResponseScenarioId = "structured-response";

    /// <summary>
    ///     Scenariusz strumieniowej odpowiedzi hosta.
    /// </summary>
    public const string StreamingScenarioId = "streaming";

    /// <summary>
    ///     Scenariusz błędu transportu dla nieosiągalnego hosta.
    /// </summary>
    public const string TransportErrorScenarioId = "transport-error";

    /// <summary>
    ///     Scenariusz odrzucenia funkcji nieobsługiwanej przez hosta.
    /// </summary>
    public const string UnsupportedFeatureScenarioId = "unsupported-feature";

    /// <summary>
    ///     Narzędzie udostępniane modelowi w scenariuszu wywołania narzędzia.
    /// </summary>
    public static ToolSpec DateTool { get; } = new(
        new ToolName("get_current_date"),
        "Zwraca bieżącą datę.");

    /// <summary>
    ///     Zwraca scenariusze wykonywane wobec hosta o podanym rodzaju.
    /// </summary>
    /// <param name="hostKind">Rodzaj hosta.</param>
    public static IReadOnlyList<IntegrationScenario> For(LlmHostKind hostKind)
    {
        var scenarios = new List<IntegrationScenario>
        {
            CreateModelsScenario(hostKind),
            CreateChatScenario(hostKind),
            CreateToolCallScenario(hostKind),
            CreateStructuredResponseScenario(hostKind),
            CreateStreamingScenario(hostKind),
            CreateTransportErrorScenario(hostKind),
            CreateUnsupportedFeatureScenario(hostKind)
        };

        scenarios.AddRange(IntegrationAdvancedScenarioCatalog.For(hostKind));
        return scenarios;
    }

    /// <summary>
    ///     Zwraca scenariusz o podanym identyfikatorze.
    /// </summary>
    /// <param name="hostKind">Rodzaj hosta.</param>
    /// <param name="scenarioId">Identyfikator scenariusza.</param>
    public static IntegrationScenario Find(LlmHostKind hostKind, LlmScenarioId scenarioId)
    {
        var scenarios = For(hostKind);
        foreach (var scenario in scenarios)
        {
            if (scenario.Id == scenarioId)
                return scenario;
        }

        throw new ArgumentOutOfRangeException(
            nameof(scenarioId),
            scenarioId,
            $"Nieznany scenariusz dla hosta {hostKind}.");
    }

    private static IntegrationScenario CreateModelsScenario(LlmHostKind hostKind)
    {
        return new IntegrationScenario(
            new LlmScenarioId(ModelsScenarioId),
            "Host udostępnia listę modeli.",
            hostKind,
            IntegrationExpectation.ModelsListed,
            (_, _) => throw new InvalidOperationException("Scenariusz listowania modeli nie buduje rozmowy."),
            LlmHostCapabilities.ModelsList);
    }

    private static IntegrationScenario CreateChatScenario(LlmHostKind hostKind)
    {
        return new IntegrationScenario(
            new LlmScenarioId(ChatScenarioId),
            "Host odpowiada na prostą rozmowę.",
            hostKind,
            IntegrationExpectation.ChatResponse,
            (_, model) => new Conversation(new LlmModelId(model),
            [
                ConversationMessage.System("Odpowiadasz jednym krótkim zdaniem."),
                ConversationMessage.User("Czym jest rekurencja?")
            ]),
            LlmHostCapabilities.Chat);
    }

    private static IntegrationScenario CreateToolCallScenario(LlmHostKind hostKind)
    {
        return new IntegrationScenario(
            new LlmScenarioId(ToolCallScenarioId),
            "Model zgłasza wywołanie narzędzia.",
            hostKind,
            IntegrationExpectation.ToolCall,
            (_, model) => new Conversation(new LlmModelId(model),
            [
                ConversationMessage.System("Użyj narzędzia get_current_date, aby odpowiedzieć na pytanie."),
                ConversationMessage.User("Jaki jest dzisiejszy dzień?")
            ])
            {
                Tools = [DateTool]
            },
            LlmHostCapabilities.Tools);
    }

    private static IntegrationScenario CreateStructuredResponseScenario(LlmHostKind hostKind)
    {
        return new IntegrationScenario(
            new LlmScenarioId(StructuredResponseScenarioId),
            "Host zwraca odpowiedź zgodną ze schematem JSON.",
            hostKind,
            IntegrationExpectation.StructuredResponse,
            (profile, model) =>
            {
                var schema = CreateCitySchema(profile);
                return new Conversation(new LlmModelId(model),
                [
                    ConversationMessage.User("Podaj miasto w Polsce i liczbę jego mieszkańców.")
                ])
                {
                    ResponseFormat = new ResponseFormat(schema)
                };
            },
            LlmHostCapabilities.StructuredResponse);
    }

    private static IntegrationScenario CreateStreamingScenario(LlmHostKind hostKind)
    {
        return new IntegrationScenario(
            new LlmScenarioId(StreamingScenarioId),
            "Host przesyła odpowiedź strumieniowo.",
            hostKind,
            IntegrationExpectation.StreamedResponse,
            (_, model) => new Conversation(new LlmModelId(model),
            [
                ConversationMessage.User("Wymien trzy kolory. Odpowiadaj krótko.")
            ]),
            LlmHostCapabilities.Streaming);
    }

    private static IntegrationScenario CreateTransportErrorScenario(LlmHostKind hostKind)
    {
        return new IntegrationScenario(
            new LlmScenarioId(TransportErrorScenarioId),
            "Nieosiągalny host zgłasza błąd transportu.",
            hostKind,
            IntegrationExpectation.TransportError,
            (_, _) => throw new InvalidOperationException("Scenariusz błędu transportu nie buduje rozmowy."));
    }

    private static IntegrationScenario CreateUnsupportedFeatureScenario(LlmHostKind hostKind)
    {
        return new IntegrationScenario(
            new LlmScenarioId(UnsupportedFeatureScenarioId),
            "Host jawnie odrzuca funkcję, której nie udostępnia.",
            hostKind,
            IntegrationExpectation.UnsupportedFeature,
            (_, _) => throw new InvalidOperationException("Scenariusz nieobsługiwanej funkcji nie buduje rozmowy."));
    }

    private static JSchema CreateCitySchema(LlmHostProfile profile)
    {
        var builder = SimpleJsonSchemaBuilder.Create<City>();
        return builder.Build(profile.SchemaFeatures);
    }
}
