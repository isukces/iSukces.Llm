using System;
using System.Collections.Generic;
using System.Linq;
using iSukces.Llm.Common.Schema;

namespace iSukces.Llm.Common.Hosts;

/// <summary>
///     Profil hosta LLM - opis kombinacji protokołu, adresów i potwierdzonych możliwości.
///     Różnice między hostami (format narzędzi, JSON Schema, uwierzytelnianie) są opisane
///     tutaj i w adapterach, a nie w modelu domenowym rozmowy.
/// </summary>
public sealed class LlmHostProfile
{
    /// <summary>
    ///     Tworzy profil hosta. Używane przez wbudowane profile oraz przez użytkowników
    ///     opisujących własnego hosta spoza listy obsługiwanych.
    /// </summary>
    public LlmHostProfile(
        LlmHostKind kind,
        string name,
        string defaultBaseAddress,
        LlmHostCapabilities capabilities,
        JSchemaFeatures schemaFeatures,
        string hostVersion,
        bool versionConfirmed,
        bool capabilitiesConfirmed,
        string notes)
    {
        Kind                  = kind;
        Name                  = name;
        DefaultBaseAddress    = defaultBaseAddress;
        Capabilities          = capabilities;
        SchemaFeatures        = schemaFeatures;
        HostVersion           = hostVersion;
        VersionConfirmed      = versionConfirmed;
        CapabilitiesConfirmed = capabilitiesConfirmed;
        Notes                 = notes;
    }

    /// <summary>
    ///     Rodzaj hosta.
    /// </summary>
    public LlmHostKind Kind { get; }

    /// <summary>
    ///     Nazwa hosta prezentowana użytkownikowi.
    /// </summary>
    public string Name { get; }

    /// <summary>
    ///     Domyślny adres bazowy hosta. Ścieżka adresu jest zachowywana przez transport.
    /// </summary>
    public string DefaultBaseAddress { get; }

    /// <summary>
    ///     Potwierdzone możliwości hosta.
    /// </summary>
    public LlmHostCapabilities Capabilities { get; }

    /// <summary>
    ///     Cechy generatora schematów JSON wymagane przez hosta.
    /// </summary>
    public JSchemaFeatures SchemaFeatures { get; }

    /// <summary>
    ///     Wersja hosta, wobec której opisano profil.
    /// </summary>
    public string HostVersion { get; }

    /// <summary>
    ///     Informacja, czy wersja hosta została potwierdzona testem integracyjnym.
    ///     Brak potwierdzenia oznacza, że profil opisano na podstawie dokumentacji.
    /// </summary>
    public bool VersionConfirmed { get; }

    /// <summary>
    ///     Informacja, czy możliwości hosta zostały potwierdzone testem offline lub
    ///     integracyjnym. Brak potwierdzenia oznacza, że możliwości wynikają wyłącznie
    ///     z deklarowanej zgodności z API OpenAI.
    /// </summary>
    public bool CapabilitiesConfirmed { get; }

    /// <summary>
    ///     Ograniczenia hosta istotne dla użytkownika.
    /// </summary>
    public string Notes { get; }

    /// <summary>
    ///     Sprawdza, czy host udostępnia wskazaną możliwość.
    /// </summary>
    public bool Supports(LlmHostCapabilities capability)
    {
        return (Capabilities & capability) == capability;
    }

    /// <summary>
    ///     Zwraca listę potwierdzonych możliwości w postaci czytelnej.
    /// </summary>
    public IReadOnlyList<string> DescribeCapabilities()
    {
        return Enum.GetValues<LlmHostCapabilities>()
            .Where(x => x != LlmHostCapabilities.None && Supports(x))
            .Select(x => x.ToString())
            .ToArray();
    }

    /// <summary>
    ///     Zwraca listę możliwości, których host nie udostępnia.
    /// </summary>
    public IReadOnlyList<string> DescribeMissingCapabilities()
    {
        return Enum.GetValues<LlmHostCapabilities>()
            .Where(x => x != LlmHostCapabilities.None && !Supports(x))
            .Select(x => x.ToString())
            .ToArray();
    }

    public override string ToString()
    {
        return $"{Name} ({Kind})";
    }
}
