using iSukces.Llm.Common.Domain;

namespace iSukces.Llm.Common.Streaming;

/// <summary>
///     Zdarzenia strumieniowej odpowiedzi hosta. Zdarzenia są neutralne wobec protokołu -
///     różnice formatu między hostami są rozwiązywane w adapterach.
/// </summary>
public abstract class LlmStreamEvent
{
    /// <summary>
    ///     Rodzaj zdarzenia.
    /// </summary>
    public abstract LlmStreamEventKind Kind { get; }
}

/// <summary>
///     Rodzaje zdarzeń strumieniowej odpowiedzi.
/// </summary>
public enum LlmStreamEventKind
{
    /// <summary>
    ///     Fragment treści odpowiedzi asystenta.
    /// </summary>
    ContentDelta,

    /// <summary>
    ///     Fragment wywołania narzędzia.
    /// </summary>
    ToolCallDelta,

    /// <summary>
    ///     Sygnał zakończenia generowania odpowiedzi.
    /// </summary>
    Completed
}

/// <summary>
///     Fragment treści odpowiedzi asystenta.
/// </summary>
public sealed class LlmContentDeltaEvent : LlmStreamEvent
{
    public LlmContentDeltaEvent(string text)
    {
        Text = text ?? string.Empty;
    }

    /// <summary>
    ///     Fragment tekstu odpowiedzi. Kolejne fragmenty należy sklejać w kolejności
    ///     ich pojawienia się w strumieniu.
    /// </summary>
    public string Text { get; }

    /// <inheritdoc />
    public override LlmStreamEventKind Kind => LlmStreamEventKind.ContentDelta;

    public override string ToString()
    {
        return $"Tekst: {Text}";
    }
}

/// <summary>
///     Fragment wywołania narzędzia. Wywołanie jest rozpoznawane przez <see cref="Index" /> -
///     host może przesyłać kolejne fragmenty tego samego wywołania.
/// </summary>
public sealed class LlmToolCallDeltaEvent : LlmStreamEvent
{
    public LlmToolCallDeltaEvent(int index, ToolCallId id, ToolName name, string argumentsDelta)
    {
        Index         = index;
        Id            = id;
        Name          = name;
        ArgumentsDelta = argumentsDelta ?? string.Empty;
    }

    /// <summary>
    ///     Pozycja wywołania w odpowiedzi. Używana do sklejania fragmentów tego samego
    ///     wywołania przesyłanych w kolejnych fragmentach strumienia.
    /// </summary>
    public int Index { get; }

    /// <summary>
    ///     Identyfikator wywołania. Host może przesyłać go tylko w pierwszym fragmencie.
    /// </summary>
    public ToolCallId Id { get; }

    /// <summary>
    ///     Nazwa wywoływanego narzędzia. Host może przesyłać ją tylko w pierwszym fragmencie.
    /// </summary>
    public ToolName Name { get; }

    /// <summary>
    ///     Fragment argumentów wywołania w postaci surowego tekstu JSON.
    /// </summary>
    public string ArgumentsDelta { get; }

    /// <inheritdoc />
    public override LlmStreamEventKind Kind => LlmStreamEventKind.ToolCallDelta;

    public override string ToString()
    {
        return $"Wywołanie {Index}: {Name.Value} ({ArgumentsDelta})";
    }
}

/// <summary>
///     Sygnał zakończenia generowania odpowiedzi. Zawiera powód zakończenia oraz - jeżeli
///     host je udostępnia - zużycie tokenów.
/// </summary>
public sealed class LlmCompletedEvent : LlmStreamEvent
{
    public LlmCompletedEvent(FinishReason finishReason, TokenUsage usage, string id, LlmModelId model)
    {
        FinishReason = finishReason;
        Usage        = usage ?? new TokenUsage();
        Id           = id ?? string.Empty;
        Model        = model;
    }

    /// <summary>
    ///     Powód zakończenia generowania.
    /// </summary>
    public FinishReason FinishReason { get; }

    /// <summary>
    ///     Zużycie tokenów. Gdy host nie przesyła liczników w strumieniu, wartości są zerowe.
    /// </summary>
    public TokenUsage Usage { get; }

    /// <summary>
    ///     Identyfikator odpowiedzi nadany przez hosta.
    /// </summary>
    public string Id { get; }

    /// <summary>
    ///     Model, który wygenerował odpowiedź.
    /// </summary>
    public LlmModelId Model { get; }

    /// <inheritdoc />
    public override LlmStreamEventKind Kind => LlmStreamEventKind.Completed;

    public override string ToString()
    {
        return $"Zakończono: {FinishReason}";
    }
}
