using System.Globalization;
using iSukces.Llm.Common;
using iSukces.Llm.Common.Domain;
using iSukces.Llm.Common.Tools.Execution;
using Newtonsoft.Json.Linq;
using Xunit;

namespace Bielik.Common.Tests;

/// <summary>
///     Testy mechanizmu wykonania narzędzi. Testy nie wymagają uruchamiania serwera inferencji.
/// </summary>
public class ToolExecutionTests
{
    private static ToolSpec CreateSpec(string name = "get_weather", bool withRequired = true)
    {
        var parameters = new LlmToolParameters
        {
            Type = LlmToolParameterType.Object,
            Properties = new Dictionary<string, LlmToolParameterProperty>
            {
                ["location"] = new()
                {
                    Type        = LlmToolParameterType.String,
                    Description = "Miasto"
                }
            },
            Required = withRequired ? ["location"] : []
        };

        return new ToolSpec(new ToolName(name), "Pogoda", parameters);
    }

    private static ToolCall CreateCall(string name = "get_weather", string? arguments = "{\"location\":\"Warsaw\"}")
    {
        var token = arguments is null ? null : JToken.Parse(arguments);
        return new ToolCall(new ToolCallId("call_1"), new ToolName(name), token);
    }

    [Fact]
    public void T01_ToolExecutor_Should_execute_registered_tool()
    {
        var handler = new ToolHandler(CreateSpec(), _ => "sunny");
        var executor = new ToolExecutor([handler]);

        var result = executor.Execute(CreateCall());

        Assert.False(result.IsError);
        Assert.Equal("sunny", result.Content.Value);
        Assert.Equal("call_1", result.Id.Value);
        Assert.Equal("get_weather", result.Name.Value);
    }

    [Fact]
    public void T02_ToolExecutor_Should_return_error_for_unknown_tool()
    {
        var executor = new ToolExecutor();

        var result = executor.Execute(CreateCall("missing_tool"));

        Assert.True(result.IsError);
        Assert.Contains("missing_tool", result.Content.Value);
    }

    [Fact]
    public void T03_ToolExecutor_Should_throw_for_unknown_tool_when_policy_requires()
    {
        var policy = new ToolExecutionPolicy { UnknownTool = ToolFailureBehavior.Throw };
        var executor = new ToolExecutor(policy: policy);

        var exception = Assert.Throws<ToolExecutionException>(() => executor.Execute(CreateCall("missing_tool")));

        Assert.Equal(ToolFailureKind.UnknownTool, exception.Kind);
    }

    [Fact]
    public void T04_ToolExecutor_Should_return_error_for_missing_required_argument()
    {
        var handler = new ToolHandler(CreateSpec(), _ => "sunny");
        var executor = new ToolExecutor([handler]);

        var result = executor.Execute(CreateCall(arguments: "{}"));

        Assert.True(result.IsError);
        Assert.Contains("location", result.Content.Value);
    }

    [Fact]
    public void T05_ToolExecutor_Should_throw_for_invalid_arguments_when_policy_requires()
    {
        var policy = new ToolExecutionPolicy { InvalidArguments = ToolFailureBehavior.Throw };
        var handler = new ToolHandler(CreateSpec(), _ => "sunny");
        var executor = new ToolExecutor([handler], policy);

        var exception = Assert.Throws<ToolExecutionException>(() => executor.Execute(CreateCall(arguments: "{}")));

        Assert.Equal(ToolFailureKind.InvalidArguments, exception.Kind);
    }

    [Fact]
    public void T06_ToolExecutor_Should_return_error_when_tool_throws()
    {
        var handler = new ToolHandler(CreateSpec(), _ => throw new InvalidOperationException("boom"));
        var executor = new ToolExecutor([handler]);

        var result = executor.Execute(CreateCall());

        Assert.True(result.IsError);
        Assert.Contains("boom", result.Content.Value);
    }

    [Fact]
    public void T07_ToolExecutor_Should_execute_multiple_calls_in_order()
    {
        var handler = new ToolHandler(CreateSpec(), a => a.GetValue("location")?.ToString() ?? "");
        var executor = new ToolExecutor([handler]);

        var calls = new[]
        {
            new ToolCall(new ToolCallId("call_1"), new ToolName("get_weather"), JToken.Parse("{\"location\":\"Warsaw\"}")),
            new ToolCall(new ToolCallId("call_2"), new ToolName("get_weather"), JToken.Parse("{\"location\":\"Krakow\"}"))
        };

        var results = executor.ExecuteAll(calls);

        Assert.Equal(2, results.Length);
        Assert.Equal("Warsaw", results[0].Content.Value);
        Assert.Equal("Krakow", results[1].Content.Value);
        Assert.Equal("call_1", results[0].Id.Value);
        Assert.Equal("call_2", results[1].Id.Value);
    }

    [Fact]
    public void T08_ToolExecutor_Should_convert_results_to_conversation_messages()
    {
        var handler = new ToolHandler(CreateSpec(), _ => "sunny");
        var executor = new ToolExecutor([handler]);

        var message  = new AssistantMessage("", [CreateCall()]);
        var messages = executor.ExecuteMessages(message);

        var result = Assert.Single(messages);
        Assert.Equal(MessageRole.Tool, result.Role);
        Assert.Equal("sunny", result.Content);
        Assert.Equal("call_1", result.ToolCallId.Value);
        Assert.False(result.IsError);
    }

    [Fact]
    public void T09_ToolExecutor_Should_expose_tool_definitions()
    {
        var handler = new ToolHandler(CreateSpec(), _ => "sunny");
        var executor = new ToolExecutor([handler]);

        Assert.True(executor.IsRegistered(new ToolName("get_weather")));
        Assert.False(executor.IsRegistered(new ToolName("other")));
        Assert.Single(executor.Tools);
        Assert.Equal("get_weather", executor.Tools[0].Name.Value);
    }

    [Fact]
    public void T10_ToolExecutor_Should_pass_arguments_to_tool()
    {
        var spec = new ToolSpec(new ToolName("get_value"), "Wartość", new LlmToolParameters
        {
            Type = LlmToolParameterType.Object,
            Properties = new Dictionary<string, LlmToolParameterProperty>
            {
                ["value"] = new()
                {
                    Type        = LlmToolParameterType.Number,
                    Description = "Wartość"
                }
            },
            Required = ["value"]
        });

        var handler = new ToolHandler(spec, a => a.GetDouble("value").ToString(CultureInfo.InvariantCulture));
        var executor = new ToolExecutor([handler]);

        var call = new ToolCall(new ToolCallId("call_1"), new ToolName("get_value"), JToken.Parse("{\"value\":2.5}"));

        var result = executor.Execute(call);

        Assert.False(result.IsError);
        Assert.Equal("2.5", result.Content.Value);
    }

    [Fact]
    public void T11_LegacyToolHandler_Should_execute_legacy_definition()
    {
        var definition = new ToolDefinitionFunction
        {
            Name        = "get_weather",
            Description = "Pogoda",
            Invoke      = _ => "sunny"
        };

        var handler = new LegacyToolHandler(definition);
        var executor = new ToolExecutor([handler]);

        var result = executor.Execute(CreateCall());

        Assert.False(result.IsError);
        Assert.Equal("sunny", result.Content.Value);
        Assert.Equal("get_weather", handler.Spec.Name.Value);
    }

    [Fact]
    public void T12_LegacyToolExecutor_Should_execute_legacy_calls()
    {
        var definition = new ToolDefinitionFunction
        {
            Name        = "get_weather",
            Description = "Pogoda",
            Invoke      = _ => "sunny"
        };

        var tools    = new ToolsCollection();
        tools.Add(definition);

        var executor = LegacyToolExecutor.FromTools(tools);

        var call = new ToolsCallFuntion
        {
            Id        = "call_1",
            Name      = "get_weather",
            Arguments = JToken.Parse("{\"location\":\"Warsaw\"}")
        };

        var messages = LegacyToolExecutor.Execute(executor, [call]);

        var message = Assert.Single(messages);
        Assert.Equal(MessageRole.Tool, message.Role);
        Assert.Equal("sunny", message.Content);
    }
}
