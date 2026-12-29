using System;
using System.Collections.Generic;
using iSukces.Llm.Common;
using iSukces.Llm.Common.Hosts;
using iSukces.Llm.Common.Recordings;
using Xunit;

namespace Bielik.Common.Tests;

/// <summary>
///     Testy modelu nagrania: typy domenowe, walidacja metadanych oraz kompletność
///     informacji o pozyskaniu nagrania.
/// </summary>
public class RecordingModelTests
{
    [Fact]
    public void T01_Metadata_Should_Keep_All_Acquisition_Information()
    {
        var capturedAt = new DateTimeOffset(2026, 12, 29, 10, 0, 0, TimeSpan.Zero);
        var metadata = CreateMetadata(capturedAt);

        Assert.Equal(capturedAt, metadata.CapturedAt);
        Assert.Equal(LlmHostKind.Ollama, metadata.HostKind);
        Assert.Equal(LlmProtocolVariant.NativeOllama, metadata.ProtocolVariant);
        Assert.Equal("0.40.26", metadata.HostVersion);
        Assert.Equal("llama3.2", metadata.Model.Value);
        Assert.Equal("chat-basic", metadata.ScenarioId.Value);
        Assert.Equal(LlmRecordingOrigin.RealSystem, metadata.Origin);
        Assert.True(metadata.IsFromRealSystem);
    }

    [Fact]
    public void T02_Metadata_Should_Reject_Protocol_Variant_Not_Matching_Host_Kind()
    {
        var exception = Assert.Throws<ArgumentException>(() => new LlmRecordingMetadata(
            DateTimeOffset.Now,
            LlmHostKind.Ollama,
            LlmProtocolVariant.OpenAiCompatible,
            "0.40.26",
            new LlmModelId("llama3.2"),
            new LlmScenarioId("chat-basic")));

        Assert.Equal("protocolVariant", exception.ParamName);
    }

    [Fact]
    public void T03_Metadata_Should_Reject_Unknown_Host_Kind()
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() => new LlmRecordingMetadata(
            DateTimeOffset.Now,
            (LlmHostKind)999,
            LlmProtocolVariant.OpenAiCompatible,
            "0.40.26",
            new LlmModelId("llama3.2"),
            new LlmScenarioId("chat-basic")));

        Assert.Equal("hostKind", exception.ParamName);
    }

    [Fact]
    public void T04_Metadata_Should_Reject_Empty_Host_Version()
    {
        var exception = Assert.Throws<ArgumentException>(() => new LlmRecordingMetadata(
            DateTimeOffset.Now,
            LlmHostKind.Ollama,
            LlmProtocolVariant.NativeOllama,
            "  ",
            new LlmModelId("llama3.2"),
            new LlmScenarioId("chat-basic")));

        Assert.Equal("hostVersion", exception.ParamName);
    }

    [Fact]
    public void T05_Metadata_Should_Report_Age_Relative_To_Given_Moment()
    {
        var capturedAt = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
        var metadata = CreateMetadata(capturedAt);
        var moment = new DateTimeOffset(2026, 7, 1, 0, 0, 0, TimeSpan.Zero);

        var age = metadata.AgeAt(moment);

        Assert.Equal(TimeSpan.FromDays(181), age);
    }

    [Fact]
    public void T06_Protocol_Variant_Should_Follow_Host_Kind()
    {
        Assert.Equal(LlmProtocolVariant.NativeOllama, LlmHostKind.Ollama.FromHostKind());
        Assert.Equal(LlmProtocolVariant.OpenAiCompatible, LlmHostKind.OpenAi.FromHostKind());
        Assert.Equal(LlmProtocolVariant.OpenAiCompatible, LlmHostKind.LmStudio.FromHostKind());
        Assert.Equal(LlmProtocolVariant.OpenAiCompatible, LlmHostKind.OllamaOpenAiCompatible.FromHostKind());
    }

    [Fact]
    public void T07_Recorded_Request_Should_Keep_Method_Path_Headers_And_Body()
    {
        var headers = new Dictionary<string, string> { ["Content-Type"] = "application/json" };
        var request = new LlmRecordedRequest("POST", "/api/chat", headers, """{"model":"llama3.2"}""");

        Assert.Equal("POST", request.Method);
        Assert.Equal("/api/chat", request.Path);
        Assert.Equal("""{"model":"llama3.2"}""", request.Body);
        Assert.Equal("application/json", request.Headers["Content-Type"]);
    }

    [Fact]
    public void T08_Recorded_Request_Should_Reject_Empty_Method_And_Path()
    {
        var headers = new Dictionary<string, string>();

        Assert.Throws<ArgumentException>(() => new LlmRecordedRequest(" ", "/api/chat", headers));
        Assert.Throws<ArgumentException>(() => new LlmRecordedRequest("POST", " ", headers));
    }

    [Fact]
    public void T09_Recorded_Response_Should_Recognize_Success_Status()
    {
        var headers = new Dictionary<string, string>();

        var success = new LlmRecordedResponse(200, headers, "{}");
        var failure = new LlmRecordedResponse(500, headers, "{}");

        Assert.True(success.IsSuccessStatusCode);
        Assert.False(failure.IsSuccessStatusCode);
    }

    [Fact]
    public void T10_Recorded_Exchange_Should_Combine_Request_Response_And_Metadata()
    {
        var metadata = CreateMetadata(DateTimeOffset.Now);
        var request = new LlmRecordedRequest("POST", "/api/chat", new Dictionary<string, string>());
        var response = new LlmRecordedResponse(200, new Dictionary<string, string>(), "{}");

        var exchange = new LlmRecordedExchange("exchange-01", metadata, request, response);

        Assert.Equal("exchange-01", exchange.ExchangeId);
        Assert.Same(metadata, exchange.Metadata);
        Assert.Same(request, exchange.Request);
        Assert.Same(response, exchange.Response);
    }

    [Fact]
    public void T11_Recorded_Exchange_Should_Reject_Empty_Exchange_Id()
    {
        var metadata = CreateMetadata(DateTimeOffset.Now);
        var request = new LlmRecordedRequest("POST", "/api/chat", new Dictionary<string, string>());
        var response = new LlmRecordedResponse(200, new Dictionary<string, string>(), "{}");

        var exception = Assert.Throws<ArgumentException>(
            () => new LlmRecordedExchange(" ", metadata, request, response));

        Assert.Equal("exchangeId", exception.ParamName);
    }

    [Fact]
    public void T12_Recording_Factory_Should_Split_Uri_Into_Method_And_Path()
    {
        var headers = new Dictionary<string, string>();
        var request = new LlmTransportRequest(
            System.Net.Http.HttpMethod.Post,
            new Uri("http://localhost:11434/api/chat?stream=false"),
            headers,
            """{"model":"llama3.2"}""");

        var recorded = LlmRecordingFactory.CreateRequest(request, headers);

        Assert.Equal("POST", recorded.Method);
        Assert.Equal("/api/chat?stream=false", recorded.Path);
        Assert.Equal("""{"model":"llama3.2"}""", recorded.Body);
    }

    [Fact]
    public void T13_Recording_Factory_Should_Create_Response_From_Transport_Response()
    {
        var headers = new Dictionary<string, string> { ["Content-Type"] = "application/json" };
        using var stream = new System.IO.MemoryStream("{}"u8.ToArray());
        using var response = new LlmTransportResponse(System.Net.HttpStatusCode.OK, headers, stream);

        var recorded = LlmRecordingFactory.CreateResponse(response, "{}");

        Assert.Equal(200, recorded.StatusCode);
        Assert.True(recorded.IsSuccessStatusCode);
        Assert.Equal("{}", recorded.Body);
    }

    [Fact]
    public void T14_Scenario_Id_Should_Reject_Invalid_Characters()
    {
        Assert.Throws<ArgumentException>(() => new LlmScenarioId("zły identyfikator"));
        Assert.Throws<ArgumentException>(() => new LlmScenarioId(new string('a', 65)));
    }

    private static LlmRecordingMetadata CreateMetadata(DateTimeOffset capturedAt)
    {
        return new LlmRecordingMetadata(
            capturedAt,
            LlmHostKind.Ollama,
            LlmProtocolVariant.NativeOllama,
            "0.40.26",
            new LlmModelId("llama3.2"),
            new LlmScenarioId("chat-basic"));
    }
}
