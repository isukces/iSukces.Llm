using System;

namespace iSukces.Llm.Common.Recordings;

/// <summary>
///     Nagranie wymiany z hostem LLM. Zawiera zapisane żądanie, zapisną odpowiedź
///     oraz metadane pozyskania. Nagranie jest samodzielną jednostką - dzięki temu
///     magazyn nagrań można odświeżać dla pojedynczych hostów, nie naruszając pozostałych.
/// </summary>
public sealed class LlmRecordedExchange
{
    /// <summary>
    ///     Tworzy nagranie wymiany z hostem.
    /// </summary>
    /// <param name="exchangeId">Identyfikator wymiany w obrębie scenariusza.</param>
    /// <param name="metadata">Metadane pozyskania nagrania.</param>
    /// <param name="request">Zapisane żądanie.</param>
    /// <param name="response">Zapisana odpowiedź.</param>
    /// <param name="redaction">Informacja o miejscach zredagowanych w nagraniu.</param>
    public LlmRecordedExchange(
        string exchangeId,
        LlmRecordingMetadata metadata,
        LlmRecordedRequest request,
        LlmRecordedResponse response,
        LlmRecordingRedaction? redaction = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(exchangeId);
        ArgumentNullException.ThrowIfNull(metadata);
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(response);

        ExchangeId = exchangeId;
        Metadata   = metadata;
        Request    = request;
        Response   = response;
        Redaction  = redaction ?? LlmRecordingRedaction.None;
    }

    /// <summary>
    ///     Identyfikator wymiany w obrębie scenariusza.
    /// </summary>
    public string ExchangeId { get; }

    /// <summary>
    ///     Metadane pozyskania nagrania.
    /// </summary>
    public LlmRecordingMetadata Metadata { get; }

    /// <summary>
    ///     Zapisane żądanie.
    /// </summary>
    public LlmRecordedRequest Request { get; }

    /// <summary>
    ///     Zapisana odpowiedź.
    /// </summary>
    public LlmRecordedResponse Response { get; }

    /// <summary>
    ///     Informacja o miejscach zredagowanych w nagraniu. Nagranie może zawierać
    ///     wyłącznie ślad redakcji, nigdy zredagowaną wartość.
    /// </summary>
    public LlmRecordingRedaction Redaction { get; }
}
