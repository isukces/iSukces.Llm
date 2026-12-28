using System.Collections.Generic;
using System.Linq;
namespace iSukces.Llm.Common.Domain;

/// <summary>
///     Powód zakończenia generowania odpowiedzi.
///     Przechowuje zarówno znormalizowaną wartość domenową, jak i surową wartość z hosta.
/// </summary>
public readonly struct FinishReason : IEquatable<FinishReason>
{
    private FinishReason(FinishReasonKind kind, string rawValue)
    {
        Kind     = kind;
        RawValue = rawValue;
    }

    /// <summary>
    ///     Znormalizowana wartość domenowa powodu zakończenia.
    /// </summary>
    public FinishReasonKind Kind { get; }

    /// <summary>
    ///     Surowa wartość przekazana przez hosta. Używana do diagnostyki.
    /// </summary>
    public string RawValue { get; }

    public static FinishReason Stop { get; } = new(FinishReasonKind.Stop, "stop");

    public static FinishReason Length { get; } = new(FinishReasonKind.Length, "length");

    public static FinishReason ContentFilter { get; } = new(FinishReasonKind.ContentFilter, "content_filter");

    public static FinishReason ToolCalls { get; } = new(FinishReasonKind.ToolCalls, "tool_calls");

    public static FinishReason Unknown { get; } = new(FinishReasonKind.Unknown, string.Empty);

    /// <summary>
    ///     Tworzy powód zakończenia z surowej wartości hosta. Nieznana wartość nie powoduje wyjątku.
    /// </summary>
    public static FinishReason FromRaw(string? rawValue)
    {
        if (string.IsNullOrWhiteSpace(rawValue))
            return Unknown;

        var value = rawValue.Trim();
        return value switch
        {
            "stop"           => Stop,
            "length"         => Length,
            "content_filter" => ContentFilter,
            "tool_calls"     => ToolCalls,
            _                => new FinishReason(FinishReasonKind.Unknown, value)
        };
    }

    public bool Equals(FinishReason other)
    {
        return Kind == other.Kind && string.Equals(RawValue, other.RawValue, StringComparison.Ordinal);
    }

    public override bool Equals(object? obj)
    {
        return obj is FinishReason other && Equals(other);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(Kind, RawValue);
    }

    public override string ToString()
    {
        return string.IsNullOrEmpty(RawValue) ? Kind.ToString() : RawValue;
    }
}

/// <summary>
///     Znormalizowane powody zakończenia generowania odpowiedzi.
/// </summary>
public enum FinishReasonKind
{
    /// <summary>
    ///     Wartość nieznana lub nieobsługiwana przez hosta.
    /// </summary>
    Unknown,

    /// <summary>
    ///     Generowanie zakończone naturalnie.
    /// </summary>
    Stop,

    /// <summary>
    ///     Osiągnięto limit długości odpowiedzi.
    /// </summary>
    Length,

    /// <summary>
    ///     Odpowiedź odrzucona przez filtr treści.
    /// </summary>
    ContentFilter,

    /// <summary>
    ///     Model zakończył odpowiedź, żądając wywołania narzędzia.
    /// </summary>
    ToolCalls
}
