using System;
using System.Collections.Generic;
using System.Linq;

namespace iSukces.Llm.Common.Recordings;

/// <summary>
///     Rejestr mapowań aliasów modeli dla jednego hosta. Rejestr odpowiada na pytanie,
///     jakiego modelu użyć dla danego aliasu oraz jakiego aliasu użyć dla nazwy modelu
///     zwróconej przez hosta. Dzięki temu zniknięcie modelu u dostawcy nie psuje
///     testów - wystarczy odświeżyć mapowanie dla tego jednego hosta.
/// </summary>
public sealed class LlmModelAliasRegistry
{
    private readonly List<LlmModelAliasMapping> _mappings;

    /// <summary>
    ///     Tworzy rejestr mapowań.
    /// </summary>
    /// <param name="mappings">Mapowania aliasów.</param>
    public LlmModelAliasRegistry(IEnumerable<LlmModelAliasMapping> mappings)
    {
        ArgumentNullException.ThrowIfNull(mappings);

        _mappings = mappings.ToList();
    }

    /// <summary>
    ///     Pusty rejestr - żaden alias nie jest zdefiniowany.
    /// </summary>
    public static LlmModelAliasRegistry Empty { get; } = new([]);

    /// <summary>
    ///     Wszystkie mapowania rejestru.
    /// </summary>
    public IReadOnlyList<LlmModelAliasMapping> Mappings => _mappings;

    /// <summary>
    ///     Sprawdza, czy rejestr zawiera mapowanie o podanym aliasie.
    /// </summary>
    /// <param name="alias">Alias modelu.</param>
    public bool Contains(LlmModelAlias alias)
    {
        return Find(alias) is not null;
    }

    /// <summary>
    ///     Znajduje mapowanie o podanym aliasie.
    /// </summary>
    /// <param name="alias">Alias modelu.</param>
    public LlmModelAliasMapping? Find(LlmModelAlias alias)
    {
        foreach (var mapping in _mappings)
        {
            if (mapping.Alias == alias)
                return mapping;
        }

        return null;
    }

    /// <summary>
    ///     Znajduje alias odpowiadający nazwie modelu. Gdy kilka aliasów pasuje,
    ///     zwracany jest pierwszy w kolejności rejestru.
    /// </summary>
    /// <param name="modelName">Nazwa modelu.</param>
    public LlmModelAlias? FindAliasForModel(string modelName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(modelName);

        foreach (var mapping in _mappings)
        {
            if (mapping.Matches(modelName))
                return mapping.Alias;
        }

        return null;
    }

    /// <summary>
    ///     Rozwiązuje alias wobec katalogu modeli udostępnianych przez hosta. Alias
    ///     rozwiązuje się, gdy jeden z dostępnych modeli mieści się w zakresie
    ///     akceptowanych wartości.
    /// </summary>
    /// <param name="alias">Alias modelu.</param>
    /// <param name="availableModels">Nazwy modeli udostępnianych przez hosta.</param>
    /// <returns>Rozwiązany model albo <c>null</c>, gdy alias nie może zostać rozwiązany.</returns>
    public LlmModelId? Resolve(LlmModelAlias alias, IReadOnlyList<string> availableModels)
    {
        ArgumentNullException.ThrowIfNull(availableModels);

        var mapping = Find(alias);
        if (mapping is null)
            return null;

        foreach (var model in availableModels)
        {
            if (mapping.Matches(model))
                return new LlmModelId(model);
        }

        return null;
    }

    /// <summary>
    ///     Tworzy rejestr z nowym mapowaniem, zastępując dotychczasowe mapowanie
    ///     o tym samym aliasie.
    /// </summary>
    /// <param name="mapping">Nowe mapowanie.</param>
    public LlmModelAliasRegistry With(LlmModelAliasMapping mapping)
    {
        ArgumentNullException.ThrowIfNull(mapping);

        var result = new List<LlmModelAliasMapping>(_mappings.Count + 1);
        var replaced = false;

        foreach (var existing in _mappings)
        {
            if (existing.Alias != mapping.Alias)
            {
                result.Add(existing);
                continue;
            }

            result.Add(mapping);
            replaced = true;
        }

        if (!replaced)
            result.Add(mapping);

        return new LlmModelAliasRegistry(result);
    }
}
