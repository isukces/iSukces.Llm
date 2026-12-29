using System;
using System.Security.Cryptography;
using System.Text;

namespace iSukces.Llm.Common.Recordings;

/// <summary>
///     Wyznacza klucz wymiany w magazynie nagrań. Klucz powstaje z metody, ścieżki
///     i treści żądania, więc ten sam scenariusz zawsze wskazuje ten sam plik nagrania,
///     a różne żądania w ramach scenariusza mają różne pliki.
/// </summary>
public static class LlmRecordingExchangeKey
{
    /// <summary>
    ///     Prefiks identyfikatora wymiany.
    /// </summary>
    public const string ExchangeIdPrefix = "exchange-";

    /// <summary>
    ///     Liczba znaków skrótu używanych w identyfikatorze wymiany.
    /// </summary>
    public const int KeyLength = 16;

    /// <summary>
    ///     Oblicza klucz wymiany na podstawie danych żądania.
    /// </summary>
    /// <param name="method">Metoda HTTP żądania.</param>
    /// <param name="path">Ścieżka wywołania hosta.</param>
    /// <param name="body">Treść żądania, <c>null</c> dla żądań bez treści.</param>
    public static string Compute(string method, string path, string? body)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(method);
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        var payload = method + "\n" + path + "\n" + (body ?? string.Empty);
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(payload));
        var hash = Convert.ToHexString(bytes).ToLowerInvariant();
        return hash[..KeyLength];
    }

    /// <summary>
    ///     Buduje identyfikator wymiany na podstawie danych żądania.
    /// </summary>
    /// <param name="method">Metoda HTTP żądania.</param>
    /// <param name="path">Ścieżka wywołania hosta.</param>
    /// <param name="body">Treść żądania, <c>null</c> dla żądań bez treści.</param>
    public static string BuildExchangeId(string method, string path, string? body)
    {
        var key = Compute(method, path, body);
        return ExchangeIdPrefix + key;
    }
}
