using System;

namespace iSukces.Llm.Common.Recordings;

/// <summary>
///     Wpis raportu świeżości opisujący jedno nagranie. Wpis łączy dwa niezależne
///     sygnały: wiek nagrania oraz zgodność deklaracji profilu hosta.
/// </summary>
public sealed class LlmRecordingFreshnessEntry
{
    /// <summary>
    ///     Tworzy wpis raportu świeżości.
    /// </summary>
    /// <param name="relativePath">Ścieżka względna pliku nagrania.</param>
    /// <param name="metadata">Metadane pozyskania nagrania.</param>
    /// <param name="age">Wiek nagrania względem momentu odniesienia.</param>
    /// <param name="level">Poziom świeżości nagrania.</param>
    /// <param name="declarationStatus">Zgodność deklaracji profilu hosta z nagraniem.</param>
    public LlmRecordingFreshnessEntry(
        string relativePath,
        LlmRecordingMetadata metadata,
        TimeSpan age,
        LlmRecordingFreshnessLevel level,
        LlmRecordingDeclarationStatus declarationStatus)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(relativePath);
        ArgumentNullException.ThrowIfNull(metadata);

        RelativePath      = relativePath;
        Metadata          = metadata;
        Age              = age;
        Level            = level;
        DeclarationStatus = declarationStatus;
    }

    /// <summary>
    ///     Ścieżka względna pliku nagrania.
    /// </summary>
    public string RelativePath { get; }

    /// <summary>
    ///     Metadane pozyskania nagrania.
    /// </summary>
    public LlmRecordingMetadata Metadata { get; }

    /// <summary>
    ///     Wiek nagrania względem momentu odniesienia.
    /// </summary>
    public TimeSpan Age { get; }

    /// <summary>
    ///     Poziom świeżości nagrania.
    /// </summary>
    public LlmRecordingFreshnessLevel Level { get; }

    /// <summary>
    ///     Zgodność deklaracji profilu hosta z nagraniem.
    /// </summary>
    public LlmRecordingDeclarationStatus DeclarationStatus { get; }

    /// <summary>
    ///     Informuje, czy nagranie warto odświeżyć. Odświeżenie jest wskazane, gdy
    ///     nagranie jest przeterminowane albo powstało wobec innej wersji hosta niż ta,
    ///     którą opisuje profil.
    /// </summary>
    public bool RequiresRefresh =>
        Level == LlmRecordingFreshnessLevel.Stale
        || DeclarationStatus == LlmRecordingDeclarationStatus.VersionMismatch;
}
