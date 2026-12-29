using System;
using System.Collections.Generic;
using System.Linq;
using iSukces.Llm.Common.Schema;

namespace iSukces.Llm.Common.Hosts;

/// <summary>
///     Rejestr profili hostów. Każdy profil opisuje jedną kombinację protokołu i adresów
///     wraz z potwierdzonymi możliwościami.
/// </summary>
public static class LlmHostProfiles
{
    /// <summary>
    ///     Profil hosta nieznanego, udostępniającego API zgodne z OpenAI.
    /// </summary>
    public static LlmHostProfile OpenAiCompatible { get; } = new(
        LlmHostKind.OpenAiCompatible,
        "Host zgodny z API OpenAI",
        "http://localhost:8000/v1",
        LlmHostCapabilities.Chat
        | LlmHostCapabilities.ModelsList
        | LlmHostCapabilities.Tools
        | LlmHostCapabilities.ToolChoice
        | LlmHostCapabilities.StructuredResponse
        | LlmHostCapabilities.Authentication
        | LlmHostCapabilities.Streaming,
        JSchemaFeatures.Default,
        "nieznana",
        false,
        false,
        "Wynikają z założenia o zgodności z API OpenAI. Wymaga potwierdzenia na konkretnym hoście. "
        + "Dla hosta nieznanego nie ograniczamy generatora schematów.");

    /// <summary>
    ///     Profil oficjalnego API OpenAI.
    /// </summary>
    public static LlmHostProfile OpenAi { get; } = new(
        LlmHostKind.OpenAi,
        "OpenAI",
        "https://api.openai.com/v1",
        LlmHostCapabilities.Chat
        | LlmHostCapabilities.ModelsList
        | LlmHostCapabilities.Tools
        | LlmHostCapabilities.ToolChoice
        | LlmHostCapabilities.StructuredResponse
        | LlmHostCapabilities.Authentication
        | LlmHostCapabilities.Streaming,
        JSchemaFeatures.DoNotUseReferences,
        "2026-12",
        false,
        true,
        "Zakres operacji potwierdzony w dokumentacji dostawcy (POST /v1/chat/completions, GET /v1/models).");

    /// <summary>
    ///     Profil LM Studio - lokalny serwer z API zgodnym z OpenAI.
    /// </summary>
    public static LlmHostProfile LmStudio { get; } = new(
        LlmHostKind.LmStudio,
        "LM Studio",
        "http://localhost:1234/v1",
        LlmHostCapabilities.Chat
        | LlmHostCapabilities.ModelsList
        | LlmHostCapabilities.Tools
        | LlmHostCapabilities.ToolChoice
        | LlmHostCapabilities.StructuredResponse
        | LlmHostCapabilities.Authentication
        | LlmHostCapabilities.Streaming,
        JSchemaFeatures.DoNotUseReferences,
        "0.3.x",
        false,
        true,
        "LM Studio nie akceptuje referencji $ref w schemacie odpowiedzi strukturalnej.");

    /// <summary>
    ///     Profil Ollama - natywny protokół API.
    /// </summary>
    public static LlmHostProfile Ollama { get; } = new(
        LlmHostKind.Ollama,
        "Ollama (natywny protokół)",
        "http://localhost:11434",
        LlmHostCapabilities.Chat
        | LlmHostCapabilities.ModelsList
        | LlmHostCapabilities.Tools
        | LlmHostCapabilities.StructuredResponse
        | LlmHostCapabilities.Authentication
        | LlmHostCapabilities.Streaming,
        JSchemaFeatures.Default,
        "0.40.26",
        true,
        true,
        "Natywne API nie przewiduje pola tool_choice. Odpowiedź strukturalna przekazywana jest w polu format. "
        + "Wersja potwierdzona testem integracyjnym.");

    /// <summary>
    ///     Profil Ollama - wariant API zgodnego z OpenAI.
    /// </summary>
    public static LlmHostProfile OllamaOpenAiCompatible { get; } = new(
        LlmHostKind.OllamaOpenAiCompatible,
        "Ollama (API zgodne z OpenAI)",
        "http://localhost:11434/v1",
        LlmHostCapabilities.Chat
        | LlmHostCapabilities.ModelsList
        | LlmHostCapabilities.Tools
        | LlmHostCapabilities.ToolChoice
        | LlmHostCapabilities.StructuredResponse
        | LlmHostCapabilities.Authentication
        | LlmHostCapabilities.Streaming,
        JSchemaFeatures.DoNotUseReferences,
        "0.40.26",
        true,
        false,
        "Wariant udostępniany pod prefiksem /v1. Różni się od natywnego API kształtem odpowiedzi. "
        + "Wersja potwierdzona testem integracyjnym, możliwości w tym wariancie - nie.");

    /// <summary>
    ///     Profil Jan - lokalny serwer z API zgodnym z OpenAI.
    /// </summary>
    public static LlmHostProfile Jan { get; } = new(
        LlmHostKind.Jan,
        "Jan",
        "http://localhost:1337/v1",
        LlmHostCapabilities.Chat
        | LlmHostCapabilities.ModelsList
        | LlmHostCapabilities.Tools
        | LlmHostCapabilities.ToolChoice
        | LlmHostCapabilities.StructuredResponse
        | LlmHostCapabilities.Authentication
        | LlmHostCapabilities.Streaming,
        JSchemaFeatures.DoNotUseReferences,
        "0.6.x",
        false,
        false,
        "Możliwości wynikają z deklarowanej zgodności z API OpenAI. Wymagają potwierdzenia na hoście.");

    /// <summary>
    ///     Profil llama.cpp - lokalny serwer z API zgodnym z OpenAI.
    /// </summary>
    public static LlmHostProfile LlamaCpp { get; } = new(
        LlmHostKind.LlamaCpp,
        "llama.cpp",
        "http://localhost:8080/v1",
        LlmHostCapabilities.Chat
        | LlmHostCapabilities.ModelsList
        | LlmHostCapabilities.Tools
        | LlmHostCapabilities.ToolChoice
        | LlmHostCapabilities.StructuredResponse
        | LlmHostCapabilities.Authentication
        | LlmHostCapabilities.Streaming,
        JSchemaFeatures.DoNotUseReferences,
        "build 6xxx",
        false,
        false,
        "Serwer llama.cpp udostępnia API zgodne z OpenAI. Wymagane potwierdzenie na hoście.");

    /// <summary>
    ///     Wszystkie zarejestrowane profile.
    /// </summary>
    public static IReadOnlyList<LlmHostProfile> All { get; } =
    [
        OpenAiCompatible,
        OpenAi,
        LmStudio,
        Ollama,
        OllamaOpenAiCompatible,
        Jan,
        LlamaCpp
    ];

    /// <summary>
    ///     Zwraca profil o podanym rodzaju.
    /// </summary>
    public static LlmHostProfile Get(LlmHostKind kind)
    {
        return All.FirstOrDefault(x => x.Kind == kind)
               ?? throw new ArgumentOutOfRangeException(nameof(kind), kind, "Nieznany rodzaj hosta LLM.");
    }
}
