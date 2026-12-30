using System;
using iSukces.Llm.Common.Hosts;

namespace Llm.Integration.Tests;

/// <summary>
///     Konfiguracja pojedynczego hosta używanego w testach integracyjnych. Opisuje
///     adres bazowy i token uwierzytelniający, ale nie decyduje o trybie pracy -
///     tryb jest właściwością całego przebiegu, nie hosta.
/// </summary>
public sealed class IntegrationHostConfiguration
{
    /// <summary>
    ///     Tworzy konfigurację hosta.
    /// </summary>
    /// <param name="kind">Rodzaj hosta.</param>
    /// <param name="baseAddress">Adres bazowy hosta.</param>
    /// <param name="apiKey">Token uwierzytelniający, <c>null</c> oznacza brak tokenu.</param>
    public IntegrationHostConfiguration(
        LlmHostKind kind,
        string baseAddress,
        string? apiKey = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(baseAddress);

        Kind        = kind;
        BaseAddress = baseAddress;
        ApiKey      = apiKey;
    }

    /// <summary>
    ///     Rodzaj hosta.
    /// </summary>
    public LlmHostKind Kind { get; }

    /// <summary>
    ///     Adres bazowy hosta.
    /// </summary>
    public string BaseAddress { get; }

    /// <summary>
    ///     Token uwierzytelniający. Brak tokenu oznacza brak nagłówka <c>Authorization</c>.
    /// </summary>
    public string? ApiKey { get; }

    /// <summary>
    ///     Tworzy konfigurację hosta na podstawie zmiennych środowiskowych.
    /// </summary>
    /// <param name="kind">Rodzaj hosta.</param>
    /// <param name="baseAddressVariable">Nazwa zmiennej z adresem bazowym.</param>
    /// <param name="apiKeyVariable">Nazwa zmiennej z tokenem uwierzytelniającym.</param>
    public static IntegrationHostConfiguration FromEnvironment(
        LlmHostKind kind,
        string baseAddressVariable,
        string apiKeyVariable)
    {
        var baseAddress = EnvironmentOverride.GetEnvironmentVariable(baseAddressVariable);
        if (string.IsNullOrWhiteSpace(baseAddress))
            baseAddress = LlmHostProfiles.Get(kind).DefaultBaseAddress;

        var apiKey = EnvironmentOverride.GetEnvironmentVariable(apiKeyVariable);

        return new IntegrationHostConfiguration(kind, baseAddress, apiKey);
    }
}
