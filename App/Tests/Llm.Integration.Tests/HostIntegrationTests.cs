using System.Threading.Tasks;
using Xunit;

namespace Llm.Integration.Tests;

/// <summary>
///     Testy integracyjne przeciwko lokalnie uruchomionemu hostowi LLM.
///     Testy są parametryzowane scenariuszami z katalogu scenariuszy, a pomijanie
///     wynika z trybu pracy i z profilu hosta, a nie z osobnych wywołań w każdym teście.
///     Wynik pominięcia nie jest potwierdzeniem możliwości hosta.
/// </summary>
public class HostIntegrationTests
{
    /// <summary>
    ///     Scenariusze wykonywane wobec hosta wskazanego w konfiguracji.
    /// </summary>
    public static TheoryData<IntegrationScenario> Scenarios => new(
        IntegrationScenarioCatalog.For(IntegrationSettings.HostKind));

    [Theory]
    [MemberData(nameof(Scenarios))]
    public async Task T01_Should_fulfill_scenario_expectation(IntegrationScenario scenario)
    {
        var context = IntegrationSettings.CreateContext(scenario);

        var reason = await context.GetSkipReasonAsync();
        if (reason is not null)
            Assert.Skip(reason);

        await IntegrationScenarioRunner.RunAsync(context, scenario);
    }
}
