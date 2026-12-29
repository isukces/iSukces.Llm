using Demo.Common;
using iSukces.Llm.Common;
using iSukces.Llm.Common.Domain;
using iSukces.Llm.Common.Hosts;

namespace Demo.Host.HelloWorld;

/// <summary>
///     Przykład rozmowy z modelem niezależny od protokołu transportowego.
///     Host (a wraz z nim protokół) wybiera się jednym argumentem, np.:
///     <c>--host=Ollama</c>, <c>--host=LmStudio</c>, <c>--host=OpenAi</c>.
///     Adres bazowy i model można nadpisać argumentami pozycyjnymi.
/// </summary>
internal static class Program
{
    public static async Task Main(string[] args)
    {
        DemoConfig.Configure(args);

        var profile = DemoConfig.HostProfile;
        var address = string.IsNullOrWhiteSpace(DemoConfig.ApiUrl)
            ? profile.DefaultBaseAddress
            : DemoConfig.ApiUrl;

        Console.WriteLine($"Host: {profile.Name} ({profile.Kind})");
        Console.WriteLine($"Adres: {address}");
        Console.WriteLine($"Możliwości: {string.Join(", ", profile.DescribeCapabilities())}");

        using var client = DemoConfig.CreateClient();

        var model = await DemoConfig.ResolveModelAsync(client);
        Console.WriteLine($"Model: {model}");

        var conversation = new Conversation(new LlmModelId(model),
        [
            ConversationMessage.System(DemoConfig.Sys),
            ConversationMessage.User("Napisz kilka zdań o Mickiewiczu")
        ]);

        var response = await client.CallCompletionsAsync(conversation);

        foreach (var choice in response.Choices)
        {
            Console.WriteLine("Assistant:");
            Console.WriteLine(choice.Message.Content);
            Console.WriteLine("Finish reason: " + choice.FinishReason);
        }
    }
}
