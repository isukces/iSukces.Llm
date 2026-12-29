using Demo.Common;
using iSukces.Llm.Common;
using iSukces.Llm.Common.Domain;
using iSukces.Llm.Common.Tools.Execution;

namespace Demo.FunctionCall.QubicSquare;

/// <summary>
///     Cykl rozmowy z wywołaniem narzędzia pobierającego argumenty.
/// </summary>
internal static class Program
{
    public static async Task Main(string[] args)
    {
        Console.WriteLine("Inspirowane filmem https://www.youtube.com/watch?v=wONdGWr8684");
        DemoConfig.Configure(args);

        using var client = DemoConfig.CreateClient();
        var model = await DemoConfig.ResolveModelAsync(client);

        await QubicRootDemo(model, client);
    }

    private static async Task QubicRootDemo(string model, LlmClient client)
    {
        var spec = DemoTools.CubeRootSpec();
        var executor = new ToolExecutor([DemoTools.CubeRootHandler()]);

        var conversation = new Conversation(new LlmModelId(model),
        [
            ConversationMessage.System(DemoConfig.Sys),
            ConversationMessage.User("Oblicz pierwiastek sześcienny z 987654321")
        ])
        {
            Tools = [spec]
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
