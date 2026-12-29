using iSukces.Llm.Common.Domain;

namespace iSukces.Llm.Common.Streaming;

/// <summary>
///     Wynik strumieniowej rozmowy. Rozróżnia zakończenie sukcesywne, anulowanie
///     przez użytkownika oraz błąd w trakcie transmisji.
/// </summary>
public sealed class LlmStreamResult
{
    private LlmStreamResult(LlmStreamOutcome outcome, ConversationResponse? response, Exception? error)
    {
        Outcome  = outcome;
        Response = response;
        Error    = error;
    }

    /// <summary>
    ///     Wynik strumienia.
    /// </summary>
    public LlmStreamOutcome Outcome { get; }

    /// <summary>
    ///     Odpowiedź złożona z fragmentów strumienia. Dostępna wyłącznie przy
    ///     zakończeniu zakończonym powodzeniem.
    /// </summary>
    public ConversationResponse? Response { get; }

    /// <summary>
    ///     Błąd, który przerwał strumień. Dostępny wyłącznie przy zakończeniu błędem.
    /// </summary>
    public Exception? Error { get; }

    /// <summary>
    ///     Informacja, czy strumień zakończył się powodzeniem.
    /// </summary>
    public bool IsSuccess => Outcome == LlmStreamOutcome.Completed;

    /// <summary>
    ///     Tworzy wynik zakończony powodzeniem.
    /// </summary>
    public static LlmStreamResult Completed(ConversationResponse response)
    {
        ArgumentNullException.ThrowIfNull(response);
        return new LlmStreamResult(LlmStreamOutcome.Completed, response, null);
    }

    /// <summary>
    ///     Tworzy wynik zakończony anulowaniem przez użytkownika.
    /// </summary>
    public static LlmStreamResult Cancelled(Exception? error = null)
    {
        return new LlmStreamResult(LlmStreamOutcome.Cancelled, null, error);
    }

    /// <summary>
    ///     Tworzy wynik zakończony błędem.
    /// </summary>
    public static LlmStreamResult Failed(Exception error)
    {
        ArgumentNullException.ThrowIfNull(error);
        return new LlmStreamResult(LlmStreamOutcome.Failed, null, error);
    }
}

/// <summary>
///     Sposób zakończenia strumienia odpowiedzi.
/// </summary>
public enum LlmStreamOutcome
{
    /// <summary>
    ///     Strumień zakończył się powodzeniem - host przesłał sygnał zakończenia.
    /// </summary>
    Completed,

    /// <summary>
    ///     Strumień został anulowany przez użytkownika.
    /// </summary>
    Cancelled,

    /// <summary>
    ///     Strumień został przerwany błędem transportu lub błędem formatu danych.
    /// </summary>
    Failed
}
