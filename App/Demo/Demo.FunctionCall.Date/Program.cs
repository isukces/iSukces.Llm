using Demo.Common;
using iSukces.Llm.Common;
using iSukces.Llm.Common.Domain;
using iSukces.Llm.Common.Tools.Execution;

namespace Demo.FunctionCall.Date;

/// <summary>
///     Cykl rozmowy z wywołaniem narzędzia w modelu domenowym.
///     Definicja narzędzia (<see cref="ToolSpec" />) jest oddzielona od mechanizmu
///     jego wykonania (<see cref="ToolExecutor" />).
/// </summary>
internal static class Program
{
    public static async Task Main(string[] args)
    {
        Console.WriteLine("Inspirowane filmem https://www.youtube.com/watch?v=wONdGWr8684");
        DemoConfig.Configure(args);

        using var client = DemoConfig.CreateClient();
        var model = await DemoConfig.ResolveModelAsync(client);

        await GetDateDemo(model, client);
    }

    private static async Task GetDateDemo(string model, LlmClient client)
    {
        var spec = DemoTools.GetDateSpec();
        var executor = new ToolExecutor([DemoTools.GetDateHandler()]);

        var conversation = new Conversation(new LlmModelId(model),
        [
            ConversationMessage.System(DemoConfig.Sys),
            ConversationMessage.User("Jaki dzień był przedwczoraj?")
        ])
        {
            Tools      = [spec],
            Temperature = 0.1
        };

        Console.WriteLine("User:");
        Console.WriteLine(conversation.Messages[^1].Content);

        var response = await client.CallCompletionsAsync(conversation);
        var choice = response.Choices[0];

        if (choice.FinishReason.Kind == FinishReasonKind.Stop)
        {
            Console.WriteLine(choice.Message.Content);
            return;
        }

        if (choice.FinishReason.Kind == FinishReasonKind.ToolCalls)
        {
            // Treść asystenta bywa pusta przy wywołaniu narzędzia - usuwamy ją,
            // bo inaczej model wpada w pętlę odpowiedzi na to samo pytanie.
            var assistant = new AssistantMessage(string.Empty, choice.Message.ToolCalls);
            conversation = conversation.Append(assistant);

            foreach (var result in executor.ExecuteMessages(assistant))
                conversation = conversation.Append(result);

            response = await client.CallCompletionsAsync(conversation);
            choice = response.Choices[0];
        }

        Console.WriteLine("Agent:");
        Console.WriteLine(choice.Message.Content);
    }
}
