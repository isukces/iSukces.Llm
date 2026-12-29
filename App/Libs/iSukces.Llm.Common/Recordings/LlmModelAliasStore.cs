using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using iSukces.Llm.Common.Hosts;
using Newtonsoft.Json;

namespace iSukces.Llm.Common.Recordings;

/// <summary>
///     Magazyn mapowań aliasów modeli. Mapowania są przechowywane osobno dla każdego
///     rodzaju hosta, bo to samo alias może wskazywać różne modele u różnych dostawców.
///     Pliki aliasów leżą w podkatalogu <c>Aliases</c> katalogu głównego, więc nie
///     mieszają się z nagraniami.
/// </summary>
public sealed class LlmModelAliasStore
{
    /// <summary>
    ///     Nazwa podkatalogu przechowującego pliki mapowań aliasów.
    /// </summary>
    public const string FolderName = "Aliases";

    private readonly JsonSerializerSettings _settings;

    /// <summary>
    ///     Tworzy magazyn aliasów wskazanym katalogiem głównym.
    /// </summary>
    /// <param name="rootDirectory">Katalog główny magazynu nagrań.</param>
    public LlmModelAliasStore(string rootDirectory)
        : this(rootDirectory, LlmJsonUtils.IndentedSettings)
    {
    }

    /// <summary>
    ///     Tworzy magazyn aliasów wskazanym katalogiem głównym i własnymi ustawieniami serializacji.
    /// </summary>
    /// <param name="rootDirectory">Katalog główny magazynu nagrań.</param>
    /// <param name="settings">Ustawienia serializacji używane do zapisu i odczytu mapowań.</param>
    public LlmModelAliasStore(string rootDirectory, JsonSerializerSettings settings)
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
    ///     Wczytuje rejestr mapowań dla wskazanego rodzaju hosta. Brak pliku oznacza
    ///     rejestr pusty, a nie błąd.
    /// </summary>
    /// <param name="hostKind">Rodzaj hosta.</param>
    public LlmModelAliasRegistry Load(LlmHostKind hostKind)
    {
        var path = GetPath(hostKind);
        if (!File.Exists(path))
            return LlmModelAliasRegistry.Empty;

        var json = File.ReadAllText(path, Encoding.UTF8);
        var mappings = JsonConvert.DeserializeObject<List<LlmModelAliasMapping>>(json, _settings);
        if (mappings is null)
            return LlmModelAliasRegistry.Empty;

        return new LlmModelAliasRegistry(mappings);
    }

    /// <summary>
    ///     Zapisuje rejestr mapowań dla wskazanego rodzaju hosta.
    /// </summary>
    /// <param name="hostKind">Rodzaj hosta.</param>
    /// <param name="registry">Rejestr mapowań.</param>
    /// <returns>Pełna ścieżka zapisanego pliku.</returns>
    public string Save(LlmHostKind hostKind, LlmModelAliasRegistry registry)
    {
        ArgumentNullException.ThrowIfNull(registry);

        var path = GetPath(hostKind);
        var directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);

        var json = JsonConvert.SerializeObject(registry.Mappings, _settings);
        File.WriteAllText(path, json, Encoding.UTF8);
        return path;
    }

    /// <summary>
    ///     Zwraca pełną ścieżkę pliku mapowań dla wskazanego rodzaju hosta.
    /// </summary>
    /// <param name="hostKind">Rodzaj hosta.</param>
    public string GetPath(LlmHostKind hostKind)
    {
        var fileName = LlmRecordingPathBuilder.ToSnakeCase(hostKind.ToString()) + ".json";
        return Path.Combine(RootDirectory, FolderName, fileName);
    }
}
