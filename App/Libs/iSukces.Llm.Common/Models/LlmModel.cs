using System.Collections.Generic;

namespace iSukces.Llm.Common;

public class LlmModel
{
    public string Id { get; set; } = string.Empty;

    public string Object { get; set; } = string.Empty;

    // public long   Created { get; set; }
    public string OwnedBy { get; set; } = string.Empty;

    /// <summary>
    ///     Możliwości modelu zgłoszone przez hosta (np. <c>completion</c>, <c>tools</c>,
    ///     <c>embedding</c>). Hosty nieprzekazujące tej informacji zwracają pustą listę.
    /// </summary>
    public string[] Capabilities { get; set; } = [];

    /// <summary>
    ///     Sprawdza, czy model udostępnia wskazaną możliwość.
    /// </summary>
    public bool Supports(string capability)
    {
        foreach (var item in Capabilities)
        {
            if (string.Equals(item, capability, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }
}

public class LlmModelsResponse
{
    public List<LlmModel> Data { get; set; } = new();
}
