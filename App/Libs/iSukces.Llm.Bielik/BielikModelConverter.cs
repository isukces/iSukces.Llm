using iSukces.Llm.Bielik.Model;
using iSukces.Llm.Common;
using iSukces.Llm.Common.Domain;
using ToolSpec = iSukces.Llm.Common.Domain.ToolSpec;

namespace iSukces.Llm.Bielik;

internal static class BielikModelConverter
{
    public static ChatResponseChoice[] ConvertBielikChatResponseChoices(BielikChatResponseChoice[]? src)
    {
        return ConvertCommon(src, q =>
        {
            return q.ToCommonModel();
        });
    }

    public static ToolsCall[] ConvertToolsCalls(BielikToolCall[]? src)
    {
        return ConvertCommon(src, a => a.ToCommonModel());
    }

    /// <summary>
    ///     Konwertuje wywołania transportowe do modelu domenowego.
    /// </summary>
    public static ToolCall[] ConvertDomainToolCalls(BielikToolCall[]? src)
    {
        return ConvertCommon(src, a => a.ToDomainModel());
    }


    public static TOut[] ConvertCommon<TIn, TOut>(IReadOnlyCollection<TIn>? src, Func<TIn, TOut> converter)
    {
        if (src is null || src.Count == 0) return [];
        return src.Select(converter).ToArray();
    }

    public static BielikToolDefinition[] ConvertTools(List<iSukces.Llm.Common.ToolDefinition>? src)
    {
        return ConvertCommon(src, BielikToolDefinition.FromCommonModel);
    }

    /// <summary>
    ///     Konwertuje definicje modelu domenowego do definicji transportowych.
    /// </summary>
    public static BielikToolDefinition[] ConvertDomainTools(IReadOnlyCollection<ToolSpec>? src)
    {
        if (src is null || src.Count == 0) return [];
        return src.Select(BielikToolDefinition.FromDomainModel).ToArray();
    }
}
