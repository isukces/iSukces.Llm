using System;
using System.Collections.Generic;
using System.Net.Http;

namespace iSukces.Llm.Common;

/// <summary>
///     Opis żądania przekazywany do warstwy transportu. Zawiera komplet informacji
///     potrzebnych do wykonania wywołania, ale bez zależności od <see cref="HttpClient" />.
/// </summary>
public sealed class LlmTransportRequest
{
    /// <summary>
    ///     Tworzy żądanie transportu.
    /// </summary>
    public LlmTransportRequest(
        HttpMethod method,
        Uri uri,
        IReadOnlyDictionary<string, string> headers,
        string? jsonBody = null)
    {
        ArgumentNullException.ThrowIfNull(method);
        ArgumentNullException.ThrowIfNull(uri);
        ArgumentNullException.ThrowIfNull(headers);

        Method  = method;
        Uri     = uri;
        Headers = headers;
        JsonBody = jsonBody;
    }

    /// <summary>
    ///     Metoda HTTP żądania.
    /// </summary>
    public HttpMethod Method { get; }

    /// <summary>
    ///     Pełny adres żądania.
    /// </summary>
    public Uri Uri { get; }

    /// <summary>
    ///     Nagłówki żądania. Warstwa transportu przekazuje je bez zmian.
    /// </summary>
    public IReadOnlyDictionary<string, string> Headers { get; }

    /// <summary>
    ///     Treść żądania w formacie JSON, <c>null</c> dla żądań bez treści.
    /// </summary>
    public string? JsonBody { get; }
}
