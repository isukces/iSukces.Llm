using Demo.Common;
using iSukces.Llm.Common;

namespace Demo.ListModels;

/// <summary>
///     Lista modeli udostępnianych przez wybranego hosta.
/// </summary>
internal static class Program
{
    public static async Task Main(string[] args)
    {
        DemoConfig.Configure(args);

        using var client = DemoConfig.CreateClient();
        var response = await client.GetModelsAsync();

        Console.WriteLine("Available models:");
        foreach (var model in response)
            Console.WriteLine(model.Id);
    }
}
