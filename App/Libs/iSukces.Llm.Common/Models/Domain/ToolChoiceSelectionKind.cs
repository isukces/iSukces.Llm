namespace iSukces.Llm.Common.Domain;

/// <summary>
///     Rodzaj jawnego wskazania narzędzia przez model. Różne hosty przyjmują różne
///     zapisy tego wskazania - tekst (np. <c>auto</c>) albo obiekt wskazujący
///     konkretną funkcję - dlatego wskazanie jest opisane typem, a nie napisem.
/// </summary>
public enum ToolChoiceSelectionKind
{
    /// <summary>
    ///     Model sam decyduje, czy użyć narzędzia.
    /// </summary>
    Auto = 0,

    /// <summary>
    ///     Model nie może użyć narzędzia.
    /// </summary>
    None = 1,

    /// <summary>
    ///     Model musi użyć dowolnego narzędzia.
    /// </summary>
    Required = 2,

    /// <summary>
    ///     Model musi użyć wskazanej funkcji.
    /// </summary>
    Function = 3
}
