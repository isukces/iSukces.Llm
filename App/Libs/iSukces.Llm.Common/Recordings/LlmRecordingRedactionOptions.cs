using System;
using System.Collections.Generic;

namespace iSukces.Llm.Common.Recordings;

/// <summary>
///     Konfiguracja redakcji nagrań. Opisuje, które nagłówki i które pola treści
///     mają zostać zredagowane. Lista pól wrażliwych jest konfigurowalna per host,
///     bo dostawcy chmurowi używają różnych nazw pól (np. <c>api_key</c>,
///     <c>access_token</c>), a lokalne hosty zwykle nie wymagają maskowania treści.
/// </summary>
public sealed class LlmRecordingRedactionOptions
{
    /// <summary>
    ///     Nazwy nagłówków uznawanych za wrażliwe. Nagłówki z tej listy są
    ///     zastępowane placeholderem niezależnie od konfiguracji hosta.
    /// </summary>
    public static IReadOnlyList<string> DefaultSensitiveHeaders { get; } =
    [
        "authorization",
        "proxy-authorization",
        "x-api-key",
        "api-key",
        "cookie",
        "set-cookie"
    ];

    /// <summary>
    ///     Nazwy pól JSON uznawanych za wrażliwe. Dopasowanie jest niewrażliwe
    ///     na wielkość liter.
    /// </summary>
    public static IReadOnlyList<string> DefaultSensitiveFields { get; } =
    [
        "api_key",
        "apikey",
        "access_token",
        "refresh_token",
        "id_token",
        "secret",
        "client_secret",
        "password",
        "authorization"
    ];

    /// <summary>
    ///     Tworzy konfigurację redakcji.
    /// </summary>
    /// <param name="sensitiveHeaders">Nazwy nagłówków wrażliwych.</param>
    /// <param name="sensitiveFields">Nazwy pól JSON wrażliwych.</param>
    /// <param name="redactResponseBody">
    ///     Informacja, czy treść odpowiedzi również jest redagowana. Domyślnie
    ///     treść odpowiedzi jest redagowana, bo dostawca może zwrócić sekret
    ///     w treści odpowiedzi.
    /// </param>
    public LlmRecordingRedactionOptions(
        IReadOnlyList<string>? sensitiveHeaders = null,
        IReadOnlyList<string>? sensitiveFields = null,
        bool redactResponseBody = true)
    {
        SensitiveHeaders  = sensitiveHeaders ?? DefaultSensitiveHeaders;
        SensitiveFields   = sensitiveFields ?? DefaultSensitiveFields;
        RedactResponseBody = redactResponseBody;
    }

    /// <summary>
    ///     Konfiguracja redakcji używana, gdy host nie definiuje własnej.
    /// </summary>
    public static LlmRecordingRedactionOptions Default { get; } = new();

    /// <summary>
    ///     Konfiguracja redakcji wyłączająca maskowanie treści odpowiedzi.
    ///     Przydatna dla hostów lokalnych, które nie zwracają sekretów w treści.
    /// </summary>
    public static LlmRecordingRedactionOptions HeadersOnly { get; } = new(redactResponseBody: false);

    /// <summary>
    ///     Nazwy nagłówków wrażliwych.
    /// </summary>
    public IReadOnlyList<string> SensitiveHeaders { get; }

    /// <summary>
    ///     Nazwy pól JSON wrażliwych.
    /// </summary>
    public IReadOnlyList<string> SensitiveFields { get; }

    /// <summary>
    ///     Informacja, czy treść odpowiedzi jest redagowana.
    /// </summary>
    public bool RedactResponseBody { get; }

    /// <summary>
    ///     Sprawdza, czy nagłówek jest wrażliwy.
    /// </summary>
    /// <param name="headerName">Nazwa nagłówka.</param>
    public bool IsSensitiveHeader(string headerName)
    {
        ArgumentNullException.ThrowIfNull(headerName);

        foreach (var sensitive in SensitiveHeaders)
        {
            if (string.Equals(headerName, sensitive, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }

    /// <summary>
    ///     Sprawdza, czy nazwa pola JSON jest wrażliwa.
    /// </summary>
    /// <param name="fieldName">Nazwa pola.</param>
    public bool IsSensitiveField(string fieldName)
    {
        ArgumentNullException.ThrowIfNull(fieldName);

        foreach (var sensitive in SensitiveFields)
        {
            if (string.Equals(fieldName, sensitive, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }
}
