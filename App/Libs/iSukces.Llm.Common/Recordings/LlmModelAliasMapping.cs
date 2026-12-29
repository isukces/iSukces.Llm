using System;
using System.Collections.Generic;
using System.Linq;

namespace iSukces.Llm.Common.Recordings;

/// <summary>
///     Mapowanie aliasu modelu na konkretną nazwę modelu u hosta. Alias jest stabilną
///     nazwą logiczną (np. <c>default-chat</c>), a mapowanie opisuje zakres nazw
///     akceptowanych przez hosta oraz aktualnie rozwiązaną nazwę modelu.
/// </summary>
public sealed class LlmModelAliasMapping
{
    /// <summary>
    ///     Tworzy mapowanie aliasu.
    /// </summary>
    /// <param name="alias">Alias modelu.</param>
    /// <param name="matchKind">Sposób dopasowania nazwy modelu.</param>
    /// <param name="acceptedValues">Nazwy modeli akceptowane przez alias.</param>
    /// <param name="resolvedModel">Model aktualnie rozwiązany dla aliasu, <c>null</c> oznacza brak mapowania.</param>
    public LlmModelAliasMapping(
        LlmModelAlias alias,
        LlmModelAliasMatchKind matchKind,
        IReadOnlyList<string> acceptedValues,
        LlmModelId? resolvedModel = null)
    {
        ArgumentNullException.ThrowIfNull(acceptedValues);

        if (!Enum.IsDefined(matchKind))
            throw new ArgumentOutOfRangeException(nameof(matchKind), matchKind, "Nieznany sposób dopasowania aliasu modelu.");

        Alias          = alias;
        MatchKind      = matchKind;
        AcceptedValues = acceptedValues;
        ResolvedModel  = resolvedModel;
    }

    /// <summary>
    ///     Alias modelu.
    /// </summary>
    public LlmModelAlias Alias { get; }

    /// <summary>
    ///     Sposób dopasowania nazwy modelu do aliasu.
    /// </summary>
    public LlmModelAliasMatchKind MatchKind { get; }

    /// <summary>
    ///     Nazwy modeli akceptowane przez alias. Dla dopasowania dokładnego i
    ///     prefiksowego lista zawiera jedną wartość, dla listowego - wiele.
    /// </summary>
    public IReadOnlyList<string> AcceptedValues { get; }

    /// <summary>
    ///     Model aktualnie rozwiązany dla aliasu. Brak wartości oznacza, że alias
    ///     nie został jeszcze rozwiązany wobec katalogu modeli hosta.
    /// </summary>
    public LlmModelId? ResolvedModel { get; }

    /// <summary>
    ///     Sprawdza, czy nazwa modelu spełnia zakres akceptowanych wartości aliasu.
    /// </summary>
    /// <param name="modelName">Nazwa modelu udostępnianego przez hosta.</param>
    public bool Matches(string modelName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(modelName);

        return MatchKind switch
        {
            LlmModelAliasMatchKind.Exact => AcceptedValues.Any(x => string.Equals(x, modelName, StringComparison.Ordinal)),
            LlmModelAliasMatchKind.Prefix => AcceptedValues.Any(x => modelName.StartsWith(x, StringComparison.Ordinal)),
            LlmModelAliasMatchKind.List => AcceptedValues.Any(x => string.Equals(x, modelName, StringComparison.Ordinal)),
            _ => false
        };
    }

    /// <summary>
    ///     Tworzy nowe mapowanie z rozwiązanym modelem, nie zmieniając zakresu
    ///     akceptowanych wartości.
    /// </summary>
    /// <param name="model">Rozwiązany model.</param>
    public LlmModelAliasMapping WithResolvedModel(LlmModelId model)
    {
        return new LlmModelAliasMapping(Alias, MatchKind, AcceptedValues, model);
    }
}
