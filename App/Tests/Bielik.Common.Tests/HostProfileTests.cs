using System;
using System.Linq;
using iSukces.Llm.Common;
using iSukces.Llm.Common.Domain;
using iSukces.Llm.Common.Hosts;
using iSukces.Llm.Common.Protocols.Ollama;
using iSukces.Llm.Common.Protocols.OpenAi;
using iSukces.Llm.Common.Schema;
using Newtonsoft.Json.Linq;
using Xunit;

namespace Bielik.Common.Tests;

/// <summary>
///     Testy kontraktowe profili hostów: deklarowane możliwości, adresy bazowe oraz
///     jawne zachowanie w przypadku funkcji nieobsługiwanej przez hosta.
/// </summary>
public class HostProfileTests
{
    [Fact]
    public void T01_All_Hosts_Should_Be_Registered_And_Unique()
    {
        var kinds = LlmHostProfiles.All.Select(x => x.Kind).ToArray();

        Assert.Equal(kinds.Length, kinds.Distinct().Count());
        Assert.Equal(LlmHostKind.OpenAiCompatible, LlmHostProfiles.OpenAiCompatible.Kind);
        Assert.Equal(LlmHostKind.OpenAi, LlmHostProfiles.OpenAi.Kind);
        Assert.Equal(LlmHostKind.LmStudio, LlmHostProfiles.LmStudio.Kind);
        Assert.Equal(LlmHostKind.Ollama, LlmHostProfiles.Ollama.Kind);
        Assert.Equal(LlmHostKind.OllamaOpenAiCompatible, LlmHostProfiles.OllamaOpenAiCompatible.Kind);
        Assert.Equal(LlmHostKind.Jan, LlmHostProfiles.Jan.Kind);
        Assert.Equal(LlmHostKind.LlamaCpp, LlmHostProfiles.LlamaCpp.Kind);
    }

    [Fact]
    public void T02_Get_By_Kind_Should_Return_Profile()
    {
        var profile = LlmHostProfiles.Get(LlmHostKind.LmStudio);

        Assert.Same(LlmHostProfiles.LmStudio, profile);
    }

    [Fact]
    public void T03_Get_By_Unknown_Kind_Should_Throw()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => LlmHostProfiles.Get((LlmHostKind)999));
    }

    [Fact]
    public void T04_OpenAi_Compatible_Hosts_Should_Declare_Common_Capabilities()
    {
        var hosts = new[]
        {
            LlmHostProfiles.OpenAi,
            LlmHostProfiles.LmStudio,
            LlmHostProfiles.OllamaOpenAiCompatible,
            LlmHostProfiles.Jan,
            LlmHostProfiles.LlamaCpp
        };

        foreach (var host in hosts)
        {
            Assert.True(host.Supports(LlmHostCapabilities.Chat), host.Name);
            Assert.True(host.Supports(LlmHostCapabilities.ModelsList), host.Name);
            Assert.True(host.Supports(LlmHostCapabilities.Tools), host.Name);
            Assert.True(host.Supports(LlmHostCapabilities.StructuredResponse), host.Name);
            Assert.True(host.Supports(LlmHostCapabilities.Authentication), host.Name);
        }
    }

    [Fact]
    public void T05_Native_Ollama_Should_Not_Declare_Tool_Choice()
    {
        Assert.False(LlmHostProfiles.Ollama.Supports(LlmHostCapabilities.ToolChoice));
        Assert.True(LlmHostProfiles.Ollama.Supports(LlmHostCapabilities.Tools));
    }

    [Fact]
    public void T06_All_Hosts_Should_Declare_Streaming()
    {
        foreach (var host in LlmHostProfiles.All)
            Assert.True(host.Supports(LlmHostCapabilities.Streaming), host.Name);
    }

    [Fact]
    public void T07_DescribeCapabilities_Should_List_Only_Declared_Capabilities()
    {
        var declared = LlmHostProfiles.Ollama.DescribeCapabilities();

        Assert.Contains("Tools", declared);
        Assert.Contains("Streaming", declared);
        Assert.DoesNotContain("ToolChoice", declared);
    }

    [Fact]
    public void T08_DescribeMissingCapabilities_Should_List_Not_Declared_Capabilities()
    {
        var missing = LlmHostProfiles.Ollama.DescribeMissingCapabilities();

        Assert.Contains("ToolChoice", missing);
        Assert.DoesNotContain("Streaming", missing);
        Assert.DoesNotContain("Tools", missing);
    }

    [Fact]
    public void T09_Profiles_Should_Declare_Version_And_Confirmation_State()
    {
        foreach (var host in LlmHostProfiles.All)
        {
            Assert.False(string.IsNullOrWhiteSpace(host.HostVersion), host.Name);
            Assert.False(string.IsNullOrWhiteSpace(host.Notes), host.Name);
        }

        // Wersja hosta potwierdzona testem integracyjnym - Ollama 0.40.26.
        // Pozostałe profile opisano na podstawie dokumentacji i testów offline.
        var confirmed = LlmHostProfiles.All.Where(x => x.VersionConfirmed).ToArray();

        Assert.Contains(LlmHostProfiles.Ollama, confirmed);
        Assert.All(confirmed, x => Assert.False(string.IsNullOrWhiteSpace(x.HostVersion), x.Name));
    }

    [Fact]
    public void T10_Default_Base_Addresses_Should_Be_Absolute_And_Unique()
    {
        var addresses = LlmHostProfiles.All.Select(x => x.DefaultBaseAddress).ToArray();

        Assert.Equal(addresses.Length, addresses.Distinct().Count());
        foreach (var address in addresses)
            Assert.True(Uri.IsWellFormedUriString(address, UriKind.Absolute), address);
    }

    [Fact]
    public void T11_OpenAi_Protocol_Should_Expose_OpenAi_Profile_By_Default()
    {
        var protocol = new OpenAiProtocol();

        Assert.Equal(LlmHostKind.OpenAi, protocol.HostProfile.Kind);
        Assert.Equal(JSchemaFeatures.DoNotUseReferences, protocol.GetFeatures());
    }

    [Fact]
    public void T12_OpenAi_Protocol_Should_Accept_Explicit_Host_Profile()
    {
        var protocol = new OpenAiProtocol(LlmHostProfiles.LmStudio);

        Assert.Equal(LlmHostKind.LmStudio, protocol.HostProfile.Kind);
        Assert.Equal(JSchemaFeatures.DoNotUseReferences, protocol.GetFeatures());
    }

    [Fact]
    public void T13_Ollama_Protocol_Should_Expose_Native_Profile_By_Default()
    {
        var protocol = new OllamaProtocol();

        Assert.Equal(LlmHostKind.Ollama, protocol.HostProfile.Kind);
        Assert.Equal(JSchemaFeatures.Default, protocol.GetFeatures());
    }

    [Fact]
    public void T14_Factory_Should_Create_Protocol_Matching_Host_Kind()
    {
        var ollama = LlmHostFactory.CreateProtocol(LlmHostKind.Ollama);
        var lmStudio = LlmHostFactory.CreateProtocol(LlmHostKind.LmStudio);
        var jan = LlmHostFactory.CreateProtocol(LlmHostKind.Jan);

        Assert.IsType<OllamaProtocol>(ollama);
        Assert.IsType<OpenAiProtocol>(lmStudio);
        Assert.IsType<OpenAiProtocol>(jan);
        Assert.Equal(LlmHostKind.Jan, jan.HostProfile.Kind);
    }

    [Fact]
    public void T15_Factory_Should_Keep_Protocol_Paths_Consistent_With_Host()
    {
        var ollama = LlmHostFactory.CreateProtocol(LlmHostKind.Ollama);
        var lmStudio = LlmHostFactory.CreateProtocol(LlmHostKind.LmStudio);

        Assert.Equal("/api/chat", ollama.ChatCompletionsPath);
        Assert.Equal("/api/tags", ollama.ModelsPath);
        Assert.Equal("/chat/completions", lmStudio.ChatCompletionsPath);
        Assert.Equal("/models", lmStudio.ModelsPath);
    }

    [Fact]
    public void T16_EnsureSupported_Should_Throw_For_Not_Supported_Capability()
    {
        ILlmProtocol protocol = new OllamaProtocol();

        var exception = Assert.Throws<LlmUnsupportedFeatureException>(
            () => protocol.EnsureSupported(LlmHostCapabilities.ToolChoice));

        Assert.Equal(LlmHostCapabilities.ToolChoice, exception.Capability);
        Assert.Equal(LlmHostKind.Ollama, exception.Profile.Kind);
    }

    [Fact]
    public void T17_EnsureSupported_Should_Not_Throw_For_Supported_Capability()
    {
        ILlmProtocol protocol = new OllamaProtocol();

        protocol.EnsureSupported(LlmHostCapabilities.Tools);
        protocol.EnsureSupported(LlmHostCapabilities.StructuredResponse);
    }

    [Fact]
    public void T18_EnsureConversationSupported_Should_Reject_Tool_Choice_For_Native_Ollama()
    {
        ILlmProtocol protocol = new OllamaProtocol();
        var conversation = new Conversation(new LlmModelId("llama3.2"),
        [
            ConversationMessage.User("Jaka jest pogoda?")
        ])
        {
            Tools      = [CreateWeatherTool()],
            ToolChoice = ToolChoice.Auto
        };

        var exception = Assert.Throws<LlmUnsupportedFeatureException>(
            () => protocol.EnsureConversationSupported(conversation));

        Assert.Equal(LlmHostCapabilities.ToolChoice, exception.Capability);
    }

    [Fact]
    public void T19_EnsureConversationSupported_Should_Accept_Conversation_Without_Optional_Features()
    {
        ILlmProtocol protocol = new OllamaProtocol();
        var conversation = new Conversation(new LlmModelId("llama3.2"),
        [
            ConversationMessage.User("Cześć")
        ]);

        protocol.EnsureConversationSupported(conversation);
    }

    [Fact]
    public void T20_EnsureConversationSupported_Should_Reject_Structured_Response_For_Profile_Without_It()
    {
        var profile = CreateProfile(LlmHostCapabilities.Chat | LlmHostCapabilities.ModelsList);
        ILlmProtocol protocol = new OpenAiProtocol(profile);
        var schema = new JSchema(JObject.Parse("""{"type":"object"}"""));
        var conversation = new Conversation(new LlmModelId("llama3.2"),
        [
            ConversationMessage.User("Podaj dane")
        ])
        {
            ResponseFormat = new ResponseFormat(schema)
        };

        var exception = Assert.Throws<LlmUnsupportedFeatureException>(
            () => protocol.EnsureConversationSupported(conversation));

        Assert.Equal(LlmHostCapabilities.StructuredResponse, exception.Capability);
    }

    [Fact]
    public void T21_Client_Should_Reject_Conversation_With_Unsupported_Feature()
    {
        ILlmProtocol protocol = new OllamaProtocol();
        using var client = new LlmClient(LlmClientOptions.ForAddress("http://localhost:11434"), protocol);

        var conversation = new Conversation(new LlmModelId("llama3.2"),
        [
            ConversationMessage.User("Jaka jest pogoda?")
        ])
        {
            Tools      = [CreateWeatherTool()],
            ToolChoice = ToolChoice.Auto
        };

        Assert.Throws<LlmUnsupportedFeatureException>(
            () => client.CallCompletionsAsync(conversation).GetAwaiter().GetResult());
    }

    [Fact]
    public void T22_Client_Should_Reject_Models_List_For_Profile_Without_It()
    {
        var profile = CreateProfile(LlmHostCapabilities.Chat);
        ILlmProtocol protocol = new OpenAiProtocol(profile);
        using var client = new LlmClient(LlmClientOptions.ForAddress("http://localhost:11434"), protocol);

        Assert.Throws<LlmUnsupportedFeatureException>(
            () => client.GetModelsAsync().GetAwaiter().GetResult());
    }

    [Fact]
    public void T23_Ollama_Profile_Should_Not_Share_Schema_Features_With_OpenAi_Profile()
    {
        Assert.NotEqual(
            LlmHostProfiles.Ollama.SchemaFeatures,
            LlmHostProfiles.OllamaOpenAiCompatible.SchemaFeatures);
    }

    [Fact]
    public void T24_OpenAi_Compatible_Profile_Should_Not_Limit_Schema_Generator()
    {
        // Host nieznany nie ogranicza generatora schematów - ograniczenia wynikają
        // z potwierdzonych właściwości konkretnego hosta.
        Assert.Equal(JSchemaFeatures.Default, LlmHostProfiles.OpenAiCompatible.SchemaFeatures);
    }

    private static LlmHostProfile CreateProfile(LlmHostCapabilities capabilities)
    {
        return new LlmHostProfile(
            LlmHostKind.OpenAiCompatible,
            "Host testowy",
            "http://localhost:9999/v1",
            capabilities,
            JSchemaFeatures.Default,
            "test",
            false,
            false,
            "Profil utworzony na potrzeby testu.");
    }

    private static ToolSpec CreateWeatherTool()
    {
        var parameters = new LlmToolParameters
        {
            Properties = new System.Collections.Generic.Dictionary<string, LlmToolParameterProperty>
            {
                ["location"] = new LlmToolParameterProperty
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
