using System;
using System.Collections.Generic;

namespace iSukces.Llm.Common.Recordings;

/// <summary>
///     Odpowiedź hosta zapisana w nagraniu. Treść jest przechowywana jako tekst,
///     a nie jako strumień, bo nagranie ma być odtwarzalne wiele razy.
/// </summary>
public sealed class LlmRecordedResponse
{
    /// <summary>
    ///     Tworzy zapisaną odpowiedź.
    /// </summary>
    /// <param name="statusCode">Status HTTP odpowiedzi.</param>
    /// <param name="headers">Nagłówki odpowiedzi.</param>
    /// <param name="body">Treść odpowiedzi, <c>null</c> dla odpowiedzi bez treści.</param>
    public LlmRecordedResponse(
        int statusCode,
        IReadOnlyDictionary<string, string> headers,
        string? body = null)
    {
        ArgumentNullException.ThrowIfNull(headers);

        StatusCode = statusCode;
        Headers    = headers;
        Body       = body;
    }

    /// <summary>
    ///     Status HTTP odpowiedzi.
    /// </summary>
    public int StatusCode { get; }

    /// <summary>
    ///     Nagłówki odpowiedzi.
    /// </summary>
    public IReadOnlyDictionary<string, string> Headers { get; }

    /// <summary>
    ///     Treść odpowiedzi, <c>null</c> dla odpowiedzi bez treści.
    /// </summary>
    public string? Body { get; }

    /// <summary>
    ///     Informuje, czy odpowiedź zakończyła się powodzeniem.
    /// </summary>
    public bool IsSuccessStatusCode => StatusCode is >= 200 and < 300;
}
