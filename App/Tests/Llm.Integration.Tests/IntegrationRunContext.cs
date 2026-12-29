using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using iSukces.Llm.Common;
using iSukces.Llm.Common.Hosts;
using iSukces.Llm.Common.Recordings;
using iSukces.Llm.Common.Schema;

namespace Llm.Integration.Tests;

/// <summary>
///     Kontekst wykonania scenariusza integracyjnego. Wiąże definicję scenariusza
///     z konfiguracją hosta i trybem pracy, dzięki czemu test nie musi samodzielnie
///     ustalać trybu, adresu hosta ani modelu.
/// </summary>
public sealed class IntegrationRunContext
{
    private readonly IntegrationRunOptions _options;
    private readonly ILlmTransport? _transportOverride;

    /// <summary>
    ///     Tworzy kontekst wykonania scenariusza.
    /// </summary>
    /// <param name="scenario">Definicja scenariusza.</param>
    /// <param name="host">Konfiguracja hosta.</param>
    /// <param name="options">Konfiguracja trybu pracy.</param>
    public IntegrationRunContext(
        IntegrationScenario scenario,
        IntegrationHostConfiguration host,
        IntegrationRunOptions options,
        ILlmTransport? transportOverride = null)
    {
        ArgumentNullException.ThrowIfNull(scenario);
        ArgumentNullException.ThrowIfNull(host);
        ArgumentNullException.ThrowIfNull(options);

        Scenario = scenario;
        Host     = host;
        _options = options;
        _transportOverride = transportOverride;
    }

    /// <summary>
    ///     Definicja scenariusza.
    /// </summary>
    public IntegrationScenario Scenario { get; }

    /// <summary>
    ///     Konfiguracja hosta.
    /// </summary>
    public IntegrationHostConfiguration Host { get; }

    /// <summary>
    ///     Tryb pracy obowiązujący dla scenariusza.
    /// </summary>
    public IntegrationRunMode Mode => _options.EffectiveMode(Host.Kind);

    /// <summary>
    ///     Profil hosta, wobec którego wykonywany jest scenariusz.
    /// </summary>
    public LlmHostProfile Profile => LlmHostProfiles.Get(Host.Kind);

    /// <summary>
    ///     Tworzy klienta dla scenariusza. Warstwa transportu zależy od trybu pracy.
    /// </summary>
    public LlmClient CreateClient()
    {
        var protocol = LlmHostFactory.CreateProtocol(Profile);

        var options = LlmClientOptions.ForAddress(Host.BaseAddress);
        options.Timeout = TimeSpan.FromMinutes(5);

        if (!string.IsNullOrWhiteSpace(Host.ApiKey))
            options.ApiKey = Host.ApiKey;

        var transport = CreateTransport();
        return new LlmClient(options, protocol, transport, ownsTransport: true);
    }

    /// <summary>
    ///     Tworzy warstwę transportu właściwą dla bieżącego trybu pracy.
    /// </summary>
    public ILlmTransport CreateTransport()
    {
        if (_transportOverride is not null)
            return _transportOverride;

        var mode = Mode;
        if (mode == IntegrationRunMode.Live)
            return new HttpLlmTransport(CreateHttpClient(), ownsHttpClient: true);

        var store = new LlmRecordingStore(_options.RecordingsRoot);
        var scenarioId = Scenario.Id.Value;

        if (mode == IntegrationRunMode.Replay)
            return new ReplayLlmTransport(store, Host.Kind, scenarioId);

        var inner = new HttpLlmTransport(CreateHttpClient(), ownsHttpClient: true);
        var resolver = IntegrationModelAliasResolver.Create(_options.RecordingsRoot, Host.Kind);
        return new RecordingLlmTransport(inner, store, Host.Kind, scenarioId, null, ModelAlias, resolver);
    }

    /// <summary>
    ///     Sprawdza, czy scenariusz może zostać wykonany. Zwraca <c>null</c>, gdy może,
    ///     a w przeciwnym razie opis przyczyny pominięcia testu.
    /// </summary>
    public async Task<string?> GetSkipReasonAsync()
    {
        if (!_options.IsScenarioEnabled(Scenario.Id.Value))
            return $"Scenariusz '{Scenario.Id.Value}' nie jest włączony w tym przebiegu.";

        var capabilities = Scenario.RequiredCapabilities;
        if (capabilities != LlmHostCapabilities.None && !Profile.Supports(capabilities))
            return $"Host {Profile.Name} nie udostępnia funkcji {capabilities}.";

        var requiresReferences = Scenario.RequiresSchemaReferences;
        if (requiresReferences is not null)
        {
            var allowsReferences = (Profile.SchemaFeatures & JSchemaFeatures.DoNotUseReferences) == 0;
            if (requiresReferences.Value && !allowsReferences)
                return $"Host {Profile.Name} nie obsługuje referencji $ref w schemacie odpowiedzi strukturalnej.";
        }

        if (Mode == IntegrationRunMode.Replay)
            return null;

        try
        {
            using var client = CreateClient();
            var models = await client.GetModelsAsync(CancellationToken.None);
            return models.Count == 0 ? "Host nie udostępnia żadnego modelu." : null;
        }
        catch (Exception exception)
        {
            return $"Host nie jest dostępny: {exception.Message}";
        }
    }

    /// <summary>
    ///     Zwraca model do testów - z konfiguracji, z aliasu, z nagrania albo pierwszego
    ///     modelu rozmawiającego udostępnianego przez hosta.
    /// </summary>
    public async Task<string> ResolveModelAsync()
    {
        var configured = Scenario.Model ?? _options.Model;
        if (!string.IsNullOrWhiteSpace(configured))
            return configured;

        var alias = ModelAlias;
        if (alias is not null)
            return await ResolveModelByAliasAsync(alias.Value).ConfigureAwait(false);

        if (Mode == IntegrationRunMode.Replay)
        {
            var recorded = FindRecordedModel();
            if (!string.IsNullOrWhiteSpace(recorded))
                return recorded;

            return IntegrationRecordingMetadataFactory.UnknownModel;
        }

        using var client = CreateClient();
        var models = await client.GetModelsAsync(CancellationToken.None);
        if (models.Count == 0)
            throw new InvalidOperationException("Host nie udostępnia żadnego modelu.");

        var chatModels = models.Where(x => x.Supports("completion")).ToArray();
        if (chatModels.Length > 0)
            return chatModels[0].Id;

        return models[0].Id;
    }

    /// <summary>
    ///     Alias modelu obowiązujący dla scenariusza, <c>null</c> oznacza brak aliasu.
    /// </summary>
    public LlmModelAlias? ModelAlias
    {
        get
        {
            var configured = _options.ModelAlias;
            if (string.IsNullOrWhiteSpace(configured))
                return null;

            return new LlmModelAlias(configured);
        }
    }

    private async Task<string> ResolveModelByAliasAsync(LlmModelAlias alias)
    {
        if (Mode == IntegrationRunMode.Replay)
        {
            var recorded = FindRecordedModel();
            if (!string.IsNullOrWhiteSpace(recorded))
                return recorded;

            return IntegrationRecordingMetadataFactory.UnknownModel;
        }

        using var client = CreateClient();
        var models = await client.GetModelsAsync(CancellationToken.None);
        var names = models.Select(x => x.Id).ToArray();

        var resolver = IntegrationModelAliasResolver.Create(_options.RecordingsRoot, Host.Kind);
        var resolved = resolver.Resolve(alias, names);
        if (resolved is not null)
            return resolved;

        throw new InvalidOperationException(
            $"Alias modelu '{alias.Value}' nie daje się rozwiązać wobec hosta {Host.Kind}. "
            + "Odśwież mapowanie aliasów dla tego hosta.");
    }

    /// <summary>
    ///     Wykonuje operację na kliencie, powtarzając ją przy błędzie wewnętrznym hosta.
    /// </summary>
    /// <param name="operation">Operacja wykonywana na kliencie.</param>
    public async Task<T> ExecuteWithRetryAsync<T>(Func<LlmClient, Task<T>> operation)
    {
        ArgumentNullException.ThrowIfNull(operation);

        for (var attempt = 0; ; attempt++)
        {
            using var client = CreateClient();

            try
            {
                return await operation(client).ConfigureAwait(false);
            }
            catch (LlmTransportException exception) when (
                attempt < IntegrationSettings.RetryCount && exception.StatusCode == HttpStatusCode.InternalServerError)
            {
                // Host nie jest gotowy - czekamy i próbujemy ponownie.
                await Task.Delay(TimeSpan.FromSeconds(2)).ConfigureAwait(false);
            }
        }
    }

    private string? FindRecordedModel()
    {
        var store = new LlmRecordingStore(_options.RecordingsRoot);
        var hostPrefix = LlmRecordingPathBuilder.ToSnakeCase(Host.Kind.ToString());
        var scenarioSegment = "/" + Scenario.Id.Value + "/";

        var paths = store.ListRelativePaths(hostPrefix);
        foreach (var path in paths)
        {
            if (!path.Contains(scenarioSegment, StringComparison.Ordinal))
                continue;

            var exchange = store.Load(path);
            return exchange.Metadata.Model.Value;
        }

        return null;
    }

    private HttpClient CreateHttpClient()
    {
        return new HttpClient
        {
            BaseAddress = new Uri(Host.BaseAddress, UriKind.Absolute),
            // Limit czasu obsługuje transport (pozwala odróżnić timeout od anulowania
            // przez użytkownika), więc wewnętrzny limit klienta HTTP zostaje wyłączony.
            Timeout = Timeout.InfiniteTimeSpan
        };
    }
}
