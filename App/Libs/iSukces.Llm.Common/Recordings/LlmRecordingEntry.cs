using System;

namespace iSukces.Llm.Common.Recordings;

/// <summary>
///     Nagranie wraz ze ścieżką, w której jest zapisane. Ścieżka jest potrzebna
///     przy odświeżaniu danych, bo wskazuje plik, który należy nadpisać lub usunąć.
/// </summary>
public sealed class LlmRecordingEntry
{
    /// <summary>
    ///     Tworzy wpis magazynu nagrań.
    /// </summary>
    /// <param name="relativePath">Ścieżka względna pliku nagrania.</param>
    /// <param name="exchange">Nagranie odczytane z pliku.</param>
    public LlmRecordingEntry(string relativePath, LlmRecordedExchange exchange)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(relativePath);
        ArgumentNullException.ThrowIfNull(exchange);

        RelativePath = relativePath;
        Exchange     = exchange;
    }

    /// <summary>
    ///     Ścieżka względna pliku nagrania.
    /// </summary>
    public string RelativePath { get; }

    /// <summary>
    ///     Nagranie odczytane z pliku.
    /// </summary>
    public LlmRecordedExchange Exchange { get; }
}
