using System;
using System.Collections.Generic;

namespace iSukces.Llm.Common.Recordings;

/// <summary>
///     Redakcja nagłówków w nagraniach. Nagranie nie może zawierać sekretów, więc
///     nagłówki autoryzacyjne są zastępowane symbolicznym placeholderem, a nazwa
///     zredagowanego nagłówka trafia do nagrania.
/// </summary>
public static class LlmRecordingRedactor
{
    /// <summary>
    ///     Wartość zastępująca sekret w nagraniu.
    /// </summary>
    public const string Placeholder = "***redacted***";

    private static readonly string[] SensitiveHeaders =
    [
        "authorization",
        "proxy-authorization",
        "x-api-key",
        "api-key",
        "cookie",
        "set-cookie"
    ];

    /// <summary>
    ///     Sprawdza, czy nagłówek zawiera sekret.
    /// </summary>
    /// <param name="headerName">Nazwa nagłówka.</param>
    public static bool IsSensitive(string headerName)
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
    ///     Zastępuje wartości nagłówków zawierających sekrety placeholderem.
    /// </summary>
    /// <param name="headers">Nagłówki do zredagowania.</param>
    /// <param name="redactedHeaderNames">Nazwy nagłówków, których wartość została zredagowana.</param>
    public static IReadOnlyDictionary<string, string> Redact(
        IReadOnlyDictionary<string, string> headers,
        out IReadOnlyList<string> redactedHeaderNames)
    {
        ArgumentNullException.ThrowIfNull(headers);

        var result = new Dictionary<string, string>(headers.Count, StringComparer.OrdinalIgnoreCase);
        var redacted = new List<string>();

        foreach (var header in headers)
        {
            if (IsSensitive(header.Key))
            {
                result[header.Key] = Placeholder;
                redacted.Add(header.Key);
                continue;
            }

            result[header.Key] = header.Value;
        }

        redactedHeaderNames = redacted;
        return result;
    }
}
