using iSukces.Llm.Common.Domain;

namespace iSukces.Llm.Common.Schema;

/// <summary>
///     Tworzy neutralną, wspólną reprezentację żądania odpowiedzi strukturalnej.
///     Różnice między hostami (np. inne nazwy pól) należy wprowadzać w adapterach,
///     korzystając z tego neutralnego opisu.
/// </summary>
public static class ResponseFormatSerializer
{
    /// <summary>
    ///     Buduje obiekt JSON opisujący żądanie odpowiedzi strukturalnej w formacie
    ///     <c>json_schema</c> zgodnym z konwencją OpenAI.
    /// </summary>
    public static JObject ToJsonSchemaObject(ResponseFormat format)
    {
        ArgumentNullException.ThrowIfNull(format);

        var schema = new JObject
        {
            ["name"]   = format.Name,
            ["strict"] = format.Strict,
            ["schema"] = format.Schema.JObject
        };

        return new JObject
        {
            ["type"]        = "json_schema",
            ["json_schema"] = schema
        };
    }
}
