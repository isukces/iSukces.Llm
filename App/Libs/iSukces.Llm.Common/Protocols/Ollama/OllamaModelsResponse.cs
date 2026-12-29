using System.Collections.Generic;
using System.Linq;

namespace iSukces.Llm.Common.Protocols.Ollama;

/// <summary>
///     Odpowiedź listy modeli w natywnym formacie Ollama (GET /api/tags).
///     Ollama zwraca tablicę <c>models</c>, a nie obiekt <c>data</c> jak API OpenAI.
/// </summary>
internal sealed class OllamaModelsResponse
{
    public OllamaModel[] Models { get; set; } = [];

    /// <summary>
    ///     Buduje listę modeli w dotychczasowym formacie.
    /// </summary>
    public List<LlmModel> ToModelList()
    {
        return Models.Select(x => new LlmModel
            {
                Id           = x.Name,
                Object       = "model",
                OwnedBy      = x.Details?.Family ?? string.Empty,
                Capabilities = x.Capabilities ?? []
            })
            .ToList();
    }
}

/// <summary>
///     Opis modelu w natywnym formacie Ollama.
/// </summary>
internal sealed class OllamaModel
{
    public string         Name       { get; set; } = string.Empty;
    public string         Model      { get; set; } = string.Empty;
    public string         ModifiedAt { get; set; } = string.Empty;
    public long           Size       { get; set; }
    public string         Digest     { get; set; } = string.Empty;
    public OllamaDetails? Details    { get; set; }

    /// <summary>
    ///     Możliwości modelu, np. <c>completion</c>, <c>tools</c>, <c>embedding</c>.
    ///     Pole pojawiło się w API Ollama w wersji 0.5.x.
    /// </summary>
    public string[]? Capabilities { get; set; }
}

/// <summary>
///     Szczegóły modelu w natywnym formacie Ollama.
/// </summary>
internal sealed class OllamaDetails
{
    public string Format           { get; set; } = string.Empty;
    public string Family           { get; set; } = string.Empty;
    public string ParameterSize    { get; set; } = string.Empty;
    public string QuantizationLevel { get; set; } = string.Empty;
}
