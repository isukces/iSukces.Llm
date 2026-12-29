using System.Text;
using Demo.Common;
using iSukces.Llm.Common;
using iSukces.Llm.Common.Domain;
using iSukces.Llm.Common.Embeddings;
using Weaviate.Client;
using Weaviate.Client.Models;

namespace Demo.Rag;

/// <summary>
///     Rozmowa z kontekstem pobranym z bazy wektorowej.
/// </summary>
internal static class Program
{
    public static async Task Main(string[] args)
    {
        DemoConfig.Configure(args);

        using var client = DemoConfig.CreateClient();
        var model = await DemoConfig.ResolveModelAsync(client);

        var question = "czym jest ruff?";
        Console.WriteLine("User:");
        Console.WriteLine(question);

        Console.WriteLine("--- Odpowiedź bez RAG");
        await Ask(question, model, client, []);

        var embedding = await CalculateEmbedding(question);
        var documents = await FindDocuments(embedding);
        Console.WriteLine("--- Odpowiedź z RAG");
        await Ask(question, model, client, documents);
        return;

        static async Task<float[]> CalculateEmbedding(string question)
        {
            var slConfig = SilverRetrieverConfig.GetDemo();
            using var emb = new EmbeddingCalculator(slConfig.OpenAiBaseUrl, slConfig.ApiKey)
            {
                EmbeddingModel = slConfig.EmbeddingModel
            };
            var embedding = await emb.CalculateEmbedding($"Pytanie:{question}");
            return embedding;
        }

        static async Task<DocumentInfo[]> FindDocuments(float[] embedding)
        {
            var config = WeaviateConfig.GetDemo();
            using var weaviateClient = await WeaviateClientBuilder.Custom(
                    restEndpoint: config.GetRestHost(),
                    restPort: config.GetRestPort(),
                    grpcEndpoint: config.GetGrpcHost(),
                    grpcPort: config.GetGrpcPort(),
                    useSsl: config.UseSsl
                )
                .BuildAsync();
            var collection = weaviateClient.Collections[DemoConfig.WeaviateCollectionName];

            var queryResults = await collection.Query.NearVector(
                embedding,
                limit: 2,
                returnMetadata: new MetadataQuery(MetadataOptions.Distance));

            var documents = queryResults
                .Select(r => new DocumentInfo(r.Properties["text"].ToString(), r.Metadata.Distance ?? double.NaN))
                .ToArray();
            return documents;
        }

        static async Task Ask(string question, string model, LlmClient client, DocumentInfo[] documents)
        {
            if (documents.Length > 0)
            {
                var sb = new StringBuilder();
                sb.AppendLine("Odpowiedz na pytanie używając poniższych dokumentów:");
                sb.AppendLine($"Pytanie: {question}");
                for (var idx = 0; idx < documents.Length; idx++)
                {
                    var hint = documents[idx];
                    sb.AppendLine($"<dokument {idx + 1}>{hint.Text}</dokument {idx + 1}>");
                }

                question = sb.ToString();
            }

            var conversation = new Conversation(new LlmModelId(model),
            [
                ConversationMessage.System("Jesteś ekspertem od analizy dokumentacji i wyjaśniania definicji"),
                ConversationMessage.User(question)
            ]);

            var response = await client.CallCompletionsAsync(conversation);
            var choice = response.Choices[0];

            if (choice.FinishReason.Kind != FinishReasonKind.Stop)
                throw new InvalidOperationException("Nieznana przyczyna zakończenia " + choice.FinishReason);
            Console.WriteLine(choice.Message.Content);
        }
    }
}
