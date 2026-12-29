using System;
using System.Collections.Generic;

namespace iSukces.Llm.Common.Recordings;

/// <summary>
///     Wynik redakcji treści. Zawiera treść po redakcji oraz listę ścieżek pól,
///     których wartość została zastąpiona placeholderem.
/// </summary>
public sealed class LlmRedactedContent
{
    /// <summary>
    ///     Tworzy wynik redakcji treści.
    /// </summary>
    /// <param name="content">Treść po redakcji, <c>null</c>, gdy brak treści.</param>
    /// <param name="redactedFields">Ścieżki pól, których wartość została zredagowana.</param>
    public LlmRedactedContent(string? content, IReadOnlyList<string> redactedFields)
    {
        ArgumentNullException.ThrowIfNull(redactedFields);

        Content        = content;
        RedactedFields = redactedFields;
    }

    /// <summary>
    ///     Treść po redakcji, <c>null</c>, gdy brak treści.
    /// </summary>
    public string? Content { get; }

    /// <summary>
    ///     Ścieżki pól, których wartość została zredagowana.
    /// </summary>
    public IReadOnlyList<string> RedactedFields { get; }

    /// <summary>
    ///     Informuje, czy w treści zredagowano cokolwiek.
    /// </summary>
    public bool HasRedactions => RedactedFields.Count > 0;
}
