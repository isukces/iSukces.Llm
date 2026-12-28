using System;
using System.Net;

namespace iSukces.Llm.Common;

/// <summary>
///     Błąd transportu HTTP do hosta LLM. Zawiera informacje o statusie HTTP i - jeżeli dostępny -
///     skróconej treści odpowiedzi hosta. Nie zawiera nagłówków autoryzacyjnych.
/// </summary>
public class LlmTransportException : Exception
{
    public LlmTransportException(
        string message,
        HttpStatusCode? statusCode = null,
        string? responseBody = null,
        string? requestUri = null,
        string? method = null,
        bool isTimeout = false,
        Exception? innerException = null)
        : base(message, innerException)
    {
        StatusCode   = statusCode;
        ResponseBody = responseBody;
        RequestUri   = requestUri;
        Method       = method;
        IsTimeout    = isTimeout;
    }

    /// <summary>
    ///     Status HTTP odpowiedzi hosta. <c>null</c>, gdy odpowiedzi nie otrzymano.
    /// </summary>
    public HttpStatusCode? StatusCode { get; }

    /// <summary>
    ///     Skrócona treść odpowiedzi hosta (przydatna przy diagnozie błędów formatu).
    /// </summary>
    public string? ResponseBody { get; }

    /// <summary>
    ///     Adres żądania, do którego doszło błędu.
    /// </summary>
    public string? RequestUri { get; }

    /// <summary>
    ///     Metoda HTTP żądania.
    /// </summary>
    public string? Method { get; }

    /// <summary>
    ///     Informuje, czy przyczyną był przekroczony limit czasu oczekiwania.
    /// </summary>
    public bool IsTimeout { get; }
}
