namespace iSukces.Llm.Common.Domain;

/// <summary>
///     Jawne wskazanie sposobu wyboru narzędzia przez model. Typ opisuje wariant
///     niezależny od protokołu - sposób przesłania wskazania do hosta ustala adapter.
/// </summary>
public sealed class ToolChoiceSelection
{
    private ToolChoiceSelection(ToolChoiceSelectionKind kind, ToolName? functionName)
    {
        Kind         = kind;
        FunctionName = functionName;
    }

    /// <summary>
    ///     Model sam decyduje, czy użyć narzędzia.
    /// </summary>
    public static ToolChoiceSelection Auto { get; } = new(ToolChoiceSelectionKind.Auto, null);

    /// <summary>
    ///     Model nie może użyć narzędzia.
    /// </summary>
    public static ToolChoiceSelection None { get; } = new(ToolChoiceSelectionKind.None, null);

    /// <summary>
    ///     Model musi użyć dowolnego narzędzia.
    /// </summary>
    public static ToolChoiceSelection Required { get; } = new(ToolChoiceSelectionKind.Required, null);

    /// <summary>
    ///     Rodzaj wskazania.
    /// </summary>
    public ToolChoiceSelectionKind Kind { get; }

    /// <summary>
    ///     Nazwa wskazanej funkcji. Uzupełniona wyłącznie dla wariantu
    ///     <see cref="ToolChoiceSelectionKind.Function" />.
    /// </summary>
    public ToolName? FunctionName { get; }

    /// <summary>
    ///     Tworzy wskazanie konkretnej funkcji.
    /// </summary>
    /// <param name="functionName">Nazwa funkcji, którą model ma wywołać.</param>
    public static ToolChoiceSelection Function(ToolName functionName)
    {
        return new ToolChoiceSelection(ToolChoiceSelectionKind.Function, functionName);
    }

    /// <summary>
    ///     Sprawdza, czy wskazanie dotyczy konkretnej funkcji o podanej nazwie.
    /// </summary>
    /// <param name="functionName">Nazwa funkcji.</param>
    public bool IsFunction(ToolName functionName)
    {
        return Kind == ToolChoiceSelectionKind.Function && FunctionName == functionName;
    }
}
