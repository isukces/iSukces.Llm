using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using iSukces.Llm.Common;
using iSukces.Llm.Common.Hosts;
using iSukces.Llm.Common.Recordings;

namespace Llm.Integration.Tests;

/// <summary>
///     Warstwa transportu odświeżająca nagrania. Odpowiedź hosta jest zapisywana
///     w miejscu dotychczasowego nagrania, dzięki czemu odświeżenie jednego hosta
///     nie tworzy nowego poddrzewa i nie narusza nagrań pozostałych hostów.
/// </summary>
public sealed class RefreshingLlmTransport : ILlmTransport, IDisposable
{
    private readonly ILlmTransport _inner;
    private readonly LlmRecordingStore _store;
    private readonly LlmRecordingRefreshFilter _filter;
    private readonly LlmRecordingRefreshMode _mode;
    private readonly LlmHostKind _hostKind;
    private readonly string _scenarioId;
    private readonly LlmRecordingRedactionOptions _redactionOptions;
    private readonly LlmModelAlias? _modelAlias;
    private readonly IntegrationModelAliasResolver? _aliasResolver;

    /// <summary>
    ///     Tworzy warstwę odświeżającą.
    /// </summary>
    /// <param name="inner">Warstwa wykonująca realne żądanie.</param>
    /// <param name="store">Magazyn nagrań.</param>
    /// <param name="filter">Filtr wyznaczający nagrania objęte odświeżeniem.</param>
    /// <param name="mode">Sposób odświeżania.</param>
    /// <param name="hostKind">Rodzaj hosta.</param>
    /// <param name="scenarioId">Identyfikator scenariusza.</param>
    public RefreshingLlmTransport(
        ILlmTransport inner,
        LlmRecordingStore store,
        LlmRecordingRefreshFilter filter,
        LlmRecordingRefreshMode mode,
        LlmHostKind hostKind,
        string scenarioId,
        LlmRecordingRedactionOptions? redactionOptions = null,
        LlmModelAlias? modelAlias = null,
        IntegrationModelAliasResolver? aliasResolver = null)
    {
        ArgumentNullException.ThrowIfNull(inner);
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(filter);
        ArgumentException.ThrowIfNullOrWhiteSpace(scenarioId);

        _inner           = inner;
        _store           = store;
        _filter          = filter;
        _mode            = mode;
        _hostKind        = hostKind;
        _scenarioId      = scenarioId;
        _redactionOptions = redactionOptions ?? LlmRecordingRedactionOptions.Default;
        _modelAlias      = modelAlias;
        _aliasResolver   = aliasResolver;
    }

    /// <inheritdoc />
    public async Task<LlmTransportResponse> SendAsync(LlmTransportRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var response = await _inner.SendAsync(request, cancellationToken).ConfigureAwait(false);

        var statusCode = response.StatusCode;
        var headers = response.Headers;
        var body = await response.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        response.Dispose();

        Save(request, statusCode, headers, body);

        var content = new MemoryStream(Encoding.UTF8.GetBytes(body));
        return new LlmTransportResponse(statusCode, headers, content);
    }

    private void Save(
        LlmTransportRequest request,
        HttpStatusCode statusCode,
        IReadOnlyDictionary<string, string> responseHeaders,
        string body)
    {
        var metadata = IntegrationRecordingMetadataFactory.Create(
            _hostKind,
            _scenarioId,
            request.JsonBody,
            DateTimeOffset.UtcNow,
            ResolveAlias(request.JsonBody));

        // Nagranie spoza filtra nie należy do odświeżania - nie zapisujemy go wcale.
        if (!_filter.Matches(metadata))
            return;

        var capture = new LlmRecordingCapture(request, statusCode, responseHeaders, body);
        var exchange = LlmRecordingSanitizer.CreateExchange(capture, metadata, _redactionOptions);
        var exchangeId = exchange.ExchangeId;

        var existing = _store.FindByExchangeId(_filter, exchangeId);
        if (existing is null)
        {
            _store.Save(exchange);
            return;
        }

        // Tryb "tylko brakujące" nie nadpisuje nagrań, które już istnieją.
        if (_mode == LlmRecordingRefreshMode.MissingOnly)
            return;

        _store.SaveTo(existing.RelativePath, exchange);
    }

    private LlmModelAlias? ResolveAlias(string? requestBody)
    {
        if (_modelAlias is not null)
            return _modelAlias;

        if (_aliasResolver is null)
            return null;

        var model = IntegrationRecordingMetadataFactory.ExtractModel(requestBody);
        return _aliasResolver.FindAliasForModel(model);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_inner is IDisposable disposable)
            disposable.Dispose();
    }
}
