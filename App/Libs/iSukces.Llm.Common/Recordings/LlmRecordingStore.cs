using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Newtonsoft.Json;

namespace iSukces.Llm.Common.Recordings;

/// <summary>
///     Magazyn nagrań zapisanych w plikach JSON. Każde nagranie jest osobnym plikiem
///     położonym w uporządkowanym poddrzewie katalogów, dzięki czemu magazyn można
///     odświeżać dla pojedynczych hostów, nie naruszając pozostałych.
/// </summary>
public sealed class LlmRecordingStore
{
    private readonly JsonSerializerSettings _settings;

    /// <summary>
    ///     Tworzy magazyn nagrań wskazanym katalogiem głównym.
    /// </summary>
    /// <param name="rootDirectory">Katalog główny magazynu nagrań.</param>
    public LlmRecordingStore(string rootDirectory)
        : this(rootDirectory, LlmJsonUtils.IndentedSettings)
    {
    }

    /// <summary>
    ///     Tworzy magazyn nagrań wskazanym katalogiem głównym i własnymi ustawieniami serializacji.
    /// </summary>
    /// <param name="rootDirectory">Katalog główny magazynu nagrań.</param>
    /// <param name="settings">Ustawienia serializacji używane do zapisu i odczytu nagrań.</param>
    public LlmRecordingStore(string rootDirectory, JsonSerializerSettings settings)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rootDirectory);
        ArgumentNullException.ThrowIfNull(settings);

        RootDirectory = rootDirectory;
        _settings    = settings;
    }

    /// <summary>
    ///     Katalog główny magazynu nagrań.
    /// </summary>
    public string RootDirectory { get; }

    /// <summary>
    ///     Zapisuje nagranie w pliku wyznaczonym przez metadane i identyfikator wymiany.
    ///     Istniejący plik jest nadpisywany, a katalogi są tworzone, jeśli ich nie ma.
    /// </summary>
    /// <param name="exchange">Nagranie do zapisania.</param>
    /// <returns>Pełna ścieżka zapisanego pliku.</returns>
    public string Save(LlmRecordedExchange exchange)
    {
        ArgumentNullException.ThrowIfNull(exchange);

        var path = GetPath(exchange.Metadata, exchange.ExchangeId);
        Write(path, exchange);
        return path;
    }

    /// <summary>
    ///     Zapisuje nagranie pod wskazaną ścieżką względną. Ścieżka bywa inna niż
    ///     wyliczona z metadanych - przy odświeżaniu nagranie ma pozostać w swoim
    ///     dotychczasowym miejscu, mimo zmiany wersji hosta.
    /// </summary>
    /// <param name="relativePath">Ścieżka względna pliku nagrania.</param>
    /// <param name="exchange">Nagranie do zapisania.</param>
    /// <returns>Pełna ścieżka zapisanego pliku.</returns>
    public string SaveTo(string relativePath, LlmRecordedExchange exchange)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(relativePath);
        ArgumentNullException.ThrowIfNull(exchange);

        var path = Path.Combine(RootDirectory, relativePath);
        Write(path, exchange);
        return path;
    }

    /// <summary>
    ///     Wczytuje nagranie z pliku o podanej ścieżce względnej.
    /// </summary>
    /// <param name="relativePath">Ścieżka względna pliku nagrania.</param>
    public LlmRecordedExchange Load(string relativePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(relativePath);

        var path = Path.Combine(RootDirectory, relativePath);
        var json = File.ReadAllText(path, Encoding.UTF8);
        var exchange = JsonConvert.DeserializeObject<LlmRecordedExchange>(json, _settings);
        if (exchange is null)
            throw new InvalidDataException($"Nagranie w pliku '{path}' jest puste lub uszkodzone.");

        return exchange;
    }

    /// <summary>
    ///     Sprawdza, czy nagranie o podanych metadanych i identyfikatorze wymiany istnieje.
    /// </summary>
    /// <param name="metadata">Metadane nagrania.</param>
    /// <param name="exchangeId">Identyfikator wymiany.</param>
    public bool Exists(LlmRecordingMetadata metadata, string exchangeId)
    {
        var path = GetPath(metadata, exchangeId);
        return File.Exists(path);
    }

    /// <summary>
    ///     Zwraca pełną ścieżkę pliku nagrania.
    /// </summary>
    /// <param name="metadata">Metadane nagrania wyznaczające katalogi.</param>
    /// <param name="exchangeId">Identyfikator wymiany wyznaczający nazwę pliku.</param>
    public string GetPath(LlmRecordingMetadata metadata, string exchangeId)
    {
        return LlmRecordingPathBuilder.BuildFullPath(RootDirectory, metadata, exchangeId);
    }

    /// <summary>
    ///     Zwraca listę względnych ścieżek wszystkich nagrań w magazynie.
    /// </summary>
    public IReadOnlyList<string> ListRelativePaths()
    {
        return ListRelativePaths(null);
    }

    /// <summary>
    ///     Znajduje nagranie o podanym identyfikatorze wymiany, spełniające warunki filtra.
    ///     Wyszukiwanie nie zależy od wersji hosta zapisanej w metadanych, bo odświeżenie
    ///     ma rozpoznawać nagranie istniejące, nawet gdy powstało w innej wersji hosta.
    /// </summary>
    /// <param name="filter">Filtr wyznaczający podzbiór nagrań.</param>
    /// <param name="exchangeId">Identyfikator wymiany.</param>
    public LlmRecordingEntry? FindByExchangeId(LlmRecordingRefreshFilter filter, string exchangeId)
    {
        ArgumentNullException.ThrowIfNull(filter);
        ArgumentException.ThrowIfNullOrWhiteSpace(exchangeId);

        var fileName = LlmRecordingPathBuilder.BuildFileName(exchangeId);
        var paths = ListRelativePaths();
        foreach (var relativePath in paths)
        {
            if (!relativePath.EndsWith("/" + fileName, StringComparison.Ordinal))
                continue;

            var exchange = Load(relativePath);
            if (!filter.Matches(exchange.Metadata))
                continue;

            return new LlmRecordingEntry(relativePath, exchange);
        }

        return null;
    }

    /// <summary>
    ///     Zwraca nagrania spełniające warunki filtra wraz z ich ścieżkami względnymi.
    ///     Ścieżka jest potrzebna, bo odświeżenie musi wskazać plik do usunięcia,
    ///     a nie tylko obiekt nagrania.
    /// </summary>
    /// <param name="filter">Filtr wyznaczający podzbiór nagrań.</param>
    public IReadOnlyList<LlmRecordingEntry> ListEntries(LlmRecordingRefreshFilter filter)
    {
        ArgumentNullException.ThrowIfNull(filter);

        var entries = new List<LlmRecordingEntry>();
        var paths = ListRelativePaths();
        foreach (var relativePath in paths)
        {
            var exchange = Load(relativePath);
            if (!filter.Matches(exchange.Metadata))
                continue;

            entries.Add(new LlmRecordingEntry(relativePath, exchange));
        }

        return entries;
    }

    /// <summary>
    ///     Usuwa nagranie wskazane ścieżką względną. Usunięcie nagrania, którego
    ///     nie ma w magazynie, nie jest błędem - brak nagrania oznacza już stan docelowy.
    /// </summary>
    /// <param name="relativePath">Ścieżka względna pliku nagrania.</param>
    /// <returns><c>true</c>, gdy plik został usunięty.</returns>
    public bool Delete(string relativePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(relativePath);

        var path = Path.Combine(RootDirectory, relativePath);
        if (!File.Exists(path))
            return false;

        File.Delete(path);
        return true;
    }

    /// <summary>
    ///     Zwraca listę względnych ścieżek nagrań leżących w poddrzewie wskazanym
    ///     prefiksem katalogu. Prefiks <c>null</c> oznacza cały magazyn.
    /// </summary>
    /// <param name="relativeDirectoryPrefix">Prefiks względnej ścieżki katalogu.</param>
    public IReadOnlyList<string> ListRelativePaths(string? relativeDirectoryPrefix)
    {
        if (!Directory.Exists(RootDirectory))
            return [];

        var paths = new List<string>();
        var files = Directory.EnumerateFiles(RootDirectory, "*.json", SearchOption.AllDirectories);
        foreach (var file in files)
        {
            var relative = Path.GetRelativePath(RootDirectory, file);
            var normalized = relative.Replace(Path.DirectorySeparatorChar, '/');

            if (!string.IsNullOrEmpty(relativeDirectoryPrefix) &&
                !normalized.StartsWith(relativeDirectoryPrefix + "/", StringComparison.Ordinal))
                continue;

            paths.Add(normalized);
        }

        paths.Sort(StringComparer.Ordinal);
        return paths;
    }

    private void Write(string path, LlmRecordedExchange exchange)
    {
        var directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);

        var json = JsonConvert.SerializeObject(exchange, _settings);
        File.WriteAllText(path, json, Encoding.UTF8);
    }
}
