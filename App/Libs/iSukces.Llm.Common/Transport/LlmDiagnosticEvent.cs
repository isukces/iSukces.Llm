using System;
using System.Net;

namespace iSukces.Llm.Common;

/// <summary>
///     Zdarzenie diagnostyczne opisujące pojedyncze żądanie HTTP wykonane przez transport.
///     Zdarzenie nie zawiera nagłówków autoryzacyjnych ani treści sekretów.
/// </summary>
public sealed class LlmDiagnosticEvent
{
    public LlmDiagnosticEvent(
        string method,
        string requestUri,
        HttpStatusCode? statusCode,
        TimeSpan duration,
        bool isSuccess,
        string? errorMessage = null)
    {
        Method      = method;
        RequestUri  = requestUri;
        StatusCode  = statusCode;
        Duration    = duration;
        IsSuccess   = isSuccess;
        ErrorMessage = errorMessage;
    }

    /// <summary>
    ///     Metoda HTTP żądania.
    /// </summary>
    public string Method { get; }

    /// <summary>
    ///     Pełny adres żądania.
    /// </summary>
    public string RequestUri { get; }

    /// <summary>
    ///     Status HTTP odpowiedzi, <c>null</c> gdy odpowiedzi nie otrzymano.
    /// </summary>
    public HttpStatusCode? StatusCode { get; }

    /// <summary>
    ///     Czas trwania żądania.
    /// </summary>
    public TimeSpan Duration { get; }

    /// <summary>
    ///     Informuje, czy żądanie zakończyło się powodzeniem.
    /// </summary>
    public bool IsSuccess { get; }

    /// <summary>
    ///     Opis błędu, jeżeli wystąpił.
    /// </summary>
    public string? ErrorMessage { get; }
}
