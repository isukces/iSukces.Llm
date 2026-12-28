using Demo.Common;
using iSukces.Llm.Bielik;
using iSukces.Llm.Common;
using iSukces.Llm.Common.Tools.Execution;

namespace Demo.FunctionCall.QubicSquare;

internal static class Program
{
    public static async Task Main(string[] args)
    {
        Console.WriteLine("Inspirowane filmem https://www.youtube.com/watch?v=wONdGWr8684");
        var protocol = new BielikProtocol();
        var client   = new LlmClient(DemoConfig.ApiUrl, protocol);
        await QubicRootDemo(DemoConfig.Model, client, protocol);
    }

    private static async Task QubicRootDemo(string model, LlmClient client, BielikProtocol protocol)
    {
        var request = new ChatRequest
        {
            Model = model,
            Messages =
            [
                ChatMessage.System(DemoConfig.Sys),
                ChatMessage.User("Oblicz pierwiastek sześcienny z 987654321")
            ]
            // ToolChoice = ToolChoice.Auto - teraz to jest domyślne
        };
        request.Tools.Add(DemoTools.CubeRoot());

        Console.WriteLine("User:");
        Console.WriteLine(request.Messages[^1].Content);

        var obj    = await client.CallCompletions(request);
        var choice = obj.Choices[0];

        if (choice.FinishReason == AiFinishReason.Stop)
        {
            Console.WriteLine(choice.Message.Content);
            return;
        }

        if (choice.FinishReason == AiFinishReason.ToolsCall)
        {
            choice.Message.Content = "";
            request.AppendMessage(choice.Message);

            // Mechanizm wykonania jest wydzielony od definicji narzędzia.
            var executor = LegacyToolExecutor.FromTools(request.Tools);
            var results  = LegacyToolExecutor.Execute(executor, choice.Message.ToolCalls);
            foreach (var result in results)
                request.AppendMessage(result);

            obj    = await client.CallCompletions(request);
            choice = obj.Choices[0];
        }

        Console.WriteLine("Agent:");
        Console.WriteLine(choice.Message.Content);
    }
}