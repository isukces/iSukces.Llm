using System;
using System.Collections.Generic;
using iSukces.Llm.Common;
using iSukces.Llm.Common.Domain;
using iSukces.Llm.Common.Hosts;
using iSukces.Llm.Common.Schema;
using Newtonsoft.Json.Linq;

namespace Llm.Integration.Tests;

/// <summary>
///     Katalog scenariuszy zaawansowanych - scenariuszy obejmujących odpowiedź
///     strukturalną, narzędzia i świadome odrzucenie żądania przez hosta. Różnice
///     między dostawcami są w tych obszarach największe, dlatego każdy scenariusz
///     jest opisany jawnie: ma własny identyfikator, opis oczekiwanego zachowania
///     i rodzaj oczekiwania.
/// </summary>
public static class IntegrationAdvancedScenarioCatalog
{
    /// <summary>
    ///     Scenariusz odpowiedzi strukturalnej ze schematem zawierającym referencje <c>$ref</c>.
    /// </summary>
    public const string SchemaWithReferencesScenarioId = "schema-with-references";

    /// <summary>
    ///     Scenariusz odpowiedzi strukturalnej ze schematem bez referencji <c>$ref</c>.
    /// </summary>
    public const string SchemaWithoutReferencesScenarioId = "schema-without-references";

    /// <summary>
    ///     Scenariusz odpowiedzi strukturalnej ze ścisłym dopasowaniem do schematu.
    /// </summary>
    public const string SchemaStrictScenarioId = "schema-strict";

    /// <summary>
    ///     Scenariusz odpowiedzi strukturalnej bez ścisłego dopasowania do schematu.
    /// </summary>
    public const string SchemaNonStrictScenarioId = "schema-non-strict";

    /// <summary>
    ///     Scenariusz jawnego wskazania narzędzia w postaci tekstowej.
    /// </summary>
    public const string ToolChoiceTextScenarioId = "tool-choice-text";

    /// <summary>
    ///     Scenariusz jawnego wskazania narzędzia w postaci obiektu.
    /// </summary>
    public const string ToolChoiceObjectScenarioId = "tool-choice-object";

    /// <summary>
    ///     Scenariusz narzędzia z wymaganymi argumentami.
    /// </summary>
    public const string ToolRequiredArgumentsScenarioId = "tool-required-arguments";

    /// <summary>
    ///     Scenariusz narzędzia z argumentem typu obiekt.
    /// </summary>
    public const string ToolObjectArgumentsScenarioId = "tool-object-arguments";

    /// <summary>
    ///     Scenariusz, w którym wynik narzędzia wraca do rozmowy.
    /// </summary>
    public const string ToolResultInConversationScenarioId = "tool-result-in-conversation";

    /// <summary>
    ///     Scenariusz łączący odpowiedź strukturalną z wywołaniem narzędzia.
    /// </summary>
    public const string StructuredResponseWithToolScenarioId = "structured-response-with-tool";

    /// <summary>
    ///     Scenariusz świadomego odrzucenia żądania przez hosta.
    /// </summary>
    public const string HostRejectsRequestScenarioId = "host-rejects-request";

    /// <summary>
    ///     Nazwa modelu, którego host nie udostępnia. Używana do wywołania świadomego
    ///     odrzucenia żądania przez hosta.
    /// </summary>
    public const string MissingModelName = "__missing_model_for_rejection__";

    /// <summary>
    ///     Narzędzie z wymaganymi argumentami.
    /// </summary>
    public static ToolSpec RequiredArgumentsTool { get; } = new(
        new ToolName("get_weather"),
        "Zwraca pogodę w mieście.",
        new LlmToolParameters
        {
            Properties = new Dictionary<string, LlmToolParameterProperty>
            {
                ["location"] = new()
                {
                    Type        = LlmToolParameterType.String,
                    Description = "Miasto"
                }
            },
            Required = ["location"]
        });

    /// <summary>
    ///     Narzędzie z argumentem typu obiekt.
    /// </summary>
    public static ToolSpec ObjectArgumentsTool { get; } = new(
        new ToolName("get_forecast"),
        "Zwraca prognozę dla zakresu współrzędnych.",
        new JSchema(new JObject
        {
            ["type"] = "object",
            ["properties"] = new JObject
            {
                ["area"] = new JObject
                {
                    ["type"] = "object",
                    ["properties"] = new JObject
                    {
                        ["min_latitude"] = new JObject { ["type"] = "number" },
                        ["max_latitude"] = new JObject { ["type"] = "number" }
                    }
                }
            },
            ["required"] = new JArray("area")
        }));

    /// <summary>
    ///     Zwraca scenariusze zaawansowane wykonywane wobec hosta o podanym rodzaju.
    /// </summary>
    /// <param name="hostKind">Rodzaj hosta.</param>
    public static IReadOnlyList<IntegrationScenario> For(LlmHostKind hostKind)
    {
        return
        [
            CreateSchemaWithReferencesScenario(hostKind),
            CreateSchemaWithoutReferencesScenario(hostKind),
            CreateSchemaStrictScenario(hostKind),
            CreateSchemaNonStrictScenario(hostKind),
            CreateToolChoiceTextScenario(hostKind),
            CreateToolChoiceObjectScenario(hostKind),
            CreateToolRequiredArgumentsScenario(hostKind),
            CreateToolObjectArgumentsScenario(hostKind),
            CreateToolResultInConversationScenario(hostKind),
            CreateStructuredResponseWithToolScenario(hostKind),
            CreateHostRejectsRequestScenario(hostKind)
        ];
    }

    private static IntegrationScenario CreateSchemaWithReferencesScenario(LlmHostKind hostKind)
    {
        return new IntegrationScenario(
            new LlmScenarioId(SchemaWithReferencesScenarioId),
            "Host zwraca odpowiedź strukturalną zgodną ze schematem zawierającym referencje $ref.",
            hostKind,
            IntegrationExpectation.StructuredResponse,
            (profile, model) => CreateStructuredConversation(profile, model, true, true),
            LlmHostCapabilities.StructuredResponse,
            requiresSchemaReferences: true);
    }

    private static IntegrationScenario CreateSchemaWithoutReferencesScenario(LlmHostKind hostKind)
    {
        return new IntegrationScenario(
            new LlmScenarioId(SchemaWithoutReferencesScenarioId),
            "Host zwraca odpowiedź strukturalną zgodną ze schematem bez referencji $ref.",
            hostKind,
            IntegrationExpectation.StructuredResponse,
            (profile, model) => CreateStructuredConversation(profile, model, false, true),
            LlmHostCapabilities.StructuredResponse,
            requiresSchemaReferences: false);
    }

    private static IntegrationScenario CreateSchemaStrictScenario(LlmHostKind hostKind)
    {
        return new IntegrationScenario(
            new LlmScenarioId(SchemaStrictScenarioId),
            "Host wymusza ścisłe dopasowanie odpowiedzi do schematu.",
            hostKind,
            IntegrationExpectation.StructuredResponse,
            (profile, model) => CreateStructuredConversation(profile, model, false, true),
            LlmHostCapabilities.StructuredResponse);
    }

    private static IntegrationScenario CreateSchemaNonStrictScenario(LlmHostKind hostKind)
    {
        return new IntegrationScenario(
            new LlmScenarioId(SchemaNonStrictScenarioId),
            "Host zwraca odpowiedź strukturalną bez wymuszania ścisłego dopasowania.",
            hostKind,
            IntegrationExpectation.StructuredResponse,
            (profile, model) => CreateStructuredConversation(profile, model, false, false),
            LlmHostCapabilities.StructuredResponse);
    }

    private static IntegrationScenario CreateToolChoiceTextScenario(LlmHostKind hostKind)
    {
        var tools = new[] { IntegrationScenarioCatalog.DateTool };
        return new IntegrationScenario(
            new LlmScenarioId(ToolChoiceTextScenarioId),
            "Host przyjmuje jawne wskazanie narzędzia w postaci tekstowej.",
            hostKind,
            IntegrationExpectation.ToolCall,
            (_, model) => CreateToolConversation(model, tools, ToolChoice.Auto),
            LlmHostCapabilities.Tools | LlmHostCapabilities.ToolChoice,
            tools: tools);
    }

    private static IntegrationScenario CreateToolChoiceObjectScenario(LlmHostKind hostKind)
    {
        var tools = new[] { IntegrationScenarioCatalog.DateTool };
        var toolName = IntegrationScenarioCatalog.DateTool.Name;
        var selection = ToolChoiceSelection.Function(toolName);
        return new IntegrationScenario(
            new LlmScenarioId(ToolChoiceObjectScenarioId),
            "Host przyjmuje jawne wskazanie narzędzia w postaci obiektu.",
            hostKind,
            IntegrationExpectation.ToolCall,
            (_, model) => CreateToolConversation(model, tools, ToolChoice.Empty, selection),
            LlmHostCapabilities.Tools | LlmHostCapabilities.ToolChoice,
            tools: tools);
    }

    private static IntegrationScenario CreateToolRequiredArgumentsScenario(LlmHostKind hostKind)
    {
        var tools = new[] { RequiredArgumentsTool };
        return new IntegrationScenario(
            new LlmScenarioId(ToolRequiredArgumentsScenarioId),
            "Model wywołuje narzędzie z wymaganymi argumentami.",
            hostKind,
            IntegrationExpectation.ToolCall,
            (_, model) => CreateToolConversation(model, tools, ToolChoice.Auto),
            LlmHostCapabilities.Tools,
            tools: tools);
    }

    private static IntegrationScenario CreateToolObjectArgumentsScenario(LlmHostKind hostKind)
    {
        var tools = new[] { ObjectArgumentsTool };
        return new IntegrationScenario(
            new LlmScenarioId(ToolObjectArgumentsScenarioId),
            "Model wywołuje narzędzie z argumentem typu obiekt.",
            hostKind,
            IntegrationExpectation.ToolCall,
            (_, model) => CreateToolConversation(model, tools, ToolChoice.Auto),
            LlmHostCapabilities.Tools,
            tools: tools);
    }

    private static IntegrationScenario CreateToolResultInConversationScenario(LlmHostKind hostKind)
    {
        var tools = new[] { IntegrationScenarioCatalog.DateTool };
        return new IntegrationScenario(
            new LlmScenarioId(ToolResultInConversationScenarioId),
            "Wynik narzędzia wraca do rozmowy i model odpowiada na jego podstawie.",
            hostKind,
            IntegrationExpectation.ToolResultInConversation,
            (_, model) => CreateToolConversation(model, tools, ToolChoice.Auto),
            LlmHostCapabilities.Tools,
            tools: tools);
    }

    private static IntegrationScenario CreateStructuredResponseWithToolScenario(LlmHostKind hostKind)
    {
        var tools = new[] { IntegrationScenarioCatalog.DateTool };
        return new IntegrationScenario(
            new LlmScenarioId(StructuredResponseWithToolScenarioId),
            "Host obsługuje odpowiedź strukturalną i wywołanie narzędzia w jednym żądaniu.",
            hostKind,
            IntegrationExpectation.StructuredResponseWithTool,
            (profile, model) =>
            {
                var conversation = CreateStructuredConversation(profile, model, false, true);
                return new Conversation(conversation.Model, conversation.Messages)
                {
                    Tools          = tools,
                    ResponseFormat = conversation.ResponseFormat
                };
            },
            LlmHostCapabilities.Tools | LlmHostCapabilities.StructuredResponse,
            tools: tools);
    }

    private static IntegrationScenario CreateHostRejectsRequestScenario(LlmHostKind hostKind)
    {
        return new IntegrationScenario(
            new LlmScenarioId(HostRejectsRequestScenarioId),
            "Host świadomie odrzuca żądanie dotyczące nieistniejącego modelu.",
            hostKind,
            IntegrationExpectation.HostRejectsRequest,
            (_, model) => new Conversation(new LlmModelId(MissingModelName),
            [
                ConversationMessage.User("Cześć")
            ]),
            LlmHostCapabilities.Chat,
            model: MissingModelName);
    }

    private static Conversation CreateStructuredConversation(
        LlmHostProfile profile,
        string model,
        bool withReferences,
        bool strict)
    {
        var schema = CreateSchema(profile, withReferences);
        return new Conversation(new LlmModelId(model),
        [
            ConversationMessage.User("Podaj miasto w Polsce i liczbę jego mieszkańców.")
        ])
        {
            ResponseFormat = new ResponseFormat(schema, strict)
        };
    }

    private static Conversation CreateToolConversation(
        string model,
        ToolSpec[] tools,
        ToolChoice toolChoice,
        ToolChoiceSelection? toolSelection = null)
    {
        return new Conversation(new LlmModelId(model),
        [
            ConversationMessage.System("Użyj udostępnionego narzędzia, aby odpowiedzieć na pytanie."),
            ConversationMessage.User("Jaki jest dzisiejszy dzień?")
        ])
        {
            Tools         = tools,
            ToolChoice    = toolChoice,
            ToolSelection = toolSelection
        };
    }

    private static JSchema CreateSchema(LlmHostProfile profile, bool withReferences)
    {
        if (!withReferences)
        {
            var builder = SimpleJsonSchemaBuilder.Create<City>();
            return builder.Build(profile.SchemaFeatures);
        }

        var builderWithReferences = SimpleJsonSchemaBuilder.Create<CityWithRegion>();
        return builderWithReferences.Build(profile.SchemaFeatures);
    }
}
