using Demo.Common;
using iSukces.Llm.Common;
using iSukces.Llm.Common.Domain;

namespace Demo.HelloWorld;

/// <summary>
///     Najprostsza rozmowa z modelem w modelu domenowym.
///     Host wybiera się argumentem <c>--host=rodzaj</c>, np. <c>--host=LmStudio</c>.
/// </summary>
internal static class Program
{
    public static async Task Main(string[] args)
    {
        DemoConfig.Configure(args);

        using var client = DemoConfig.CreateClient();
        var model = await DemoConfig.ResolveModelAsync(client);

        var conversation = new Conversation(new LlmModelId(model),
        [
            ConversationMessage.System("Jesteś ekspertem od literatury języka polskiego."),
            ConversationMessage.User("Napisz kilka zdań o Mickiewiczu")
        ]);

        Console.WriteLine("User:");
        Console.WriteLine(conversation.Messages[^1].Content);

        var response = await client.CallCompletionsAsync(conversation);
        var choice = response.Choices[0];

        if (choice.FinishReason.Kind == FinishReasonKind.Stop)
        {
            Console.WriteLine(choice.Message.Content);
            return;
        }

        Console.WriteLine("choice.FinishReason=" + choice.FinishReason);
    }
}
