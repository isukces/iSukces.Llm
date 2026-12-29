using System;
using iSukces.Llm.Common.Recordings;
using Xunit;

namespace Bielik.Common.Tests;

/// <summary>
///     Testy wyznaczania klucza wymiany oraz redakcji nagłówków w nagraniach.
/// </summary>
public class RecordingExchangeKeyTests
{
    [Fact]
    public void T01_Exchange_Key_Should_Be_Stable_For_Same_Request()
    {
        var first = LlmRecordingExchangeKey.BuildExchangeId("POST", "/api/chat", """{"model":"llama3.2"}""");
        var second = LlmRecordingExchangeKey.BuildExchangeId("POST", "/api/chat", """{"model":"llama3.2"}""");

        Assert.Equal(first, second);
    }

    [Fact]
    public void T02_Exchange_Key_Should_Differ_For_Different_Body()
    {
        var first = LlmRecordingExchangeKey.BuildExchangeId("POST", "/api/chat", """{"model":"llama3.2"}""");
        var second = LlmRecordingExchangeKey.BuildExchangeId("POST", "/api/chat", """{"model":"llama3.1"}""");

        Assert.NotEqual(first, second);
    }

    [Fact]
    public void T03_Exchange_Key_Should_Differ_For_Different_Method()
    {
        var first = LlmRecordingExchangeKey.BuildExchangeId("POST", "/api/chat", null);
        var second = LlmRecordingExchangeKey.BuildExchangeId("GET", "/api/chat", null);

        Assert.NotEqual(first, second);
    }

    [Fact]
    public void T04_Exchange_Id_Should_Use_Prefix()
    {
        var exchangeId = LlmRecordingExchangeKey.BuildExchangeId("POST", "/api/chat", null);

        Assert.StartsWith(LlmRecordingExchangeKey.ExchangeIdPrefix, exchangeId, StringComparison.Ordinal);
    }

    [Fact]
    public void T05_Redactor_Should_Replace_Authorization_Header()
    {
        var headers = new System.Collections.Generic.Dictionary<string, string>
        {
            ["Authorization"] = "Bearer sekret",
            ["Content-Type"] = "application/json"
        };

        var redacted = LlmRecordingRedactor.Redact(headers, out var redactedNames);

        Assert.Equal(LlmRecordingRedactor.Placeholder, redacted["Authorization"]);
        Assert.Equal("application/json", redacted["Content-Type"]);
        Assert.Contains("Authorization", redactedNames);
    }

    [Fact]
    public void T06_Redactor_Should_Replace_Api_Key_And_Cookie_Headers()
    {
        var headers = new System.Collections.Generic.Dictionary<string, string>
        {
            ["x-api-key"] = "klucz",
            ["Cookie"] = "sesja=1"
        };

        var redacted = LlmRecordingRedactor.Redact(headers, out _);

        Assert.Equal(LlmRecordingRedactor.Placeholder, redacted["x-api-key"]);
        Assert.Equal(LlmRecordingRedactor.Placeholder, redacted["Cookie"]);
    }

    [Fact]
    public void T07_Redactor_Should_Not_Report_Non_Sensitive_Headers()
    {
        var headers = new System.Collections.Generic.Dictionary<string, string>
        {
            ["Accept"] = "application/json"
        };

        var redacted = LlmRecordingRedactor.Redact(headers, out var redactedNames);

        Assert.Equal("application/json", redacted["Accept"]);
        Assert.Empty(redactedNames);
    }
}
