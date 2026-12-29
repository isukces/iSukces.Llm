using System;
using System.Collections.Generic;

namespace iSukces.Llm.Common.Recordings;

/// <summary>
///     Informacja o miejscach redakcji w nagraniu. Nagranie ma zawierać ślad tego,
///     co zostało zredagowane, ale nie może zawierać samego sekretu - dlatego
///     przechowywane są wyłącznie nazwy nagłówków i ścieżki pól.
/// </summary>
public sealed class LlmRecordingRedaction
{
    /// <summary>
    ///     Tworzy informację o redakcji.
    /// </summary>
    /// <param name="redactedHeaders">Nazwy nagłówków, których wartość została zredagowana.</param>
    /// <param name="redactedFields">Ścieżki pól w treści, których wartość została zredagowana.</param>
    public LlmRecordingRedaction(
        IEnumerable<string>? redactedHeaders = null,
        IEnumerable<string>? redactedFields = null)
    {
        RedactedHeaders = redactedHeaders is null ? [] : [.. redactedHeaders];
        RedactedFields  = redactedFields is null ? [] : [.. redactedFields];
    }

    /// <summary>
    ///     Redakcja pusta - nagranie nie zawiera żadnych zredagowanych miejsc.
    /// </summary>
    public static LlmRecordingRedaction None { get; } = new();

    /// <summary>
    ///     Nazwy nagłówków, których wartość została zredagowana.
    /// </summary>
    public List<string> RedactedHeaders { get; set; }

    /// <summary>
    ///     Ścieżki pól w treści żądania lub odpowiedzi, których wartość została zredagowana.
    /// </summary>
    public List<string> RedactedFields { get; set; }

    /// <summary>
    ///     Informuje, czy w nagraniu zredagowano cokolwiek.
    /// </summary>
    public bool IsEmpty => RedactedHeaders.Count == 0 && RedactedFields.Count == 0;

    /// <summary>
    ///     Łączy dwie informacje o redakcji w jedną.
    /// </summary>
    /// <param name="first">Pierwsza informacja o redakcji.</param>
    /// <param name="second">Druga informacja o redakcji.</param>
    public static LlmRecordingRedaction Merge(LlmRecordingRedaction first, LlmRecordingRedaction second)
    {
        ArgumentNullException.ThrowIfNull(first);
        ArgumentNullException.ThrowIfNull(second);

        var headers = new List<string>(first.RedactedHeaders);
        headers.AddRange(second.RedactedHeaders);

        var fields = new List<string>(first.RedactedFields);
        fields.AddRange(second.RedactedFields);

        return new LlmRecordingRedaction(headers, fields);
    }
}
