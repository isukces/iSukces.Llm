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
///     Warstwa transportu nagrywająca odpowiedzi hosta do magazynu nagrań. Żądanie
///     jest wykonywane przez warstwę właściwą, a odpowiedź trafia do magazynu
///     w postaci zredagowanej - bez sekretów.
/// </summary>
public sealed class RecordingLlmTransport : ILlmTransport, IDisposable
{
    private readonly ILlmTransport _inner;
    private readonly LlmRecordingStore _store;
    private readonly LlmHostKind _hostKind;
    private readonly string _scenarioId;
    private readonly LlmRecordingRedactionOptions _redactionOptions;
    private readonly LlmModelAlias? _modelAlias;
    private readonly IntegrationModelAliasResolver? _aliasResolver;

    /// <summary>
    ///     Tworzy warstwę nagrywającą.
    /// </summary>
    /// <param name="inner">Warstwa wykonująca realne żądanie.</param>
    /// <param name="store">Magazyn nagrań.</param>
    /// <param name="hostKind">Rodzaj hosta.</param>
    /// <param name="scenarioId">Identyfikator scenariusza.</param>
    /// <param name="redactionOptions">Konfiguracja redakcji sekretów.</param>
    /// <param name="modelAlias">Alias modelu zapisywany w metadanych nagrania.</param>
    /// <param name="aliasResolver">Resolver aliasów służący do rozpoznania aliasu po nazwie modelu.</param>
    public RecordingLlmTransport(
        ILlmTransport inner,
        LlmRecordingStore store,
        LlmHostKind hostKind,
        string scenarioId,
        LlmRecordingRedactionOptions? redactionOptions = null,
        LlmModelAlias? modelAlias = null,
        IntegrationModelAliasResolver? aliasResolver = null)
    {
        ArgumentNullException.ThrowIfNull(inner);
        ArgumentNullException.ThrowIfNull(store);
        ArgumentException.ThrowIfNullOrWhiteSpace(scenarioId);

        _inner           = inner;
        _store           = store;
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
        var capture = new LlmRecordingCapture(request, statusCode, responseHeaders, body);

        var metadata = IntegrationRecordingMetadataFactory.Create(
            _hostKind,
            _scenarioId,
            request.JsonBody,
            DateTimeOffset.UtcNow,
            ResolveAlias(request.JsonBody));

        var exchange = LlmRecordingSanitizer.CreateExchange(capture, metadata, _redactionOptions);

        _store.Save(exchange);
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
