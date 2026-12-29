using iSukces.Llm.Common;
using iSukces.Llm.Common.Domain;
using iSukces.Llm.Common.Protocols.OpenAi;
using Newtonsoft.Json.Linq;
using Xunit;

namespace Bielik.Common.Tests;

/// <summary>
///     Testy jawnego wskazania narzędzia. Wskazanie konkretnej funkcji jest obiektem,
///     a pozostałe warianty pozostają napisem - takiego zapisu wymaga API OpenAI.
/// </summary>
public class ToolChoiceSelectionTests
{
    private readonly OpenAiProtocol _protocol = new();

    [Fact]
    public void T01_Serialize_Conversation_With_Function_Selection_Should_Emit_Object()
    {
        var conversation = new Conversation(new LlmModelId("gpt-4o-mini"),
        [
            ConversationMessage.User("Jaka jest pogoda?")
        ])
        {
            Tools         = [CreateWeatherTool()],
            ToolSelection = ToolChoiceSelection.Function(new ToolName("get_current_weather"))
        };

        var json = JObject.Parse(_protocol.Serialize(conversation));
        var toolChoice = json["tool_choice"]!;

        Assert.Equal(JTokenType.Object, toolChoice.Type);
        Assert.Equal("function", toolChoice["type"]!.Value<string>());
        Assert.Equal("get_current_weather", toolChoice["function"]!["name"]!.Value<string>());
    }

    [Fact]
    public void T02_Serialize_Conversation_With_Function_Selection_Should_Not_Emit_Text_Choice()
    {
        var conversation = new Conversation(new LlmModelId("gpt-4o-mini"),
        [
            ConversationMessage.User("Jaka jest pogoda?")
        ])
        {
            Tools         = [CreateWeatherTool()],
            ToolSelection = ToolChoiceSelection.Function(new ToolName("get_current_weather"))
        };

        var json = JObject.Parse(_protocol.Serialize(conversation));

        Assert.Equal(JTokenType.Object, json["tool_choice"]!.Type);
    }

    [Fact]
    public void T03_Serialize_Conversation_With_Auto_Selection_Should_Emit_Text_Choice()
    {
        var conversation = new Conversation(new LlmModelId("gpt-4o-mini"),
        [
            ConversationMessage.User("Jaka jest pogoda?")
        ])
        {
            Tools         = [CreateWeatherTool()],
            ToolSelection = ToolChoiceSelection.Auto
        };

        var json = JObject.Parse(_protocol.Serialize(conversation));

        Assert.Equal("auto", json["tool_choice"]!.Value<string>());
    }

    [Fact]
    public void T04_Serialize_Conversation_Without_Tools_Should_Not_Emit_Tool_Choice()
    {
        var conversation = new Conversation(new LlmModelId("gpt-4o-mini"),
        [
            ConversationMessage.User("Cześć")
        ])
        {
            ToolSelection = ToolChoiceSelection.Function(new ToolName("get_current_weather"))
        };

        var json = JObject.Parse(_protocol.Serialize(conversation));

        Assert.Null(json["tool_choice"]);
    }

    [Fact]
    public void T05_Selection_Should_Report_Function_Name()
    {
        var selection = ToolChoiceSelection.Function(new ToolName("get_current_weather"));

        Assert.Equal(ToolChoiceSelectionKind.Function, selection.Kind);
        Assert.True(selection.IsFunction(new ToolName("get_current_weather")));
        Assert.False(selection.IsFunction(new ToolName("get_forecast")));
    }

    [Fact]
    public void T06_Append_Should_Preserve_Tool_Selection()
    {
        var conversation = new Conversation(new LlmModelId("gpt-4o-mini"),
        [
            ConversationMessage.User("Jaka jest pogoda?")
        ])
        {
            Tools         = [CreateWeatherTool()],
            ToolSelection = ToolChoiceSelection.Function(new ToolName("get_current_weather"))
        };

        var appended = conversation.Append(ConversationMessage.User("A w innym mieście?"));

        Assert.NotNull(appended.ToolSelection);
        Assert.True(appended.ToolSelection!.IsFunction(new ToolName("get_current_weather")));
    }

    private static ToolSpec CreateWeatherTool()
    {
        var parameters = new LlmToolParameters
        {
            Properties = new Dictionary<string, LlmToolParameterProperty>
            {
                ["location"] = new()
                {
                    Type        = LlmToolParameterType.String,
                    Description = "Miasto"
                }
            },
            Required = ["location"]
        };

        return new ToolSpec(new ToolName("get_current_weather"), "Pogoda w mieście", parameters);
    }
}
