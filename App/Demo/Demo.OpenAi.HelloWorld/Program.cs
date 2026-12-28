using iSukces.Llm.Common;
using iSukces.Llm.Common.Domain;
using iSukces.Llm.Common.Protocols.OpenAi;

namespace Demo.OpenAi.HelloWorld;

/// <summary>
///     Przykład rozmowy z modelem przez adapter protokołu OpenAI.
///     Adres bazowy i model można nadpisać argumentami wiersza poleceń.
/// </summary>
internal static class Program
{
    private const string DefaultBaseAddress = "https://api.openai.com/v1";
    private const string DefaultModel       = "gpt-4o-mini";

    public static async Task Main(string[] args)
    {
        var baseAddress = GetArgument(args, 0) ?? DefaultBaseAddress;
        var model       = GetArgument(args, 1) ?? DefaultModel;

        var protocol = new OpenAiProtocol();
        var options  = LlmClientOptions.ForAddress(baseAddress);

        // Token API przekazujemy przez zmienną środowiskową OPENAI_API_KEY.
        var apiKey = Environment.GetEnvironmentVariable("OPENAI_API_KEY");
        if (!string.IsNullOrWhiteSpace(apiKey))
            options.ApiKey = apiKey;

        using var client = new LlmClient(options, protocol);

        var conversation = new Conversation(new LlmModelId(model),
        [
            ConversationMessage.System("Jesteś asystentem o imieniu Tadeusz. Odpowiadasz krótko i celnie."),
            ConversationMessage.User("Napisz kilka zdań o Mickiewiczu")
        ]);

        var response = await client.CallCompletionsAsync(conversation);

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
