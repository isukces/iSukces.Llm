using System;
using System.Collections.Generic;
using System.Linq;
using iSukces.Llm.Common;
using iSukces.Llm.Common.Hosts;
using iSukces.Llm.Common.Recordings;

namespace Llm.Integration.Tests;

/// <summary>
///     Rozwiązuje aliasy modeli wobec aktualnego katalogu modeli hosta. Alias jest
///     stabilną nazwą logiczną, a mapowanie na konkretny model jest zapisywane
///     w magazynie aliasów, dzięki czemu zniknięcie modelu u dostawcy wymaga
///     odświeżenia mapowania dla tego jednego hosta.
/// </summary>
public sealed class IntegrationModelAliasResolver
{
    private readonly LlmModelAliasStore _store;
    private readonly LlmHostKind _hostKind;

    /// <summary>
    ///     Tworzy resolver aliasów dla wskazanego hosta.
    /// </summary>
    /// <param name="store">Magazyn mapowań aliasów.</param>
    /// <param name="hostKind">Rodzaj hosta.</param>
    public IntegrationModelAliasResolver(LlmModelAliasStore store, LlmHostKind hostKind)
    {
        ArgumentNullException.ThrowIfNull(store);

        _store    = store;
        _hostKind = hostKind;
    }

    /// <summary>
    ///     Rejestr mapowań aliasów hosta.
    /// </summary>
    public LlmModelAliasRegistry Registry => _store.Load(_hostKind);

    /// <summary>
    ///     Rozwiązuje alias wobec katalogu modeli hosta i zapisuje nowe mapowanie.
    /// </summary>
    /// <param name="alias">Alias modelu.</param>
    /// <param name="availableModels">Nazwy modeli udostępnianych przez hosta.</param>
    /// <returns>Rozwiązany model albo <c>null</c>, gdy alias nie może zostać rozwiązany.</returns>
    public string? Resolve(LlmModelAlias alias, IReadOnlyList<string> availableModels)
    {
        ArgumentNullException.ThrowIfNull(availableModels);

        var registry = Registry;
        var resolved = registry.Resolve(alias, availableModels);
        if (resolved is null)
            return null;

        var mapping = registry.Find(alias);
        if (mapping is not null)
        {
            var resolvedMapping = mapping.WithResolvedModel(resolved.Value);
            var updated = registry.With(resolvedMapping);
            _store.Save(_hostKind, updated);
        }

        return resolved.Value.Value;
    }

    /// <summary>
    ///     Znajduje alias odpowiadający nazwie modelu. Gdy żaden alias nie pasuje,
    ///     zwracany jest <c>null</c> - nagranie powstaje wtedy bez aliasu.
    /// </summary>
    /// <param name="modelName">Nazwa modelu.</param>
    public LlmModelAlias? FindAliasForModel(string modelName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(modelName);

        return Registry.FindAliasForModel(modelName);
    }

    /// <summary>
    ///     Tworzy resolver na podstawie katalogu nagrań i rodzaju hosta.
    /// </summary>
    /// <param name="recordingsRoot">Katalog główny magazynu nagrań.</param>
    /// <param name="hostKind">Rodzaj hosta.</param>
    public static IntegrationModelAliasResolver Create(string recordingsRoot, LlmHostKind hostKind)
    {
        var store = new LlmModelAliasStore(recordingsRoot);
        return new IntegrationModelAliasResolver(store, hostKind);
    }
}
