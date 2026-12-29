using System;
using iSukces.Llm.Common.Hosts;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Serialization;

namespace iSukces.Llm.Common.Recordings;

/// <summary>
///     Metadane pozyskania nagrania. Opisują, kiedy i w jakiej konfiguracji
///     powstała zapisana wymiana z hostem. Dzięki nim magazyn nagrań można
///     przeszukiwać, np. po wersji hosta albo po identyfikatorze scenariusza.
/// </summary>
public sealed class LlmRecordingMetadata
{
    /// <summary>
    ///     Tworzy metadane nagrania.
    /// </summary>
    /// <param name="capturedAt">Data i godzina pozyskania nagrania.</param>
    /// <param name="hostKind">Rodzaj hosta, z którego pozyskano nagranie.</param>
    /// <param name="protocolVariant">Wariant protokołu użyty do komunikacji z hostem.</param>
    /// <param name="hostVersion">Wersja hosta wobec której pozyskano nagranie.</param>
    /// <param name="model">Nazwa modelu użyta w nagraniu.</param>
    /// <param name="scenarioId">Identyfikator scenariusza, do którego należy nagranie.</param>
    /// <param name="origin">Pochodzenie nagrania - realny host albo przykład ręczny.</param>
    /// <param name="modelAlias">Alias modelu, pod którym nagranie zostało pozyskane.</param>
    public LlmRecordingMetadata(
        DateTimeOffset capturedAt,
        LlmHostKind hostKind,
        LlmProtocolVariant protocolVariant,
        string hostVersion,
        LlmModelId model,
        LlmScenarioId scenarioId,
        LlmRecordingOrigin origin = LlmRecordingOrigin.RealSystem,
        LlmModelAlias? modelAlias = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(hostVersion);

        if (!Enum.IsDefined(hostKind))
            throw new ArgumentOutOfRangeException(nameof(hostKind), hostKind, "Nieznany rodzaj hosta LLM.");

        if (!Enum.IsDefined(protocolVariant))
            throw new ArgumentOutOfRangeException(nameof(protocolVariant), protocolVariant, "Nieznany wariant protokołu.");

        if (!Enum.IsDefined(origin))
            throw new ArgumentOutOfRangeException(nameof(origin), origin, "Nieznane pochodzenie nagrania.");

        // Wariant protokołu wynika z rodzaju hosta - nagranie nie może opisywać
        // pary, która nigdy nie wystąpiła w komunikacji.
        var expectedVariant = hostKind.FromHostKind();
        if (protocolVariant != expectedVariant)
            throw new ArgumentException(
                $"Rodzaj hosta {hostKind} używa wariantu protokołu {expectedVariant}, a nie {protocolVariant}.",
                nameof(protocolVariant));

        CapturedAt     = capturedAt;
        HostKind       = hostKind;
        ProtocolVariant = protocolVariant;
        HostVersion    = hostVersion;
        Model          = model;
        ScenarioId     = scenarioId;
        Origin         = origin;
        ModelAlias     = modelAlias;
    }

    /// <summary>
    ///     Data i godzina pozyskania nagrania.
    /// </summary>
    public DateTimeOffset CapturedAt { get; }

    /// <summary>
    ///     Rodzaj hosta, z którego pozyskano nagranie.
    /// </summary>
    [JsonConverter(typeof(StringEnumConverter), typeof(SnakeCaseNamingStrategy))]
    public LlmHostKind HostKind { get; }

    /// <summary>
    ///     Wariant protokołu użyty do komunikacji z hostem.
    /// </summary>
    public LlmProtocolVariant ProtocolVariant { get; }

    /// <summary>
    ///     Wersja hosta wobec której pozyskano nagranie.
    /// </summary>
    public string HostVersion { get; }

    /// <summary>
    ///     Nazwa modelu użyta w nagraniu.
    /// </summary>
    public LlmModelId Model { get; }

    /// <summary>
    ///     Identyfikator scenariusza, do którego należy nagranie.
    /// </summary>
    public LlmScenarioId ScenarioId { get; }

    /// <summary>
    ///     Pochodzenie nagrania - realny host albo przykład ręczny.
    /// </summary>
    public LlmRecordingOrigin Origin { get; }

    /// <summary>
    ///     Alias modelu, pod którym nagranie zostało pozyskane. Alias jest stabilną
    ///     nazwą logiczną, więc nagranie pozostaje rozpoznawalne także wtedy, gdy
    ///     dostawca zmieni nazwę modelu.
    /// </summary>
    public LlmModelAlias? ModelAlias { get; }

    /// <summary>
    ///     Informuje, czy nagranie pochodzi z realnie uruchomionego hosta.
    /// </summary>
    public bool IsFromRealSystem => Origin == LlmRecordingOrigin.RealSystem;

    /// <summary>
    ///     Wiek nagrania względem podanego momentu. Wiek jest informacją o
    ///     świeżości dowodu, a nie kryterium poprawności nagrania.
    /// </summary>
    public TimeSpan AgeAt(DateTimeOffset moment)
    {
        return moment - CapturedAt;
    }
}
