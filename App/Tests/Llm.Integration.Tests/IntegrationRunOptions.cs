using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using iSukces.Llm.Common.Hosts;

namespace Llm.Integration.Tests;

/// <summary>
///     Konfiguracja trybu pracy testów integracyjnych. Obiekt zastępuje dotychczasowe
///     rozproszone zmienne środowiskowe, ale wartości domyślne nadal pochodzą ze
///     środowiska, żeby nie psuć dotychczasowego sposobu uruchamiania testów.
/// </summary>
public sealed class IntegrationRunOptions
{
    /// <summary>
    ///     Nazwa zmiennej środowiskowej wybierającej tryb pracy.
    /// </summary>
    public const string ModeVariable = "LLM_TEST_MODE";

    /// <summary>
    ///     Nazwa zmiennej środowiskowej z listą hostów objętych trybem.
    /// </summary>
    public const string ModeHostsVariable = "LLM_TEST_MODE_HOSTS";

    /// <summary>
    ///     Nazwa zmiennej środowiskowej z listą scenariuszy objętych przebiegiem.
    /// </summary>
    public const string ScenariosVariable = "LLM_TEST_SCENARIOS";

    /// <summary>
    ///     Nazwa zmiennej środowiskowej z modelem używanym w testach.
    /// </summary>
    public const string ModelVariable = "LLM_TEST_MODEL";

    /// <summary>
    ///     Nazwa zmiennej środowiskowej wskazującej katalog magazynu nagrań.
    /// </summary>
    public const string RecordingsRootVariable = "LLM_TEST_RECORDINGS_ROOT";

    /// <summary>
    ///     Nazwa zmiennej środowiskowej wskazującej alias modelu używany w testach.
    /// </summary>
    public const string ModelAliasVariable = "LLM_TEST_MODEL_ALIAS";

    /// <summary>
    ///     Domyślny identyfikator scenariusza używany, gdy nie wskazano innego.
    /// </summary>
    public const string DefaultScenarioId = "default";

    /// <summary>
    ///     Tworzy konfigurację trybu pracy.
    /// </summary>
    /// <param name="mode">Tryb pracy.</param>
    /// <param name="hosts">Hosty objęte trybem; pusta lista oznacza wszystkie hosty.</param>
    /// <param name="scenarios">Scenariusze objęte przebiegiem; pusta lista oznacza wszystkie scenariusze.</param>
    /// <param name="model">Model używany w testach, <c>null</c> oznacza model z konfiguracji hosta.</param>
    /// <param name="recordingsRoot">Katalog główny magazynu nagrań.</param>
    /// <param name="modelAlias">Alias modelu używany w testach, <c>null</c> oznacza brak aliasu.</param>
    public IntegrationRunOptions(
        IntegrationRunMode mode,
        IReadOnlyList<LlmHostKind> hosts,
        IReadOnlyList<string> scenarios,
        string? model,
        string recordingsRoot,
        string? modelAlias = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(recordingsRoot);

        Mode           = mode;
        Hosts          = hosts;
        Scenarios      = scenarios;
        Model          = model;
        RecordingsRoot = recordingsRoot;
        ModelAlias     = modelAlias;
    }

    /// <summary>
    ///     Tryb pracy.
    /// </summary>
    public IntegrationRunMode Mode { get; }

    /// <summary>
    ///     Hosty objęte trybem. Pusta lista oznacza, że tryb dotyczy wszystkich hostów.
    /// </summary>
    public IReadOnlyList<LlmHostKind> Hosts { get; }

    /// <summary>
    ///     Scenariusze objęte przebiegiem. Pusta lista oznacza, że przebieg obejmuje
    ///     wszystkie scenariusze.
    /// </summary>
    public IReadOnlyList<string> Scenarios { get; }

    /// <summary>
    ///     Model używany w testach, <c>null</c> oznacza, że model wskazuje konfiguracja hosta.
    /// </summary>
    public string? Model { get; }

    /// <summary>
    ///     Katalog główny magazynu nagrań.
    /// </summary>
    public string RecordingsRoot { get; }

    /// <summary>
    ///     Alias modelu używany w testach. Alias jest stabilną nazwą logiczną,
    ///     dzięki czemu zniknięcie modelu u dostawcy nie psuje testów.
    /// </summary>
    public string? ModelAlias { get; }

    /// <summary>
    ///     Wyznacza tryb pracy obowiązujący dla wskazanego hosta. Hosty spoza listy
    ///     pracują w trybie realnym, więc odtwarzanie jednego hosta nie blokuje testów
    ///     na żywo dla pozostałych.
    /// </summary>
    /// <param name="hostKind">Rodzaj hosta.</param>
    public IntegrationRunMode EffectiveMode(LlmHostKind hostKind)
    {
        if (Mode == IntegrationRunMode.Live)
            return IntegrationRunMode.Live;

        if (Hosts.Count == 0 || Hosts.Contains(hostKind))
            return Mode;

        return IntegrationRunMode.Live;
    }

    /// <summary>
    ///     Sprawdza, czy scenariusz jest objęty przebiegiem.
    /// </summary>
    /// <param name="scenarioId">Identyfikator scenariusza.</param>
    public bool IsScenarioEnabled(string scenarioId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(scenarioId);

        if (Scenarios.Count == 0)
            return true;

        return Scenarios.Contains(scenarioId, StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>
    ///     Tworzy konfigurację trybu pracy na podstawie zmiennych środowiskowych.
    /// </summary>
    public static IntegrationRunOptions FromEnvironment()
    {
        var mode = ParseMode(EnvironmentOverride.GetEnvironmentVariable(ModeVariable));
        var hosts = ParseHosts(EnvironmentOverride.GetEnvironmentVariable(ModeHostsVariable));
        var scenarios = ParseScenarios(EnvironmentOverride.GetEnvironmentVariable(ScenariosVariable));
        var model = EnvironmentOverride.GetEnvironmentVariable(ModelVariable);
        var modelAlias = EnvironmentOverride.GetEnvironmentVariable(ModelAliasVariable);

        var recordingsRoot = EnvironmentOverride.GetEnvironmentVariable(RecordingsRootVariable);
        if (string.IsNullOrWhiteSpace(recordingsRoot))
            recordingsRoot = DefaultRecordingsRoot();

        return new IntegrationRunOptions(mode, hosts, scenarios, model, recordingsRoot, modelAlias);
    }

    /// <summary>
    ///     Domyślny katalog magazynu nagrań - katalog <c>Recordings</c> obok projektu testowego.
    /// </summary>
    public static string DefaultRecordingsRoot()
    {
        var baseDirectory = AppContext.BaseDirectory;
        var parentDirectory = Directory.GetParent(baseDirectory);
        var projectDirectory = parentDirectory?.Parent?.FullName;
        var root = projectDirectory ?? baseDirectory;
        return Path.Combine(root, "Recordings");
    }

    private static IntegrationRunMode ParseMode(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return IntegrationRunMode.Live;

        if (Enum.TryParse<IntegrationRunMode>(value, true, out var mode))
            return mode;

        throw new InvalidOperationException($"Nieznany tryb pracy testów integracyjnych: {value}");
    }

    private static IReadOnlyList<LlmHostKind> ParseHosts(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return [];

        var hosts = new List<LlmHostKind>();
        var parts = value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        foreach (var part in parts)
        {
            if (Enum.TryParse<LlmHostKind>(part, true, out var kind))
            {
                hosts.Add(kind);
                continue;
            }

            throw new InvalidOperationException($"Nieznany rodzaj hosta w zmiennej {ModeHostsVariable}: {part}");
        }

        return hosts;
    }

    private static IReadOnlyList<string> ParseScenarios(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return [];

        var parts = value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return parts.ToArray();
    }
}
