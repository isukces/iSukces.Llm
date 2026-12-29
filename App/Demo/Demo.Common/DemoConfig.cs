using iSukces.Llm.Bielik;
using iSukces.Llm.Common;
using iSukces.Llm.Common.Hosts;

namespace Demo.Common;

/// <summary>
///     Konfiguracja przykładów. Pozwala wybrać hosta LLM (a wraz z nim protokół)
///     bez zmiany kodu przykładu.
/// </summary>
public static class DemoConfig
{
    /// <summary>
    ///     Adres bazowy hosta. Gdy nie został nadpisany, używany jest adres z profilu hosta.
    /// </summary>
    public static string ApiUrl { get; set; } = string.Empty;

    /// <summary>
    ///     Model rozmowy. Gdy nie został nadpisany, używany jest pierwszy model
    ///     udostępniany przez hosta.
    /// </summary>
    public static string Model { get; set; } = string.Empty;

    /// <summary>
    ///     Rodzaj hosta. Domyślnie Ollama w wariancie natywnym.
    /// </summary>
    public static LlmHostKind HostKind { get; set; } = LlmHostKind.Ollama;

    /// <summary>
    ///     Wariant serwera Bielik. Używany wyłącznie przez adapter Bielik.
    /// </summary>
    public static ServerType ServerType { get; set; } = ServerType.LmStudio;

    public const string WeaviateCollectionName = "EmailsMLWorkout";

    public const string Sys = "Jesteś asystentem o imieniu Tadeusz. Odpowiadasz krótko i celnie na pytania użytkownika.";

    /// <summary>
    ///     Profil wybranego hosta.
    /// </summary>
    public static LlmHostProfile HostProfile => LlmHostProfiles.Get(HostKind);

    /// <summary>
    ///     Tworzy klienta dla wybranego hosta. Protokół wynika z rodzaju hosta,
    ///     więc nie można połączyć hosta z protokołem, którego nie udostępnia.
    /// </summary>
    public static LlmClient CreateClient()
    {
        var profile = HostProfile;
        var protocol = LlmHostFactory.CreateProtocol(profile);

        var options = LlmClientOptions.ForAddress(string.IsNullOrWhiteSpace(ApiUrl)
            ? profile.DefaultBaseAddress
            : ApiUrl);

        var apiKey = Environment.GetEnvironmentVariable("LLM_API_KEY");
        if (!string.IsNullOrWhiteSpace(apiKey))
            options.ApiKey = apiKey;

        return new LlmClient(options, protocol);
    }

    /// <summary>
    ///     Uzupełnia konfigurację na podstawie argumentów wiersza poleceń.
    ///     Argumenty: <c>[adres] [model] [--host=rodzaj]</c>.
    /// </summary>
    public static void Configure(string[] args)
    {
        var positional = args.Where(x => !x.StartsWith("--", StringComparison.Ordinal)).ToArray();

        if (positional.Length > 0)
            ApiUrl = positional[0];

        if (positional.Length > 1)
            Model = positional[1];

        var host = args.FirstOrDefault(x => x.StartsWith("--host=", StringComparison.OrdinalIgnoreCase));
        if (host is not null)
            HostKind = Enum.Parse<LlmHostKind>(host["--host=".Length..], true);
    }

    /// <summary>
    ///     Zwraca model do użycia - z konfiguracji albo pierwszego modelu rozmawiającego
    ///     udostępnianego przez hosta. Modele przeznaczone wyłącznie do embeddingów
    ///     nie nadają się do rozmowy, więc są pomijane.
    /// </summary>
    public static async Task<string> ResolveModelAsync(LlmClient client)
    {
        if (!string.IsNullOrWhiteSpace(Model))
            return Model;

        var models = await client.GetModelsAsync();
        if (models.Count == 0)
            throw new InvalidOperationException("Host nie udostępnia żadnego modelu.");

        var chatModels = models.Where(x => x.Supports("completion")).ToArray();
        if (chatModels.Length > 0)
            return chatModels[0].Id;

        return models[0].Id;
    }
}
