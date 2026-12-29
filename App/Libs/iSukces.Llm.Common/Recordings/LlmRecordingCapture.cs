using System;
using System.Collections.Generic;
using System.Net;

namespace iSukces.Llm.Common.Recordings;

/// <summary>
///     Dane zarejestrowanej wymiany z hostem, gotowe do zapisania w nagraniu.
///     Obiekt powstaje w warstwie transportu po odczytaniu treści odpowiedzi,
///     a warstwa redakcji przekształca go w nagranie pozbawione sekretów.
/// </summary>
public sealed class LlmRecordingCapture
{
    /// <summary>
    ///     Tworzy dane zarejestrowanej wymiany.
    /// </summary>
    /// <param name="request">Żądanie wysłane do hosta.</param>
    /// <param name="statusCode">Status HTTP odpowiedzi.</param>
    /// <param name="responseHeaders">Nagłówki odpowiedzi.</param>
    /// <param name="body">Treść odpowiedzi.</param>
    public LlmRecordingCapture(
        LlmTransportRequest request,
        HttpStatusCode statusCode,
        IReadOnlyDictionary<string, string> responseHeaders,
        string? body)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(responseHeaders);

        Request        = request;
        StatusCode     = statusCode;
        ResponseHeaders = responseHeaders;
        Body           = body;
    }

    /// <summary>
    ///     Żądanie wysłane do hosta.
    /// </summary>
    public LlmTransportRequest Request { get; }

    /// <summary>
    ///     Status HTTP odpowiedzi.
    /// </summary>
    public HttpStatusCode StatusCode { get; }

    /// <summary>
    ///     Nagłówki odpowiedzi.
    /// </summary>
    public IReadOnlyDictionary<string, string> ResponseHeaders { get; }

    /// <summary>
    ///     Treść odpowiedzi.
    /// </summary>
    public string? Body { get; }
}
