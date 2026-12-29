using System;
using System.Collections.Generic;

namespace iSukces.Llm.Common.Recordings;

/// <summary>
///     Buduje nagranie z warstwy transportu. Nagranie powstaje z rzeczywistej
///     wymiany z hostem, więc adres żądania jest rozbijany na metodę i ścieżkę,
///     a nagłówki przekazywane są w postaci już zredagowanej przez warstwę nagrywania.
/// </summary>
public static class LlmRecordingFactory
{
    /// <summary>
    ///     Tworzy zapisane żądanie na podstawie żądania transportu.
    /// </summary>
    /// <param name="request">Żądanie przekazane do warstwy transportu.</param>
    /// <param name="headers">Nagłówki żądania po redakcji.</param>
    /// <param name="body">Treść żądania po redakcji; <c>null</c> oznacza użycie surowej treści.</param>
    public static LlmRecordedRequest CreateRequest(
        LlmTransportRequest request,
        IReadOnlyDictionary<string, string> headers,
        string? body = null)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(headers);

        var path = request.Uri.IsAbsoluteUri
            ? request.Uri.PathAndQuery
            : request.Uri.OriginalString;

        var method = request.Method.Method;
        var content = body ?? request.JsonBody;
        return new LlmRecordedRequest(method, path, headers, content);
    }

    /// <summary>
    ///     Tworzy zapisaną odpowiedź na podstawie odpowiedzi transportu.
    /// </summary>
    /// <param name="response">Odpowiedź zwrócona przez warstwę transportu.</param>
    /// <param name="body">Treść odpowiedzi odczytana z warstwy transportu.</param>
    public static LlmRecordedResponse CreateResponse(LlmTransportResponse response, string? body)
    {
        ArgumentNullException.ThrowIfNull(response);

        return new LlmRecordedResponse((int)response.StatusCode, response.Headers, body);
    }

    /// <summary>
    ///     Tworzy zapisaną odpowiedź na podstawie statusu HTTP i nagłówków.
    /// </summary>
    /// <param name="statusCode">Status HTTP odpowiedzi.</param>
    /// <param name="headers">Nagłówki odpowiedzi po redakcji.</param>
    /// <param name="body">Treść odpowiedzi.</param>
    public static LlmRecordedResponse CreateResponse(
        int statusCode,
        IReadOnlyDictionary<string, string> headers,
        string? body)
    {
        ArgumentNullException.ThrowIfNull(headers);

        return new LlmRecordedResponse(statusCode, headers, body);
    }

    /// <summary>
    ///     Tworzy nagranie wymiany z hostem.
    /// </summary>
    /// <param name="exchangeId">Identyfikator wymiany w obrębie scenariusza.</param>
    /// <param name="metadata">Metadane pozyskania nagrania.</param>
    /// <param name="request">Zapisane żądanie.</param>
    /// <param name="response">Zapisana odpowiedź.</param>
    /// <param name="redaction">Informacja o miejscach zredagowanych w nagraniu.</param>
    public static LlmRecordedExchange CreateExchange(
        string exchangeId,
        LlmRecordingMetadata metadata,
        LlmRecordedRequest request,
        LlmRecordedResponse response,
        LlmRecordingRedaction? redaction = null)
    {
        return new LlmRecordedExchange(exchangeId, metadata, request, response, redaction);
    }
}
