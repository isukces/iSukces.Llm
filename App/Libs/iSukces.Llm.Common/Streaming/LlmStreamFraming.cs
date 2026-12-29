namespace iSukces.Llm.Common.Streaming;

/// <summary>
///     Sposób ramkowania strumienia odpowiedzi przez hosta.
/// </summary>
public enum LlmStreamFraming
{
    /// <summary>
    ///     Strumień w formacie Server-Sent Events - każde zdarzenie poprzedzone jest
    ///     linią <c>data: </c> i zakończone pustą linią.
    /// </summary>
    ServerSentEvents,

    /// <summary>
    ///     Strumień w formacie obiektów JSON rozdzielonych znakiem nowej linii (NDJSON).
    /// </summary>
    NewLineDelimitedJson
}
