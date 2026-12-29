using System.Linq;
using iSukces.Llm.Common.Hosts;
using Xunit;

namespace Llm.Integration.Tests;

/// <summary>
///     Testy katalogu scenariuszy zaawansowanych. Testy działają offline -
///     sprawdzają definicję scenariuszy, a nie zachowanie hosta.
/// </summary>
public class IntegrationAdvancedScenarioCatalogTests
{
    [Fact]
    public void T01_For_Should_Return_All_Advanced_Scenarios()
    {
        var scenarios = IntegrationAdvancedScenarioCatalog.For(LlmHostKind.Ollama);

        Assert.Equal(11, scenarios.Count);
        Assert.All(scenarios, scenario => Assert.False(string.IsNullOrWhiteSpace(scenario.Description)));
    }

    [Fact]
    public void T02_For_Should_Return_Unique_Scenario_Ids()
    {
        var scenarios = IntegrationAdvancedScenarioCatalog.For(LlmHostKind.OpenAi);

        var ids = scenarios.Select(x => x.Id.Value).ToArray();
        Assert.Equal(ids.Length, ids.Distinct().Count());
    }

    [Fact]
    public void T03_Scenario_With_References_Should_Require_Schema_References()
    {
        var scenario = FindScenario(IntegrationAdvancedScenarioCatalog.SchemaWithReferencesScenarioId);

        Assert.True(scenario.RequiresSchemaReferences);
        Assert.Equal(IntegrationExpectation.StructuredResponse, scenario.Expectation);
    }

    [Fact]
    public void T04_Scenario_Without_References_Should_Not_Require_Schema_References()
    {
        var scenario = FindScenario(IntegrationAdvancedScenarioCatalog.SchemaWithoutReferencesScenarioId);

        Assert.False(scenario.RequiresSchemaReferences);
    }

    [Fact]
    public void T05_Tool_Choice_Scenarios_Should_Require_Tool_Choice_Capability()
    {
        var textScenario = FindScenario(IntegrationAdvancedScenarioCatalog.ToolChoiceTextScenarioId);
        var objectScenario = FindScenario(IntegrationAdvancedScenarioCatalog.ToolChoiceObjectScenarioId);

        Assert.True(textScenario.RequiredCapabilities.HasFlag(LlmHostCapabilities.ToolChoice));
        Assert.True(objectScenario.RequiredCapabilities.HasFlag(LlmHostCapabilities.ToolChoice));
    }

    [Fact]
    public void T06_Tool_Scenarios_Should_Define_Tools()
    {
        var scenario = FindScenario(IntegrationAdvancedScenarioCatalog.ToolRequiredArgumentsScenarioId);

        Assert.NotEmpty(scenario.Tools);
        Assert.Equal("get_weather", scenario.Tools[0].Name.Value);
    }

    [Fact]
    public void T07_Host_Rejection_Scenario_Should_Use_Missing_Model()
    {
        var scenario = FindScenario(IntegrationAdvancedScenarioCatalog.HostRejectsRequestScenarioId);

        Assert.Equal(IntegrationExpectation.HostRejectsRequest, scenario.Expectation);
        Assert.Equal(IntegrationAdvancedScenarioCatalog.MissingModelName, scenario.Model);
    }

    [Fact]
    public void T08_Catalog_Should_Include_Advanced_Scenarios()
    {
        var scenarios = IntegrationScenarioCatalog.For(LlmHostKind.Ollama);

        Assert.Contains(scenarios, x => x.Id.Value == IntegrationAdvancedScenarioCatalog.SchemaWithReferencesScenarioId);
        Assert.Contains(scenarios, x => x.Id.Value == IntegrationAdvancedScenarioCatalog.ToolChoiceObjectScenarioId);
    }

    private static IntegrationScenario FindScenario(string scenarioId)
    {
        var scenarios = IntegrationAdvancedScenarioCatalog.For(LlmHostKind.Ollama);
        return scenarios.First(x => x.Id.Value == scenarioId);
    }
}
