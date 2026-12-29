namespace iSukces.Llm.Common.Recordings;

/// <summary>
///     Sposób odświeżania nagrań. Odświeżenie może nadpisać istniejące nagrania
///     albo uzupełnić tylko te, których w magazynie brakuje.
/// </summary>
public enum LlmRecordingRefreshMode
{
    /// <summary>
    ///     Istniejące nagrania są nadpisywane nowymi, a brakujące są zapisywane.
    /// </summary>
    Overwrite = 0,

    /// <summary>
    ///     Zapisywane są wyłącznie nagrania, których brakuje w magazynie.
    /// </summary>
    MissingOnly = 1
}
