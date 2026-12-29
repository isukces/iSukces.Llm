using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Serialization;

namespace iSukces.Llm.Common;

/// <summary>
///     Pochodzenie nagrania. Rozróżnienie jest istotne, bo nagranie z przykładu
///     (ręcznie przygotowana odpowiedź) nie jest dowodem zachowania realnego hosta.
/// </summary>
[JsonConverter(typeof(StringEnumConverter), typeof(SnakeCaseNamingStrategy))]
public enum LlmRecordingOrigin
{
    /// <summary>
    ///     Odpowiedź pozyskana z realnie uruchomionego hosta.
    /// </summary>
    RealSystem = 0,

    /// <summary>
    ///     Odpowiedź przygotowana ręcznie na potrzeby testu.
    /// </summary>
    Sample = 1
}
