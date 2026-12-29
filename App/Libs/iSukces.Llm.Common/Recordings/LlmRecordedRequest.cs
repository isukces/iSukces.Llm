using System;
using System.Collections.Generic;

namespace iSukces.Llm.Common.Recordings;

/// <summary>
///     Żądanie zapisane w nagraniu. Opisuje wywołanie hosta w postaci niezależnej
///     od warstwy transportu - nagłówki są już zredagowane, a adres jest rozbity
///     na metodę i ścieżkę.
/// </summary>
public sealed class LlmRecordedRequest
{
    /// <summary>
    ///     Tworzy zapisane żądanie.
    /// </summary>
    /// <param name="method">Metoda HTTP, np. <c>POST</c>.</param>
    /// <param name="path">Ścieżka wywołania, np. <c>/api/chat</c>.</param>
    /// <param name="headers">Nagłówki żądania bez sekretów.</param>
    /// <param name="body">Treść żądania w formacie JSON, <c>null</c> dla żądań bez treści.</param>
    public LlmRecordedRequest(
        string method,
        string path,
        IReadOnlyDictionary<string, string> headers,
        string? body = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(method);
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        ArgumentNullException.ThrowIfNull(headers);

        Method  = method;
        Path    = path;
        Headers = headers;
        Body    = body;
    }

    /// <summary>
    ///     Metoda HTTP żądania.
    /// </summary>
    public string Method { get; }

    /// <summary>
    ///     Ścieżka wywołania hosta.
    /// </summary>
    public string Path { get; }

    /// <summary>
    ///     Nagłówki żądania. Nagranie nie może zawierać sekretów, więc są to
    ///     nagłówki już zredagowane.
    /// </summary>
    public IReadOnlyDictionary<string, string> Headers { get; }

    /// <summary>
    ///     Treść żądania w formacie JSON, <c>null</c> dla żądań bez treści.
    /// </summary>
    public string? Body { get; }
}
