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

    /// <summary>
    ///     Tworzy warstwę nagrywającą.
    /// </summary>
    /// <param name="inner">Warstwa wykonująca realne żądanie.</param>
    /// <param name="store">Magazyn nagrań.</param>
    /// <param name="hostKind">Rodzaj hosta.</param>
    /// <param name="scenarioId">Identyfikator scenariusza.</param>
    public RecordingLlmTransport(
        ILlmTransport inner,
        LlmRecordingStore store,
        LlmHostKind hostKind,
        string scenarioId)
    {
        ArgumentNullException.ThrowIfNull(inner);
        ArgumentNullException.ThrowIfNull(store);
        ArgumentException.ThrowIfNullOrWhiteSpace(scenarioId);

        _inner      = inner;
        _store      = store;
        _hostKind   = hostKind;
        _scenarioId = scenarioId;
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
        var requestHeaders = LlmRecordingRedactor.Redact(request.Headers, out _);
        var redactedResponseHeaders = LlmRecordingRedactor.Redact(responseHeaders, out _);

        var recordedRequest = LlmRecordingFactory.CreateRequest(request, requestHeaders);
        var recordedResponse = LlmRecordingFactory.CreateResponse(
            (int)statusCode,
            redactedResponseHeaders,
            body);

        var metadata = IntegrationRecordingMetadataFactory.Create(
            _hostKind,
            _scenarioId,
            request.JsonBody,
            DateTimeOffset.UtcNow);

        var exchangeId = LlmRecordingExchangeKey.BuildExchangeId(
            recordedRequest.Method,
            recordedRequest.Path,
            recordedRequest.Body);

        var exchange = LlmRecordingFactory.CreateExchange(
            exchangeId,
            metadata,
            recordedRequest,
            recordedResponse);

        _store.Save(exchange);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_inner is IDisposable disposable)
            disposable.Dispose();
    }
}
