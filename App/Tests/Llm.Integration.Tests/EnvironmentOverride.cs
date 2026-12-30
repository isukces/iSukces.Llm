#define _REFRESH_OLLAMA
#define REFRESH_LMSTUDIO
namespace Llm.Integration.Tests;

internal static class EnvironmentOverride
{
    private static Dictionary<string, string> Values = [];

    static EnvironmentOverride()
    {
#if REFRESH_OLLAMA
        Values["LLM_TEST_REFRESH_MODE"] = "Overwrite";
        Values["LLM_TEST_REFRESH"]      = "Ollama";
#endif
#if REFRESH_LMSTUDIO
        Values["LLM_TEST_REFRESH"]      = "LmStudio";
        Values["LLM_TEST_REFRESH_MODE"] = "MissingOnly";
        Values["LLM_TEST_BASE_URL"]     = "http://localhost:1234/v1";
#endif
    }

    public static string? GetEnvironmentVariable(string name)
    {
        if (Values.TryGetValue(name, out var value))
            return value;
        value = Environment . GetEnvironmentVariable(name);
        return value;
    }
}
