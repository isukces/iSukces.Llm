using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using iSukces.Llm.Common;
using iSukces.Llm.Common.Hosts;
using iSukces.Llm.Common.Recordings;

namespace Llm.Integration.Tests;

/// <summary>
///     Konfiguracja testów integracyjnych. Testy uruchamiają się wyłącznie wtedy, gdy
///     wskazano hosta - domyślnie Ollama na lokalnym porcie 11434. Pozostałe hosty
///     (LM Studio, Jan, llama.cpp, OpenAI) wymagają jawnego ustawienia zmiennych
///     środowiskowych.
/// </summary>
public static class IntegrationSettings
{
    /// <summary>
    ///     Nazwa zmiennej środowiskowej wybierającej rodzaj hosta.
    /// </summary>
    public const string HostVariable = "LLM_TEST_HOST";

    /// <summary>
    ///     Nazwa zmiennej środowiskowej z adresem bazowym hosta.
    /// </summary>
    public const string BaseAddressVariable = "LLM_TEST_BASE_URL";

    /// <summary>
    ///     Nazwa zmiennej środowiskowej z modelem używanym w testach.
    /// </summary>
    public const string ModelVariable = "LLM_TEST_MODEL";

    /// <summary>
    ///     Nazwa zmiennej środowiskowej z tokenem uwierzytelniającym.
    /// </summary>
    public const string ApiKeyVariable = "LLM_TEST_API_KEY";

    /// <summary>
    ///     Rodzaj hosta używany w testach. Domyślnie Ollama (natywny protokół).
    /// </summary>
    public static LlmHostKind HostKind => ParseHostKind(Environment.GetEnvironmentVariable(HostVariable));

    /// <summary>
    ///     Konfiguracja trybu pracy testów integracyjnych.
    /// </summary>
    public static IntegrationRunOptions RunOptions { get; } = IntegrationRunOptions.FromEnvironment();

    /// <summary>
    ///     Tryb pracy obowiązujący dla wybranego hosta.
    /// </summary>
    public static IntegrationRunMode RunMode => RunOptions.EffectiveMode(HostKind);

    /// <summary>
    ///     Adres bazowy hosta. Domyślnie adres z profilu wybranego hosta.
    /// </summary>
    public static string BaseAddress
    {
        get
        {
            var value = Environment.GetEnvironmentVariable(BaseAddressVariable);
            if (!string.IsNullOrWhiteSpace(value))
                return value;

            return LlmHostProfiles.Get(HostKind).DefaultBaseAddress;
        }
    }

    /// <summary>
    ///     Model używany w testach. Domyślnie pierwszy model udostępniany przez hosta.
    /// </summary>
    public static string? Model => RunOptions.Model ?? Environment.GetEnvironmentVariable(ModelVariable);

    /// <summary>
    ///     Token uwierzytelniający. Brak tokenu oznacza brak nagłówka <c>Authorization</c>.
    /// </summary>
    public static string? ApiKey => Environment.GetEnvironmentVariable(ApiKeyVariable);

    /// <summary>
    ///     Tworzy klienta dla wybranego hosta. Protokół wynika z rodzaju hosta,
    ///     więc nie można połączyć hosta z protokołem, którego nie udostępnia.
    ///     Warstwa transportu zależy od trybu pracy - odtwarzanie, nagrywanie
    ///     albo wykonanie realne.
    /// </summary>
    public static LlmClient CreateClient()
    {
        var profile = LlmHostProfiles.Get(HostKind);
        var protocol = LlmHostFactory.CreateProtocol(profile);

        var options = LlmClientOptions.ForAddress(BaseAddress);
        options.Timeout = TimeSpan.FromMinutes(5);

        var apiKey = ApiKey;
        if (!string.IsNullOrWhiteSpace(apiKey))
            options.ApiKey = apiKey;

        var transport = CreateTransport();
        return new LlmClient(options, protocol, transport, ownsTransport: true);
    }

    /// <summary>
    ///     Tworzy warstwę transportu właściwą dla bieżącego trybu pracy.
    /// </summary>
    public static ILlmTransport CreateTransport()
    {
        var mode = RunMode;
        if (mode == IntegrationRunMode.Live)
            return new HttpLlmTransport(CreateHttpClient(), ownsHttpClient: true);

        var store = new LlmRecordingStore(RunOptions.RecordingsRoot);
        if (mode == IntegrationRunMode.Replay)
            return new ReplayLlmTransport(store, HostKind, RunOptions.ScenarioId);

        var inner = new HttpLlmTransport(CreateHttpClient(), ownsHttpClient: true);
        return new RecordingLlmTransport(inner, store, HostKind, RunOptions.ScenarioId);
    }

    private static HttpClient CreateHttpClient()
    {
        return new HttpClient
        {
            BaseAddress = new Uri(BaseAddress, UriKind.Absolute),
            // Limit czasu obsługuje transport (pozwala odróżnić timeout od anulowania
            // przez użytkownika), więc wewnętrzny limit klienta HTTP zostaje wyłączony.
            Timeout = Timeout.InfiniteTimeSpan
        };
    }

    /// <summary>
    ///     Sprawdza, czy host odpowiada. Zwraca <c>null</c>, gdy host jest dostępny,
    ///     a w przeciwnym razie opis przyczyny pominięcia testu. W trybie odtwarzania
    ///     host nie musi być uruchomiony - wystarczy, że istnieje nagranie.
    /// </summary>
    public static async Task<string?> CheckAvailabilityAsync()
    {
        if (RunMode == IntegrationRunMode.Replay)
            return null;

        try
        {
            using var client = CreateClient();
            var models = await client.GetModelsAsync(CancellationToken.None);
            return models.Count == 0 ? "Host nie udostępnia żadnego modelu." : null;
        }
        catch (Exception exception)
        {
            return $"Host nie jest dostępny: {exception.Message}";
        }
    }

    /// <summary>
    ///     Liczba ponowień żądania, gdy host zwróci błąd wewnętrzny. Niektóre hosty
    ///     potrafią zakończyć się błędem przy pierwszym żądaniu po restarcie.
    /// </summary>
    public const int RetryCount = 2;

    /// <summary>
    ///     Wykonuje operację na kliencie, powtarzając ją przy błędzie wewnętrznym hosta.
    ///     Błędy klienta (4xx) nie są powtarzane - oznaczają błąd w żądaniu.
    /// </summary>
    public static async Task<T> ExecuteWithRetryAsync<T>(Func<LlmClient, Task<T>> operation)
    {
        ArgumentNullException.ThrowIfNull(operation);

        for (var attempt = 0; ; attempt++)
        {
            using var client = CreateClient();

            try
            {
                return await operation(client).ConfigureAwait(false);
            }
            catch (LlmTransportException exception) when (
                attempt < RetryCount && exception.StatusCode == HttpStatusCode.InternalServerError)
            {
                // Host nie jest gotowy - czekamy i próbujemy ponownie.
                await Task.Delay(TimeSpan.FromSeconds(2)).ConfigureAwait(false);
            }
        }
    }

    /// <summary>
    ///     Zwraca model do testów - z konfiguracji albo pierwszego modelu rozmawiającego
    ///     udostępnianego przez hosta. Modele przeznaczone wyłącznie do embeddingów
    ///     nie nadają się do rozmowy, więc są pomijane.
    /// </summary>
    public static async Task<string> ResolveModelAsync()
    {
        var configured = Model;
        if (!string.IsNullOrWhiteSpace(configured))
            return configured;

        if (RunMode == IntegrationRunMode.Replay)
            return IntegrationRecordingMetadataFactory.UnknownModel;

        using var client = CreateClient();
        var models = await client.GetModelsAsync(CancellationToken.None);
        if (models.Count == 0)
            throw new InvalidOperationException("Host nie udostępnia żadnego modelu.");

        var chatModels = models.Where(x => x.Supports("completion")).ToArray();
        if (chatModels.Length > 0)
            return chatModels[0].Id;

        return models[0].Id;
    }

    private static LlmHostKind ParseHostKind(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return LlmHostKind.Ollama;

        if (Enum.TryParse<LlmHostKind>(value, true, out var kind))
            return kind;

        throw new InvalidOperationException($"Nieznany rodzaj hosta: {value}");
    }
}
