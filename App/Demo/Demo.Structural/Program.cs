using Demo.Common;
using Demo.Structural.Model;
using iSukces.Llm.Common;
using iSukces.Llm.Common.Domain;
using iSukces.Llm.Common.Schema;
using Newtonsoft.Json;

namespace Demo.Structural;

/// <summary>
///     Odpowiedź strukturalna - model zwraca obiekt JSON zgodny ze schematem.
///     Schemat jest generowany przez generator schematów, a sposób jego przekazania
///     do hosta zależy od protokołu.
/// </summary>
internal static class Program
{
    public static async Task Main(string[] args)
    {
        // na podstawie // https://www.youtube.com/watch?v=Q9U3NUgCLt0
        DemoConfig.Configure(args);

        using var client = DemoConfig.CreateClient();
        var model = await DemoConfig.ResolveModelAsync(client);

        var profile = DemoConfig.HostProfile;

        var schema = SimpleJsonSchemaBuilder
            .Create<Recipe>()
            .Include<Ingredient>()
            .Build(profile.SchemaFeatures);

        var conversation = new Conversation(new LlmModelId(model),
        [
            ConversationMessage.System(SampleData.SystemPrompt),
            ConversationMessage.User(SampleData.Krokiety)
        ])
        {
            ResponseFormat = new ResponseFormat(schema),
            Temperature    = 0
        };

        var response = await client.CallCompletionsAsync(conversation);
        var choice = response.Choices[0];

        if (choice.FinishReason.Kind == FinishReasonKind.Stop)
        {
            var content = choice.Message.Content;
            Console.WriteLine(content);

            var recipe        = JsonConvert.DeserializeObject<Recipe>(content, LlmJsonUtils.CreateSettings());
            var wellFormatted = JsonConvert.SerializeObject(recipe, LlmJsonUtils.CreateSettings(Formatting.Indented));
            Console.WriteLine(wellFormatted);

            Console.WriteLine(recipe.Ingredients.Count + " ingredients");
            Console.WriteLine(recipe.Steps.Count + " steps");
            return;
        }

        Console.WriteLine("choice.FinishReason=" + choice.FinishReason);
    }
}
