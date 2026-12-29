#pragma warning disable CS0618
using System.Collections.Generic;
using System.Linq;
using iSukces.Llm.Common.Domain;
using ToolSpec = iSukces.Llm.Common.Domain.ToolSpec;

namespace iSukces.Llm.Common;

/// <summary>
///     Adaptery przejściowe między dotychczasowym API (<see cref="ChatRequest" />, <see cref="TOut" />)
///     a modelem domenowym rozmowy. Zostaną usunięte wraz z wycofaniem starych typów.
/// </summary>
public static class ConversationAdapters
{
    /// <summary>
    ///     Buduje rozmowę na podstawie dotychczasowego żądania.
    /// </summary>
    public static Conversation ToConversation(this ChatRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var messages = request.Messages.Select(ToConversationMessage).ToArray();
        var tools    = request.Tools.Tools.Select(ToToolDefinition).ToArray();

        return new Conversation(new LlmModelId(request.Model), messages)
        {
            Tools          = tools,
            ToolChoice     = request.ToolChoice,
            Temperature    = request.Temperature,
            ResponseFormat = ToResponseFormat(request.ExtraBody)
        };
    }

    /// <summary>
    ///     Buduje dotychczasowe żądanie na podstawie rozmowy.
    /// </summary>
    public static ChatRequest ToChatRequest(this Conversation conversation)
    {
        ArgumentNullException.ThrowIfNull(conversation);

        var request = new ChatRequest
        {
            Model       = conversation.Model.Value,
            Messages    = conversation.Messages.Select(ToChatMessage).ToArray(),
            ToolChoice  = conversation.ToolChoice,
            Temperature = conversation.Temperature
        };

        foreach (var tool in conversation.Tools)
            request.Tools.Add(ToToolDefinitionFunction(tool));

        return request;
    }

    /// <summary>
    ///     Buduje odpowiedź domenową na podstawie dotychczasowej odpowiedzi.
    /// </summary>
    public static ConversationResponse ToConversationResponse(this TOut response)
    {
        ArgumentNullException.ThrowIfNull(response);

        var choices = response.Choices.Select(ToResponseChoice).ToArray();
        var usage   = new TokenUsage(response.Usage.PromptTokens, response.Usage.CompletionTokens, response.Usage.TotalTokens);

        return new ConversationResponse(response.Id, new LlmModelId(response.Model), choices, usage);
    }

    /// <summary>
    ///     Buduje dotychczasową odpowiedź na podstawie odpowiedzi domenowej.
    /// </summary>
    public static TOut ToTOut(this ConversationResponse response)
    {
        ArgumentNullException.ThrowIfNull(response);

        return new TOut
        {
            Id      = response.Id,
            Model   = response.Model.Value,
            Choices = response.Choices.Select(ToChatResponseChoice).ToArray(),
            Usage   = new AiUsage
            {
                PromptTokens     = response.Usage.PromptTokens,
                CompletionTokens = response.Usage.CompletionTokens,
                TotalTokens      = response.Usage.TotalTokens
            }
        };
    }

    private static ConversationMessage ToConversationMessage(ChatMessage message)
    {
        switch (message)
        {
            case ToolChatMessage tool:
            {
                var call = tool.Call as ToolsCallFuntion;
                var id   = new ToolCallId(call?.Id);
                var name = new ToolName(call?.Name);
                return new ToolResultMessage(id, name, tool.Content);
            }
            case ChatResponseMessage response:
            {
                var calls = response.ToolCalls.Select(ToToolCall).ToArray();
                return new AssistantMessage(response.Content, calls);
            }
            default:
                return ConversationMessage.Create(message.Role, message.Content);
        }
    }

    private static ChatMessage ToChatMessage(ConversationMessage message)
    {
        switch (message)
        {
            case ToolResultMessage tool:
            {
                return new ToolChatMessage
                {
                    Call = new ToolsCallFuntion
                    {
                        Id   = tool.ToolCallId.Value,
                        Name = tool.ToolName.Value
                    },
                    Content = tool.Content
                };
            }
            case AssistantMessage assistant:
            {
                return new ChatResponseMessage
                {
                    Content   = assistant.Content,
                    Role      = MessageRole.Assistant,
                    ToolCalls = assistant.ToolCalls.Select(ToToolsCall).ToArray()
                };
            }
            default:
                return new ChatMessage
                {
                    Content = message.Content,
                    Role    = message.Role
                };
        }
    }

    private static ToolCall ToToolCall(ToolsCall call)
    {
        if (call is ToolsCallFuntion function)
            return new ToolCall(new ToolCallId(function.Id), new ToolName(function.Name), function.Arguments);

        throw new NotSupportedException($"Nieobsługiwany typ wywołania narzędzia: {call.GetType().FullName}");
    }

    private static ToolsCall ToToolsCall(ToolCall call)
    {
        return new ToolsCallFuntion
        {
            Id        = call.Id.Value,
            Name      = call.Name.Value,
            Arguments = call.Arguments
        };
    }

    private static ResponseChoice ToResponseChoice(ChatResponseChoice choice)
    {
        var message = choice.Message ?? new ChatResponseMessage
        {
            Content   = string.Empty,
            Role      = MessageRole.Assistant,
            ToolCalls = []
        };

        var calls     = message.ToolCalls.Select(ToToolCall).ToArray();
        var assistant = new AssistantMessage(message.Content, calls);

        return new ResponseChoice(choice.Index, assistant, FinishReason.FromRaw(choice.FinishReason.Value));
    }

    private static ChatResponseChoice ToChatResponseChoice(ResponseChoice choice)
    {
        var calls = choice.Message.ToolCalls.Select(ToToolsCall).ToArray();

        return new ChatResponseChoice
        {
            Index        = choice.Index,
            FinishReason = new AiFinishReason(choice.FinishReason.RawValue),
            Message = new ChatResponseMessage
            {
                Content   = choice.Message.Content,
                Role      = MessageRole.Assistant,
                ToolCalls = calls
            }
        };
    }

    private static ToolSpec ToToolDefinition(ToolDefinition definition)
    {
        if (definition is ToolDefinitionFunction function)
            return new ToolSpec(new ToolName(function.Name), function.Description, function.Parameters);

        throw new NotSupportedException($"Nieobsługiwany typ definicji narzędzia: {definition.GetType().FullName}");
    }

    private static ToolDefinitionFunction ToToolDefinitionFunction(ToolSpec definition)
    {
        return new ToolDefinitionFunction
        {
            Name        = definition.Name.Value,
            Description = definition.Description,
            Parameters  = definition.Parameters
        };
    }

    private static ResponseFormat? ToResponseFormat(IExtraBody? extraBody)
    {
        if (extraBody is ExtraBodyGuidedJson guided)
            return new ResponseFormat(guided.Schema);

        return null;
    }
}

#pragma warning restore CS0618
