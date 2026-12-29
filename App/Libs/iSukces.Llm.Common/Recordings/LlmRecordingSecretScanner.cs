using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace iSukces.Llm.Common.Recordings;

/// <summary>
///     Skaner sekretów w zapisanych nagraniach. Redakcja jest warstwą prewencyjną,
///     ale nagranie może powstać poza warstwą nagrywania (np. ręcznie albo przez
///     narzędzie zewnętrzne), dlatego magazyn warto okresowo skanować pod kątem
///     typowych wzorców sekretów.
/// </summary>
public static partial class LlmRecordingSecretScanner
{
    /// <summary>
    ///     Wzorce oznaczające potencjalny sekret w treści nagrania.
    /// </summary>
    public static IReadOnlyList<string> DefaultPatterns { get; } =
    [
        @"(?i)authorization\s*[:=]\s*""bearer\s+[^""]+""",
        @"(?i)""(api[_-]?key|access[_-]?token|refresh[_-]?token|client[_-]?secret|password)""\s*:\s*""[^""*][^""]*""",
        @"\bsk-[A-Za-z0-9]{16,}\b",
        @"\bghp_[A-Za-z0-9]{20,}\b"
    ];

    /// <summary>
    ///     Skanuje treść pod kątem potencjalnych sekretów.
    /// </summary>
    /// <param name="content">Treść do skanowania.</param>
    /// <param name="patterns">Wzorce do użycia, domyślnie wzorce właściwe.</param>
    /// <returns>Lista znalezionch dopasowań, każde jako opis miejsca i dopasowanego fragmentu.</returns>
    public static IReadOnlyList<string> Scan(string? content, IReadOnlyList<string>? patterns = null)
    {
        if (string.IsNullOrWhiteSpace(content))
            return [];

        var effectivePatterns = patterns ?? DefaultPatterns;
        var findings = new List<string>();

        foreach (var pattern in effectivePatterns)
        {
            var regex = CreateRegex(pattern);
            var matches = regex.Matches(content);
            foreach (Match match in matches)
            {
                findings.Add(pattern + " -> " + match.Value);
            }
        }

        return findings;
    }

    /// <summary>
    ///     Skanuje nagranie pod kątem potencjalnych sekretów. Skanowane są nagłówki
    ///     oraz treść żądania i odpowiedzi.
    /// </summary>
    /// <param name="exchange">Nagranie do skanowania.</param>
    /// <param name="patterns">Wzorce do użycia, domyślnie wzorce właściwe.</param>
    public static IReadOnlyList<string> Scan(LlmRecordedExchange exchange, IReadOnlyList<string>? patterns = null)
    {
        ArgumentNullException.ThrowIfNull(exchange);

        var findings = new List<string>();

        foreach (var header in exchange.Request.Headers)
        {
            var headerFindings = Scan(header.Value, patterns);
            findings.AddRange(headerFindings);
        }

        foreach (var header in exchange.Response.Headers)
        {
            var headerFindings = Scan(header.Value, patterns);
            findings.AddRange(headerFindings);
        }

        var requestFindings = Scan(exchange.Request.Body, patterns);
        findings.AddRange(requestFindings);

        var responseFindings = Scan(exchange.Response.Body, patterns);
        findings.AddRange(responseFindings);

        return findings;
    }

    private static Regex CreateRegex(string pattern)
    {
        return new Regex(pattern, RegexOptions.None, TimeSpan.FromSeconds(1));
    }
}
