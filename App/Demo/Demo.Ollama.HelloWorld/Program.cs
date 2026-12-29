using iSukces.Llm.Common;
using iSukces.Llm.Common.Domain;
using iSukces.Llm.Common.Hosts;
using iSukces.Llm.Common.Protocols.Ollama;
using iSukces.Llm.Common.Protocols.OpenAi;

namespace Demo.Ollama.HelloWorld;

/// <summary>
///     Przykład rozmowy z modelem uruchomionym w Ollama. Pokazuje oba warianty
///     połączenia z tym samym hostem:
///     - natywny protokół Ollama (<c>/api/chat</c>, <c>/api/tags</c>),
///     - wariant zgodny z API OpenAI (<c>/v1/chat/completions</c>, <c>/v1/models</c>).
///     Adres bazowy i model można nadpisać argumentami wiersza poleceń.
/// </summary>
internal static class Program
{
    private const string DefaultBaseAddress = "http://localhost:11434";
    private const string DefaultModel       = "llama3.2";

    public static async Task Main(string[] args)
    {
        var baseAddress = GetArgument(args, 0) ?? DefaultBaseAddress;
        var model       = GetArgument(args, 1) ?? DefaultModel;

        await RunNativeAsync(baseAddress, model);
        await RunOpenAiCompatibleAsync(baseAddress, model);
    }

    private static async Task RunNativeAsync(string baseAddress, string model)
    {
        Console.WriteLine("=== Wariant natywny Ollama ===");

        var protocol = new OllamaProtocol(LlmHostProfiles.Ollama);
        using var client = new LlmClient(LlmClientOptions.ForAddress(baseAddress), protocol);

        await PrintModelsAsync(client);

        var conversation = new Conversation(new LlmModelId(model),
        [
            ConversationMessage.System("Jesteś asystentem o imieniu Tadeusz. Odpowiadasz krótko i celnie."),
            ConversationMessage.User("Napisz kilka zdań o Mickiewiczu")
        ]);

        var response = await client.CallCompletionsAsync(conversation);
        PrintResponse(response);
    }

    private static async Task RunOpenAiCompatibleAsync(string baseAddress, string model)
    {
        Console.WriteLine();
        Console.WriteLine("=== Wariant zgodny z API OpenAI ===");

        var protocol = new OpenAiProtocol(LlmHostProfiles.OllamaOpenAiCompatible);
        using var client = new LlmClient(LlmClientOptions.ForAddress(baseAddress + "/v1"), protocol);

        await PrintModelsAsync(client);

        var conversation = new Conversation(new LlmModelId(model),
        [
            ConversationMessage.System("Jesteś asystentem o imieniu Tadeusz. Odpowiadasz krótko i celnie."),
            ConversationMessage.User("Napisz kilka zdań o Mickiewiczu")
        ]);

        var response = await client.CallCompletionsAsync(conversation);
        PrintResponse(response);
    }

    private static async Task PrintModelsAsync(LlmClient client)
    {
        try
        {
            var models = await client.GetModelsAsync();
            Console.WriteLine("Modele: " + string.Join(", ", models.Select(x => x.Id)));
        }
        catch (LlmTransportException ex)
        {
            Console.WriteLine("Nie udało się pobrać listy modeli: " + ex.Message);
        }
    }

    private static void PrintResponse(ConversationResponse response)
    {
        Console.WriteLine("Model: " + response.Model.Value);
        foreach (var choice in response.Choices)
        {
            Console.WriteLine("Assistant:");
            Console.WriteLine(choice.Message.Content);
            Console.WriteLine("Finish reason: " + choice.FinishReason);
        }
    }

    private static string? GetArgument(string[] args, int index)
    {
        if (args.Length <= index)
            return null;

        var value = args[index];
        return string.IsNullOrWhiteSpace(value) ? null : value;
    }
}
