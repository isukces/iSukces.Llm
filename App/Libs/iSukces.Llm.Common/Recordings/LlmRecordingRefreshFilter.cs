using System;
using iSukces.Llm.Common.Hosts;

namespace iSukces.Llm.Common.Recordings;

/// <summary>
///     Filtr wyznaczający podzbiór nagrań objęty odświeżeniem. Filtr jest opisany
///     typami domenowymi, a nie surowymi napisami, dzięki czemu odświeżenie danych
///     dla jednego hosta nie może przypadkowo objąć nagrań innego hosta.
/// </summary>
public sealed class LlmRecordingRefreshFilter
{
    /// <summary>
    ///     Tworzy filtr odświeżenia.
    /// </summary>
    /// <param name="hostKind">Rodzaj hosta, <c>null</c> oznacza wszystkie rodzaje.</param>
    /// <param name="protocolVariant">Wariant protokołu, <c>null</c> oznacza wszystkie warianty.</param>
    /// <param name="scenarioId">Identyfikator scenariusza, <c>null</c> oznacza wszystkie scenariusze.</param>
    /// <param name="model">Model, <c>null</c> oznacza wszystkie modele.</param>
    public LlmRecordingRefreshFilter(
        LlmHostKind? hostKind = null,
        LlmProtocolVariant? protocolVariant = null,
        LlmScenarioId? scenarioId = null,
        LlmModelId? model = null)
    {
        HostKind        = hostKind;
        ProtocolVariant = protocolVariant;
        ScenarioId      = scenarioId;
        Model           = model;
    }

    /// <summary>
    ///     Rodzaj hosta objęty odświeżeniem, <c>null</c> oznacza wszystkie rodzaje.
    /// </summary>
    public LlmHostKind? HostKind { get; }

    /// <summary>
    ///     Wariant protokołu objęty odświeżeniem, <c>null</c> oznacza wszystkie warianty.
    /// </summary>
    public LlmProtocolVariant? ProtocolVariant { get; }

    /// <summary>
    ///     Identyfikator scenariusza objętego odświeżeniem, <c>null</c> oznacza wszystkie scenariusze.
    /// </summary>
    public LlmScenarioId? ScenarioId { get; }

    /// <summary>
    ///     Model objęty odświeżeniem, <c>null</c> oznacza wszystkie modele.
    /// </summary>
    public LlmModelId? Model { get; }

    /// <summary>
    ///     Sprawdza, czy nagranie spełnia warunki filtra.
    /// </summary>
    /// <param name="metadata">Metadane nagrania.</param>
    public bool Matches(LlmRecordingMetadata metadata)
    {
        ArgumentNullException.ThrowIfNull(metadata);

        if (HostKind is { } hostKind && metadata.HostKind != hostKind)
            return false;

        if (ProtocolVariant is { } protocolVariant && metadata.ProtocolVariant != protocolVariant)
            return false;

        if (ScenarioId is { } scenarioId && metadata.ScenarioId != scenarioId)
            return false;

        if (Model is { } model && metadata.Model != model)
            return false;

        return true;
    }
}
