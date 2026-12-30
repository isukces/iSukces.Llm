using iSukces.Llm.Common;
using iSukces.Llm.Common.Domain;
using iSukces.Llm.Common.Hosts;
using iSukces.Llm.Common.Schema;

namespace Llm.Integration.Tests;

/// <summary>
///     Definicja scenariusza testu integracyjnego. Scenariusz jest samodzielną
///     jednostką - opisuje hosta, wariant protokołu, model oraz oczekiwanie, a test
///     jest nad scenariuszem parametryzowany. Dzięki temu pomijanie testu i wybór
///     trybu pracy wynikają z trybu pracy, a nie z osobnych wywołań w każdym teście.
/// </summary>
public sealed class IntegrationScenario
{
    /// <summary>
    ///     Tworzy definicję scenariusza.
    /// </summary>
    /// <param name="id">Identyfikator scenariusza - wyznacza katalog nagrań.</param>
    /// <param name="description">Opis scenariusza pokazywany w raporcie pominięcia.</param>
    /// <param name="hostKind">Rodzaj hosta, wobec którego scenariusz jest wykonywany.</param>
    /// <param name="expectation">Oczekiwanie scenariusza.</param>
    /// <param name="conversationFactory">Fabryka rozmowy dla profilu hosta i modelu.</param>
    /// <param name="requiredCapabilities">Możliwości hosta wymagane przez scenariusz.</param>
    /// <param name="model">Model używany w scenariuszu, <c>null</c> oznacza model z konfiguracji.</param>
    /// <param name="tools">Narzędzia udostępniane modelowi w scenariuszu.</param>
    /// <param name="toolResult">Wynik zwracany przez narzędzia scenariusza.</param>
    /// <param name="requiresSchemaReferences">
    ///     Wymaganie wobec referencji <c>$ref</c> w schemacie odpowiedzi strukturalnej.
    ///     <c>null</c> oznacza, że scenariusz nie zależy od obsługi referencji.
    /// </param>
    public IntegrationScenario(
        LlmScenarioId id,
        string description,
        LlmHostKind hostKind,
        IntegrationExpectation expectation,
        Func<LlmHostProfile, string, Conversation> conversationFactory,
        LlmHostCapabilities requiredCapabilities = LlmHostCapabilities.None,
        string? model = null,
        ToolSpec[]? tools = null,
        ToolResultValue toolResult = default,
        bool? requiresSchemaReferences = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(description);
        ArgumentNullException.ThrowIfNull(conversationFactory);

        Id                      = id;
        Description             = description;
        HostKind                = hostKind;
        Expectation             = expectation;
        ConversationFactory     = conversationFactory;
        RequiredCapabilities    = requiredCapabilities;
        Model                   = model;
        Tools                   = tools ?? [];
        ToolResult              = toolResult;
        RequiresSchemaReferences = requiresSchemaReferences;
    }

    /// <summary>
    ///     Identyfikator scenariusza. Wyznacza katalog nagrań w magazynie.
    /// </summary>
    public LlmScenarioId Id { get; }

    /// <summary>
    ///     Opis scenariusza - używany w komunikacie o pominięciu testu.
    /// </summary>
    public string Description { get; }

    /// <summary>
    ///     Rodzaj hosta, wobec którego scenariusz jest wykonywany.
    /// </summary>
    public LlmHostKind HostKind { get; }

    /// <summary>
    ///     Wariant protokołu używany w scenariuszu. Wynika z rodzaju hosta.
    /// </summary>
    public LlmProtocolVariant ProtocolVariant => HostKind.FromHostKind();

    /// <summary>
    ///     Oczekiwanie scenariusza.
    /// </summary>
    public IntegrationExpectation Expectation { get; }

    /// <summary>
    ///     Możliwości hosta wymagane przez scenariusz. Brak wymagań oznacza, że
    ///     scenariusz może zostać wykonany przez każdy host.
    /// </summary>
    public LlmHostCapabilities RequiredCapabilities { get; }

    /// <summary>
    ///     Model używany w scenariuszu, <c>null</c> oznacza model z konfiguracji przebiegu.
    /// </summary>
    public string? Model { get; }

    /// <summary>
    ///     Narzędzia udostępniane modelowi w scenariuszu.
    /// </summary>
    public ToolSpec[] Tools { get; }

    /// <summary>
    ///     Wynik zwracany przez narzędzia scenariusza. Scenariusze, które nie używają
    ///     narzędzi, nie korzystają z tej wartości.
    /// </summary>
    public ToolResultValue ToolResult { get; }

    /// <summary>
    ///     Wymaganie wobec referencji <c>$ref</c> w schemacie odpowiedzi strukturalnej.
    ///     <c>null</c> oznacza, że scenariusz nie zależy od obsługi referencji.
    /// </summary>
    public bool? RequiresSchemaReferences { get; }

    /// <summary>
    ///     Fabryka rozmowy wykonywanej w scenariuszu. Profil hosta i model są
    ///     przekazywane z konfiguracji, więc scenariusz nie musi znać nazwy modelu
    ///     ani właściwości konkretnego hosta.
    /// </summary>
    public Func<LlmHostProfile, string, Conversation> ConversationFactory { get; }

    /// <summary>
    ///     Buduje rozmowę scenariusza dla podanego profilu hosta i modelu.
    /// </summary>
    /// <param name="profile">Profil hosta.</param>
    /// <param name="model">Nazwa modelu.</param>
    public Conversation CreateConversation(LlmHostProfile profile, string model)
    {
        ArgumentNullException.ThrowIfNull(profile);
        ArgumentException.ThrowIfNullOrWhiteSpace(model);
        return ConversationFactory(profile, model);
    }

    public override string ToString()
    {
        return $"{HostKind} {Model} {Description}";
    }
}
