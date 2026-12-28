using System.Collections.Generic;
using System.Linq;
using iSukces.Llm.Common.Domain;

namespace iSukces.Llm.Common.Tools.Execution;

/// <summary>
///     Wykonuje wywołania narzędzi zgłoszone przez model.
///     Klasa odpowiada za rozwiązywanie narzędzia po nazwie, walidację argumentów,
///     obsługę nieznanego narzędzia, błędnych argumentów oraz wielu wywołań w jednej odpowiedzi.
/// </summary>
public sealed class ToolExecutor
{
    private readonly Dictionary<ToolName, IToolHandler> _handlers = [];

    public ToolExecutor(IEnumerable<IToolHandler>? handlers = null, ToolExecutionPolicy? policy = null)
    {
        Policy = policy ?? ToolExecutionPolicy.Default;

        if (handlers is null)
            return;

        foreach (var handler in handlers)
            Register(handler);
    }

    /// <summary>
    ///     Polityka postępowania przy niepowodzeniach.
    /// </summary>
    public ToolExecutionPolicy Policy { get; }

    /// <summary>
    ///     Definicje narzędzi dostępnych dla modelu.
    /// </summary>
    public IReadOnlyList<ToolSpec> Tools => _handlers.Values.Select(a => a.Spec).ToArray();

    /// <summary>
    ///     Rejestruje narzędzie. Ponowna rejestracja tej samej nazwy zastępuje poprzednią definicję.
    /// </summary>
    public void Register(IToolHandler handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        _handlers[handler.Name] = handler;
    }

    /// <summary>
    ///     Sprawdza, czy narzędzie o podanej nazwie jest zarejestrowane.
    /// </summary>
    public bool IsRegistered(ToolName name)
    {
        return _handlers.ContainsKey(name);
    }

    /// <summary>
    ///     Rejestruje narzędzie wykonywane przez delegatę.
    /// </summary>
    public ToolExecutor Register(ToolSpec spec, Func<ToolArguments, ToolResultValue> invoke)
    {
        Register(new ToolHandler(spec, invoke));
        return this;
    }

    /// <summary>
    ///     Wykonuje pojedyncze wywołanie narzędzia.
    /// </summary>
    public ToolResult Execute(ToolCall call)
    {
        ArgumentNullException.ThrowIfNull(call);

        if (!_handlers.TryGetValue(call.Name, out var handler))
            return HandleUnknownTool(call);

        var arguments = new ToolArguments(call.Arguments);

        var validation = ToolArgumentValidator.Validate(handler.Spec, arguments);
        if (!validation.IsValid)
            return HandleInvalidArguments(call, validation.Error!);

        try
        {
            var content = handler.Execute(arguments);
            return new ToolResult(call.Id, call.Name, content);
        }
        catch (Exception exception)
        {
            return HandleHandlerError(call, exception);
        }
    }

    /// <summary>
    ///     Wykonuje wszystkie wywołania narzędzi zgłoszone przez model.
    ///     Wywołania realizowane są w kolejności zgłoszonej przez model.
    /// </summary>
    public ToolResult[] ExecuteAll(IEnumerable<ToolCall> calls)
    {
        ArgumentNullException.ThrowIfNull(calls);

        return calls.Select(Execute).ToArray();
    }

    /// <summary>
    ///     Wykonuje wszystkie wywołania narzędzi zgłoszone w wiadomości asystenta
    ///     i zamienia wyniki na wiadomości rozmowy gotowe do dołączenia.
    /// </summary>
    public ToolResultMessage[] ExecuteMessages(AssistantMessage message)
    {
        ArgumentNullException.ThrowIfNull(message);

        return ExecuteAll(message.ToolCalls)
            .Select(ToMessage)
            .ToArray();
    }

    private static ToolResultMessage ToMessage(ToolResult result)
    {
        return new ToolResultMessage(result.Id, result.Name, result.Content.Value, result.IsError);
    }

    private ToolResult HandleUnknownTool(ToolCall call)
    {
        var message = $"Nieznane narzędzie '{call.Name.Value}'.";

        if (Policy.UnknownTool == ToolFailureBehavior.Throw)
            throw new ToolExecutionException(ToolFailureKind.UnknownTool, message, call);

        return new ToolResult(call.Id, call.Name, message, true);
    }

    private ToolResult HandleInvalidArguments(ToolCall call, string error)
    {
        if (Policy.InvalidArguments == ToolFailureBehavior.Throw)
            throw new ToolExecutionException(ToolFailureKind.InvalidArguments, error, call);

        return new ToolResult(call.Id, call.Name, error, true);
    }

    private ToolResult HandleHandlerError(ToolCall call, Exception exception)
    {
        var message = $"Błąd wykonania narzędzia '{call.Name.Value}': {exception.Message}";

        if (Policy.HandlerError == ToolFailureBehavior.Throw)
            throw new ToolExecutionException(ToolFailureKind.HandlerError, message, call, exception);

        return new ToolResult(call.Id, call.Name, message, true);
    }
}
