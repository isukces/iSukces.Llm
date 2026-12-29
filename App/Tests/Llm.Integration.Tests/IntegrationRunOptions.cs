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
    ///     Nazwa zmiennej środowiskowej z identyfikatorem scenariusza.
    /// </summary>
    public const string ScenarioVariable = "LLM_TEST_SCENARIO";

    /// <summary>
    ///     Nazwa zmiennej środowiskowej wskazującej katalog magazynu nagrań.
    /// </summary>
    public const string RecordingsRootVariable = "LLM_TEST_RECORDINGS_ROOT";

    /// <summary>
    ///     Domyślny identyfikator scenariusza używany, gdy nie wskazano innego.
    /// </summary>
    public const string DefaultScenarioId = "default";

    /// <summary>
    ///     Tworzy konfigurację trybu pracy.
    /// </summary>
    /// <param name="mode">Tryb pracy.</param>
    /// <param name="hosts">Hosty objęte trybem; pusta lista oznacza wszystkie hosty.</param>
    /// <param name="scenarioId">Identyfikator scenariusza.</param>
    /// <param name="model">Model używany w testach, <c>null</c> oznacza model z konfiguracji hosta.</param>
    /// <param name="recordingsRoot">Katalog główny magazynu nagrań.</param>
    public IntegrationRunOptions(
        IntegrationRunMode mode,
        IReadOnlyList<LlmHostKind> hosts,
        string scenarioId,
        string? model,
        string recordingsRoot)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(scenarioId);
        ArgumentException.ThrowIfNullOrWhiteSpace(recordingsRoot);

        Mode          = mode;
        Hosts         = hosts;
        ScenarioId    = scenarioId;
        Model         = model;
        RecordingsRoot = recordingsRoot;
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
    ///     Identyfikator scenariusza, do którego należą nagrania.
    /// </summary>
    public string ScenarioId { get; }

    /// <summary>
    ///     Model używany w testach, <c>null</c> oznacza, że model wskazuje konfiguracja hosta.
    /// </summary>
    public string? Model { get; }

    /// <summary>
    ///     Katalog główny magazynu nagrań.
    /// </summary>
    public string RecordingsRoot { get; }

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
    ///     Tworzy konfigurację trybu pracy na podstawie zmiennych środowiskowych.
    /// </summary>
    public static IntegrationRunOptions FromEnvironment()
    {
        var mode = ParseMode(Environment.GetEnvironmentVariable(ModeVariable));
        var hosts = ParseHosts(Environment.GetEnvironmentVariable(ModeHostsVariable));
        var scenarioId = Environment.GetEnvironmentVariable(ScenarioVariable);
        if (string.IsNullOrWhiteSpace(scenarioId))
            scenarioId = DefaultScenarioId;

        var model = Environment.GetEnvironmentVariable("LLM_TEST_MODEL");
        var recordingsRoot = Environment.GetEnvironmentVariable(RecordingsRootVariable);
        if (string.IsNullOrWhiteSpace(recordingsRoot))
            recordingsRoot = DefaultRecordingsRoot();

        return new IntegrationRunOptions(mode, hosts, scenarioId, model, recordingsRoot);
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
}
