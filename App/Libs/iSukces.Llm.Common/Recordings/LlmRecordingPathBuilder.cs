using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace iSukces.Llm.Common.Recordings;

/// <summary>
///     Buduje uporządkowaną strukturę katalogów magazynu nagrań. Układ opiera się
///     na typach domenowych, a nie na surowych napisach, dzięki czemu aktualizacja
///     nagrań dla pojedynczego hosta jest operacją na jednym poddrzewie katalogów.
/// </summary>
public static class LlmRecordingPathBuilder
{
    /// <summary>
    ///     Nazwa katalogu głównego magazynu nagrań.
    /// </summary>
    public const string RootFolderName = "Recordings";

    /// <summary>
    ///     Buduje ścieżkę względną pliku nagrania względem katalogu głównego magazynu.
    /// </summary>
    /// <param name="metadata">Metadane nagrania wyznaczające katalogi.</param>
    /// <param name="exchangeId">Identyfikator wymiany wyznaczający nazwę pliku.</param>
    public static string BuildRelativePath(LlmRecordingMetadata metadata, string exchangeId)
    {
        ArgumentNullException.ThrowIfNull(metadata);
        ArgumentException.ThrowIfNullOrWhiteSpace(exchangeId);

        var segments = BuildSegments(metadata);
        var fileName = BuildFileName(exchangeId);
        segments.Add(fileName);
        return string.Join("/", segments);
    }

    /// <summary>
    ///     Buduje ścieżkę względną katalogu scenariusza względem katalogu głównego magazynu.
    /// </summary>
    /// <param name="metadata">Metadane nagrania wyznaczające katalogi.</param>
    public static string BuildRelativeDirectory(LlmRecordingMetadata metadata)
    {
        ArgumentNullException.ThrowIfNull(metadata);

        var segments = BuildSegments(metadata);
        return string.Join("/", segments);
    }

    /// <summary>
    ///     Buduje pełną ścieżkę pliku nagrania.
    /// </summary>
    /// <param name="rootDirectory">Katalog główny magazynu nagrań.</param>
    /// <param name="metadata">Metadane nagrania wyznaczające katalogi.</param>
    /// <param name="exchangeId">Identyfikator wymiany wyznaczający nazwę pliku.</param>
    public static string BuildFullPath(string rootDirectory, LlmRecordingMetadata metadata, string exchangeId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rootDirectory);

        var relativePath = BuildRelativePath(metadata, exchangeId);
        return Combine(rootDirectory, relativePath);
    }

    /// <summary>
    ///     Buduje nazwę pliku nagrania.
    /// </summary>
    /// <param name="exchangeId">Identyfikator wymiany.</param>
    public static string BuildFileName(string exchangeId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(exchangeId);

        var segment = SanitizeSegment(exchangeId);
        return segment + ".json";
    }

    /// <summary>
    ///     Zamienia nazwę typu wyliczeniowego na postać używaną w katalogach.
    /// </summary>
    /// <param name="value">Nazwa typu wyliczeniowego, np. <c>OllamaOpenAiCompatible</c>.</param>
    public static string ToSnakeCase(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);

        var builder = new StringBuilder(value.Length + 8);
        for (var i = 0; i < value.Length; i++)
        {
            var current = value[i];
            if (char.IsUpper(current) && i > 0)
            {
                var previous = value[i - 1];
                var next = i + 1 < value.Length ? value[i + 1] : '\0';
                var afterLowerOrDigit = char.IsLower(previous) || char.IsDigit(previous);
                var beforeLower = char.IsLower(next);
                if (afterLowerOrDigit || beforeLower)
                    builder.Append('_');
            }

            var lower = char.ToLowerInvariant(current);
            builder.Append(lower);
        }

        return builder.ToString();
    }

    /// <summary>
    ///     Zamienia dowolny tekst na bezpieczny fragment nazwy katalogu lub pliku.
    /// </summary>
    /// <param name="value">Tekst źródłowy, np. nazwa modelu.</param>
    public static string SanitizeSegment(string value)
    {
        ArgumentNullException.ThrowIfNull(value);

        var trimmed = value.Trim();
        if (trimmed.Length == 0)
            return "_";

        var builder = new StringBuilder(trimmed.Length);
        foreach (var character in trimmed)
        {
            var isAllowed = char.IsLetterOrDigit(character) || character is '-' or '_' or '.';
            builder.Append(isAllowed ? character : '-');
        }

        return builder.ToString();
    }

    private static List<string> BuildSegments(LlmRecordingMetadata metadata)
    {
        var hostKindName = metadata.HostKind.ToString();
        var protocolVariantName = metadata.ProtocolVariant.ToString();
        var hostKind = ToSnakeCase(hostKindName);
        var protocolVariant = ToSnakeCase(protocolVariantName);
        var hostVersion = SanitizeSegment(metadata.HostVersion);
        var scenarioId = SanitizeSegment(metadata.ScenarioId.Value);
        var model = SanitizeSegment(metadata.Model.Value);

        return
        [
            hostKind,
            protocolVariant,
            hostVersion,
            scenarioId,
            model
        ];
    }

    private static string Combine(string rootDirectory, string relativePath)
    {
        var segments = relativePath.Split('/');
        var parts = new List<string>(segments.Length + 1) { rootDirectory };
        parts.AddRange(segments);
        var pathParts = parts.ToArray();
        return Path.Combine(pathParts);
    }
}
