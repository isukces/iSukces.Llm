using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Serialization;

namespace iSukces.Llm.Common.Recordings;

/// <summary>
///     Sposób dopasowania nazwy modelu do aliasu. Zakres akceptowanych wartości
///     różni się między dostawcami - jeden host podaje dokładną nazwę, inny
///     udostępnia modele wyłącznie jako prefiks (np. <c>gpt-4o</c>).
/// </summary>
[JsonConverter(typeof(StringEnumConverter), typeof(SnakeCaseNamingStrategy))]
public enum LlmModelAliasMatchKind
{
    /// <summary>
    ///     Nazwa modelu musi być dokładnie równa wartości aliasu.
    /// </summary>
    Exact = 0,

    /// <summary>
    ///     Nazwa modelu musi zaczynać się od wartości aliasu.
    /// </summary>
    Prefix = 1,

    /// <summary>
    ///     Nazwa modelu musi należeć do listy wartości aliasu.
    /// </summary>
    List = 2
}
