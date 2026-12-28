using System.Collections.Generic;
using System.Linq;
using iSukces.Llm.Common.Schema;

namespace iSukces.Llm.Common.Domain;

/// <summary>
///     Opis narzędzia udostępnianego modelowi. Zawiera wyłącznie dane - bez mechanizmu wykonania.
/// </summary>
public sealed class ToolSpec
{
    public ToolSpec(ToolName name, string? description, LlmToolParameters? parameters = null)
    {
        Name        = name;
        Description = description ?? string.Empty;
        Parameters  = parameters;
    }

    /// <summary>
    ///     Opis narzędzia wraz ze schematem JSON parametrów.
    ///     Schemat jest alternatywą dla <see cref="Parameters" /> - pozwala przekazać
    ///     parametry wygenerowane przez generator schematów.
    /// </summary>
    public ToolSpec(ToolName name, string? description, JSchema schema)
        : this(name, description, (LlmToolParameters?)null)
    {
        ArgumentNullException.ThrowIfNull(schema);
        Schema = schema;
    }

    /// <summary>
    ///     Nazwa narzędzia.
    /// </summary>
    public ToolName Name { get; }

    /// <summary>
    ///     Opis narzędzia przekazywany modelowi.
    /// </summary>
    public string Description { get; }

    /// <summary>
    ///     Schemat parametrów narzędzia w postaci uproszczonej.
    /// </summary>
    public LlmToolParameters? Parameters { get; }

    /// <summary>
    ///     Schemat parametrów narzędzia w postaci JSON Schema.
    ///     Gdy jest ustawiony, ma pierwszeństwo przed <see cref="Parameters" />.
    /// </summary>
    public JSchema? Schema { get; }
}

/// <summary>
///     Rejestr definicji narzędzi. Mechanizm wykonania jest świadomie poza tym typem.
/// </summary>
public sealed class ToolRegistry
{
    private readonly List<ToolSpec> _tools = [];

    public ToolRegistry()
    {
    }

    public ToolRegistry(IEnumerable<ToolSpec> tools)
    {
        foreach (var tool in tools)
            Add(tool);
    }

    /// <summary>
    ///     Definicje narzędzi zarejestrowanych w rejestrze.
    /// </summary>
    public IReadOnlyList<ToolSpec> Tools => _tools;

    public void Add(ToolSpec tool)
    {
        ArgumentNullException.ThrowIfNull(tool);
        _tools.Add(tool);
    }

    /// <summary>
    ///     Wyszukuje definicję narzędzia o podanej nazwie. Zwraca <c>null</c>, gdy narzędzia nie ma.
    /// </summary>
    public ToolSpec? Find(ToolName name)
    {
        foreach (var tool in _tools)
            if (tool.Name == name)
                return tool;
        return null;
    }
}
