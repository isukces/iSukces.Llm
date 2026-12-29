using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using iSukces.Llm.Common;
using iSukces.Llm.Common.Hosts;
using iSukces.Llm.Common.Recordings;

namespace Llm.Integration.Tests;

/// <summary>
///     Odświeża nagrania dla wybranych hostów. Odświeżenie dotyczy wyłącznie
///     nagrań wskazanych filtrem, więc odświeżenie Ollamy nie dotyka nagrań
///     LM Studio ani dostawców chmurowych.
/// </summary>
public sealed class IntegrationRecordingRefresher
{
    private readonly LlmRecordingStore _store;
    private readonly IntegrationRunOptions _options;

    /// <summary>
    ///     Tworzy odświeżanie nagrań.
    /// </summary>
    /// <param name="store">Magazyn nagrań.</param>
    /// <param name="options">Konfiguracja trybu pracy.</param>
    public IntegrationRecordingRefresher(LlmRecordingStore store, IntegrationRunOptions options)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(options);

        _store   = store;
        _options = options;
    }

    /// <summary>
    ///     Odświeża nagrania wskazanego hosta.
    /// </summary>
    /// <param name="hostKind">Rodzaj hosta.</param>
    /// <param name="filter">Filtr wyznaczający nagrania objęte odświeżeniem.</param>
    /// <param name="mode">Sposób odświeżania.</param>
    /// <param name="cancellationToken">Token anulowania.</param>
    /// <returns>Wynik odświeżenia.</returns>
    public async Task<IntegrationRefreshResult> RefreshAsync(
        LlmHostKind hostKind,
        LlmRecordingRefreshFilter filter,
        LlmRecordingRefreshMode mode,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(filter);

        var refreshed = new List<string>();
        var failures = new List<IntegrationRefreshFailure>();
        var scenarios = IntegrationScenarioCatalog.For(hostKind);

        foreach (var scenario in scenarios)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (!_options.IsScenarioEnabled(scenario.Id.Value))
                continue;

            if (mode == LlmRecordingRefreshMode.MissingOnly && HasRecording(_store, hostKind, scenario))
                continue;

            var scenarioFilter = CreateScenarioFilter(filter, hostKind, scenario);
            var failure = await RefreshScenarioAsync(hostKind, scenario, scenarioFilter, mode, cancellationToken)
                .ConfigureAwait(false);

            if (failure is null)
            {
                refreshed.Add(scenario.Id.Value);
                continue;
            }

            failures.Add(failure);
        }

        return new IntegrationRefreshResult(refreshed, failures);
    }

    private static LlmRecordingRefreshFilter CreateScenarioFilter(
        LlmRecordingRefreshFilter filter,
        LlmHostKind hostKind,
        IntegrationScenario scenario)
    {
        // Rodzaj hosta jest zawsze zawężony do hosta odświeżanego, żeby odświeżenie
        // jednego hosta nie mogło objąć nagrań innego hosta.
        return new LlmRecordingRefreshFilter(
            hostKind,
            filter.ProtocolVariant,
            scenario.Id,
            filter.Model);
    }

    private async Task<IntegrationRefreshFailure?> RefreshScenarioAsync(
        LlmHostKind hostKind,
        IntegrationScenario scenario,
        LlmRecordingRefreshFilter filter,
        LlmRecordingRefreshMode mode,
        CancellationToken cancellationToken)
    {
        var host = IntegrationHostConfiguration.FromEnvironment(
            hostKind,
            IntegrationSettings.BaseAddressVariable,
            IntegrationSettings.ApiKeyVariable);

        var httpClient = CreateHttpClient(host);
        var inner = new HttpLlmTransport(httpClient, ownsHttpClient: true);
        var redactionOptions = LlmRecordingRedactionProfiles.Get(hostKind);
        var resolver = IntegrationModelAliasResolver.Create(_options.RecordingsRoot, hostKind);
        var alias = CreateModelAlias();
        var transport = new RefreshingLlmTransport(
            inner,
            _store,
            filter,
            mode,
            hostKind,
            scenario.Id.Value,
            redactionOptions,
            alias,
            resolver);

        var context = new IntegrationRunContext(scenario, host, _options, transport);
        try
        {
            await IntegrationScenarioRunner.RunAsync(context, scenario).ConfigureAwait(false);
            await RefreshAliasMappingAsync(host, alias, cancellationToken).ConfigureAwait(false);
            return null;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // Jeden niesprawny scenariusz nie może przerwać odświeżania pozostałych.
            return new IntegrationRefreshFailure(scenario.Id.Value, exception.Message);
        }
        finally
        {
            transport.Dispose();
        }
    }

    private LlmModelAlias? CreateModelAlias()
    {
        var configured = _options.ModelAlias;
        if (string.IsNullOrWhiteSpace(configured))
            return null;

        return new LlmModelAlias(configured);
    }

    /// <summary>
    ///     Odświeża mapowanie aliasu wobec aktualnego katalogu modeli hosta. Alias
    ///     wskazuje model logiczny, a mapowanie wskazuje konkretny model - dzięki temu
    ///     zniknięcie modelu u dostawcy naprawia odświeżenie mapowania dla tego hosta.
    /// </summary>
    private async Task RefreshAliasMappingAsync(
        IntegrationHostConfiguration host,
        LlmModelAlias? alias,
        CancellationToken cancellationToken)
    {
        if (alias is null)
            return;

        using var httpClient = CreateHttpClient(host);
        using var client = new HttpLlmTransport(httpClient, ownsHttpClient: false);
        var profile = LlmHostProfiles.Get(host.Kind);
        var protocol = LlmHostFactory.CreateProtocol(profile);

        var options = LlmClientOptions.ForAddress(host.BaseAddress);
        if (!string.IsNullOrWhiteSpace(host.ApiKey))
            options.ApiKey = host.ApiKey;

        using var llmClient = new LlmClient(options, protocol, client, ownsTransport: false);
        var models = await llmClient.GetModelsAsync(cancellationToken).ConfigureAwait(false);
        var names = models.Select(x => x.Id).ToArray();

        var resolver = IntegrationModelAliasResolver.Create(_options.RecordingsRoot, host.Kind);
        resolver.Resolve(alias.Value, names);
    }

    private static bool HasRecording(LlmRecordingStore store, LlmHostKind hostKind, IntegrationScenario scenario)
    {
        var hostPrefix = LlmRecordingPathBuilder.ToSnakeCase(hostKind.ToString());
        var scenarioSegment = "/" + scenario.Id.Value + "/";

        var paths = store.ListRelativePaths(hostPrefix);
        return paths.Any(path => path.Contains(scenarioSegment, StringComparison.Ordinal));
    }

    private static HttpClient CreateHttpClient(IntegrationHostConfiguration host)
    {
        return new HttpClient
        {
            BaseAddress = new Uri(host.BaseAddress, UriKind.Absolute),
            // Limit czasu obsługuje transport (pozwala odróżnić timeout od anulowania
            // przez użytkownika), więc wewnętrzny limit klienta HTTP zostaje wyłączony.
            Timeout = Timeout.InfiniteTimeSpan
        };
    }
}
