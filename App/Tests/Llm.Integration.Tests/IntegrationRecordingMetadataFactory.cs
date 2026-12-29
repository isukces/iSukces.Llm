using System;
using System.IO;
using iSukces.Llm.Common;
using iSukces.Llm.Common.Hosts;
using iSukces.Llm.Common.Recordings;
using Newtonsoft.Json.Linq;

namespace Llm.Integration.Tests;

/// <summary>
///     Buduje metadane nagrania na podstawie konfiguracji testów i treści żądania.
///     Model jest odczytywany z treści żądania, bo to jedyna informacja o nim,
///     którą dysponuje warstwa transportu.
/// </summary>
public static class IntegrationRecordingMetadataFactory
{
    /// <summary>
    ///     Model używany w nagraniu, gdy treść żądania go nie zawiera.
    /// </summary>
    public const string UnknownModel = "unknown";

    /// <summary>
    ///     Tworzy metadane nagrania.
    /// </summary>
    /// <param name="hostKind">Rodzaj hosta.</param>
    /// <param name="scenarioId">Identyfikator scenariusza.</param>
    /// <param name="requestBody">Treść żądania, z której odczytywany jest model.</param>
    /// <param name="capturedAt">Data i godzina pozyskania nagrania.</param>
    /// <param name="modelAlias">Alias modelu, pod którym nagranie zostało pozyskane.</param>
    public static LlmRecordingMetadata Create(
        LlmHostKind hostKind,
        string scenarioId,
        string? requestBody,
        DateTimeOffset capturedAt,
        LlmModelAlias? modelAlias = null)
    {
        var profile = LlmHostProfiles.Get(hostKind);
        var model = ExtractModel(requestBody);

        return new LlmRecordingMetadata(
            capturedAt,
            hostKind,
            hostKind.FromHostKind(),
            profile.HostVersion,
            new LlmModelId(model),
            new LlmScenarioId(scenarioId),
            LlmRecordingOrigin.RealSystem,
            modelAlias);
    }

    /// <summary>
    ///     Odczytuje nazwę modelu z treści żądania.
    /// </summary>
    /// <param name="requestBody">Treść żądania w formacie JSON.</param>
    public static string ExtractModel(string? requestBody)
    {
        if (string.IsNullOrWhiteSpace(requestBody))
            return UnknownModel;

        try
        {
            var json = JObject.Parse(requestBody);
            var token = json["model"];
            if (token is null)
                return UnknownModel;

            var value = token.Type is JTokenType.String
                ? token.Value<string>()
                : token.ToString();

            return string.IsNullOrWhiteSpace(value) ? UnknownModel : value;
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            // Treść żądania nie musi być poprawnym JSON-em - wtedy model pozostaje nieznany.
            return UnknownModel;
        }
    }
}
