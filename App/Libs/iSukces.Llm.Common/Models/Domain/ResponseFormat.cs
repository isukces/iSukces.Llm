using iSukces.Llm.Common.Schema;

namespace iSukces.Llm.Common.Domain;

/// <summary>
///     Żądanie odpowiedzi strukturalnej. Schemat pozostaje typem z modułu <c>Schema</c>.
/// </summary>
public sealed class ResponseFormat
{
    public ResponseFormat(JSchema schema, bool strict = true)
    {
        Schema = schema ?? throw new ArgumentNullException(nameof(schema));
        Strict = strict;
    }

    /// <summary>
    ///     Schemat oczekiwanej odpowiedzi.
    /// </summary>
    public JSchema Schema { get; }

    /// <summary>
    ///     Informacja, czy host ma wymuszać ścisłe dopasowanie do schematu.
    /// </summary>
    public bool Strict { get; }
}
