using System;
using System.Collections.Generic;

namespace iSukces.Llm.Common.Recordings;

/// <summary>
///     Przygotowuje nagranie pozbawione sekretów. Warstwa ta jest jedynym miejscem,
///     w którym surowa wymiana z hostem zamienia się w nagranie - dzięki temu
///     żadna ścieżka zapisu nie może ominąć redakcji.
/// </summary>
public static class LlmRecordingSanitizer
{
    /// <summary>
    ///     Buduje nagranie z zarejestrowanej wymiany, usuwając z niego sekrety.
    /// </summary>
    /// <param name="capture">Zarejestrowana wymiana z hostem.</param>
    /// <param name="metadata">Metadane pozyskania nagrania.</param>
    /// <param name="options">Konfiguracja redakcji.</param>
    public static LlmRecordedExchange CreateExchange(
        LlmRecordingCapture capture,
        LlmRecordingMetadata metadata,
        LlmRecordingRedactionOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(capture);
        ArgumentNullException.ThrowIfNull(metadata);

        var effectiveOptions = options ?? LlmRecordingRedactionOptions.Default;

        var requestHeaders = LlmRecordingRedactor.Redact(
            capture.Request.Headers,
            effectiveOptions,
            out var redactedRequestHeaders);

        var responseHeaders = LlmRecordingRedactor.Redact(
            capture.ResponseHeaders,
            effectiveOptions,
            out var redactedResponseHeaders);

        var requestBody = LlmRecordingRedactor.RedactContent(capture.Request.JsonBody, effectiveOptions);

        var responseBody = effectiveOptions.RedactResponseBody
            ? LlmRecordingRedactor.RedactContent(capture.Body, effectiveOptions)
            : new LlmRedactedContent(capture.Body, []);

        var recordedRequest = LlmRecordingFactory.CreateRequest(capture.Request, requestHeaders, requestBody.Content);
        var recordedResponse = LlmRecordingFactory.CreateResponse(
            (int)capture.StatusCode,
            responseHeaders,
            responseBody.Content);

        // Klucz wymiany liczony jest z surowej treści żądania, a nie z zredagowanej,
        // bo odtwarzanie musi znaleźć nagranie po tym samym żądaniu, jakie wyszło
        // do hosta.
        var exchangeId = LlmRecordingExchangeKey.BuildExchangeId(
            recordedRequest.Method,
            recordedRequest.Path,
            capture.Request.JsonBody);

        var redaction = new LlmRecordingRedaction(
            Combine(redactedRequestHeaders, redactedResponseHeaders),
            Combine(requestBody.RedactedFields, responseBody.RedactedFields));

        return LlmRecordingFactory.CreateExchange(
            exchangeId,
            metadata,
            recordedRequest,
            recordedResponse,
            redaction);
    }

    private static List<string> Combine(IReadOnlyList<string> first, IReadOnlyList<string> second)
    {
        var result = new List<string>(first.Count + second.Count);
        result.AddRange(first);
        result.AddRange(second);
        return result;
    }
}
