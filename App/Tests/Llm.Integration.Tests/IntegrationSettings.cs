using System;
using iSukces.Llm.Common;
using iSukces.Llm.Common.Hosts;
using iSukces.Llm.Common.Recordings;

namespace Llm.Integration.Tests;

/// <summary>
///     Konfiguracja testów integracyjnych. Klasa dostarcza wyłącznie dane konfiguracyjne
///     - adres hosta, token, tryb pracy i katalog nagrań. Definicje scenariuszy oraz
///     sposób ich wykonania opisują osobne typy, dzięki czemu dodanie scenariusza
///     nie wymaga zmian w konfiguracji.
/// </summary>
public static class IntegrationSettings
{
    /// <summary>
    ///     Nazwa zmiennej środowiskowej wybierającej rodzaj hosta.
    /// </summary>
    public const string HostVariable = "LLM_TEST_HOST";

    /// <summary>
    ///     Nazwa zmiennej środowiskowej z adresem bazowym hosta.
    /// </summary>
    public const string BaseAddressVariable = "LLM_TEST_BASE_URL";

    /// <summary>
    ///     Nazwa zmiennej środowiskowej z tokenem uwierzytelniającym.
    /// </summary>
    public const string ApiKeyVariable = "LLM_TEST_API_KEY";

    /// <summary>
    ///     Liczba ponowień żądania, gdy host zwróci błąd wewnętrzny. Niektóre hosty
    ///     potrafią zakończyć się błędem przy pierwszym żądaniu po restarcie.
    /// </summary>
    public const int RetryCount = 2;

    /// <summary>
    ///     Rodzaj hosta używany w testach. Domyślnie Ollama (natywny protokół).
    /// </summary>
    public static LlmHostKind HostKind => ParseHostKind(EnvironmentOverride.GetEnvironmentVariable(HostVariable));

    /// <summary>
    ///     Konfiguracja trybu pracy testów integracyjnych.
    /// </summary>
    public static IntegrationRunOptions RunOptions { get; } = IntegrationRunOptions.FromEnvironment();

    /// <summary>
    ///     Tryb pracy obowiązujący dla wybranego hosta.
    /// </summary>
    public static IntegrationRunMode RunMode => RunOptions.EffectiveMode(HostKind);

    /// <summary>
    ///     Konfiguracja wybranego hosta - adres bazowy i token uwierzytelniający.
    /// </summary>
    public static IntegrationHostConfiguration Host => IntegrationHostConfiguration.FromEnvironment(
        HostKind,
        BaseAddressVariable,
        ApiKeyVariable);

    /// <summary>
    ///     Tworzy kontekst wykonania scenariusza wobec wybranego hosta.
    /// </summary>
    /// <param name="scenario">Definicja scenariusza.</param>
    public static IntegrationRunContext CreateContext(IntegrationScenario scenario)
    {
        ArgumentNullException.ThrowIfNull(scenario);

        return new IntegrationRunContext(scenario, Host, RunOptions);
    }

    /// <summary>
    ///     Tworzy klienta dla wybranego hosta w trybie pracy wynikającym z konfiguracji.
    /// </summary>
    public static LlmClient CreateClient()
    {
        var profile = LlmHostProfiles.Get(HostKind);
        var protocol = LlmHostFactory.CreateProtocol(profile);

        var options = LlmClientOptions.ForAddress(Host.BaseAddress);
        options.Timeout = TimeSpan.FromMinutes(5);

        var apiKey = Host.ApiKey;
        if (!string.IsNullOrWhiteSpace(apiKey))
            options.ApiKey = apiKey;

        var transport = CreateTransport(IntegrationRunOptions.DefaultScenarioId);
        return new LlmClient(options, protocol, transport, ownsTransport: true);
    }

    /// <summary>
    ///     Tworzy warstwę transportu właściwą dla bieżącego trybu pracy.
    /// </summary>
    /// <param name="scenarioId">Identyfikator scenariusza wyznaczający katalog nagrań.</param>
    public static ILlmTransport CreateTransport(string scenarioId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(scenarioId);

        var mode = RunMode;
        if (mode == IntegrationRunMode.Live)
            return new HttpLlmTransport(CreateHttpClient(), ownsHttpClient: true);

        var store = new LlmRecordingStore(RunOptions.RecordingsRoot);

        if (mode == IntegrationRunMode.Replay)
            return new ReplayLlmTransport(store, HostKind, scenarioId);

        var redactionOptions = LlmRecordingRedactionProfiles.Get(HostKind);
        var inner = new HttpLlmTransport(CreateHttpClient(), ownsHttpClient: true);
        var resolver = IntegrationModelAliasResolver.Create(RunOptions.RecordingsRoot, HostKind);
        var alias = CreateModelAlias();
        return new RecordingLlmTransport(inner, store, HostKind, scenarioId, redactionOptions, alias, resolver);
    }

    /// <summary>
    ///     Tworzy alias modelu wskazany w konfiguracji przebiegu, <c>null</c> oznacza brak aliasu.
    /// </summary>
    public static LlmModelAlias? CreateModelAlias()
    {
        var configured = RunOptions.ModelAlias;
        if (string.IsNullOrWhiteSpace(configured))
            return null;

        return new LlmModelAlias(configured);
    }

    private static HttpClient CreateHttpClient()
    {
        return new HttpClient
        {
            BaseAddress = new Uri(Host.BaseAddress, UriKind.Absolute),
            // Limit czasu obsługuje transport (pozwala odróżnić timeout od anulowania
            // przez użytkownika), więc wewnętrzny limit klienta HTTP zostaje wyłączony.
            Timeout = Timeout.InfiniteTimeSpan
        };
    }

    private static LlmHostKind ParseHostKind(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return LlmHostKind.Ollama;

        if (Enum.TryParse<LlmHostKind>(value, true, out var kind))
            return kind;

        throw new InvalidOperationException($"Nieznany rodzaj hosta: {value}");
    }
}
