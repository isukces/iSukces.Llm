using System;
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
///     Warstwa transportu odtwarzająca odpowiedzi z magazynu nagrań. Żądanie nie jest
///     wykonywane - klient przechodzi tą samą ścieżką serializacji i deserializacji
///     co w trybie realnym, więc test weryfikuje dokładnie tę logikę, którą zna produkcja.
/// </summary>
public sealed class ReplayLlmTransport : ILlmTransport
{
    private readonly LlmRecordingStore _store;
    private readonly LlmHostKind _hostKind;
    private readonly string _scenarioId;

    /// <summary>
    ///     Tworzy warstwę odtwarzającą.
    /// </summary>
    /// <param name="store">Magazyn nagrań.</param>
    /// <param name="hostKind">Rodzaj hosta.</param>
    /// <param name="scenarioId">Identyfikator scenariusza.</param>
    public ReplayLlmTransport(LlmRecordingStore store, LlmHostKind hostKind, string scenarioId)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentException.ThrowIfNullOrWhiteSpace(scenarioId);

        _store      = store;
        _hostKind   = hostKind;
        _scenarioId = scenarioId;
    }

    /// <inheritdoc />
    public Task<LlmTransportResponse> SendAsync(LlmTransportRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var exchange = FindExchange(request);
        if (exchange is null)
            throw new LlmTransportException(
                $"Brak nagrania dla żądania {request.Method.Method} {request.Uri.PathAndQuery} " +
                $"w scenariuszu '{_scenarioId}' dla hosta {_hostKind}.");

        var body = exchange.Response.Body ?? string.Empty;
        var content = new MemoryStream(Encoding.UTF8.GetBytes(body));
        var response = new LlmTransportResponse(
            (HttpStatusCode)exchange.Response.StatusCode,
            exchange.Response.Headers,
            content);

        return Task.FromResult(response);
    }

    private LlmRecordedExchange? FindExchange(LlmTransportRequest request)
    {
        var path = request.Uri.IsAbsoluteUri
            ? request.Uri.PathAndQuery
            : request.Uri.OriginalString;

        var exchangeId = LlmRecordingExchangeKey.BuildExchangeId(
            request.Method.Method,
            path,
            request.JsonBody);

        var fileName = LlmRecordingPathBuilder.BuildFileName(exchangeId);
        var hostKindName = _hostKind.ToString();
        var prefix = LlmRecordingPathBuilder.ToSnakeCase(hostKindName);

        var candidates = _store.ListRelativePaths(prefix);
        foreach (var candidate in candidates)
        {
            if (!candidate.EndsWith("/" + fileName, StringComparison.Ordinal))
                continue;

            if (!candidate.Contains("/" + _scenarioId + "/", StringComparison.Ordinal))
                continue;

            return _store.Load(candidate);
        }

        return null;
    }
}
