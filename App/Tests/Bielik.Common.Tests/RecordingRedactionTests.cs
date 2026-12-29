using System;
using System.Collections.Generic;
using System.Net;
using iSukces.Llm.Common;
using iSukces.Llm.Common.Hosts;
using iSukces.Llm.Common.Recordings;
using Xunit;

namespace Bielik.Common.Tests;

/// <summary>
///     Testy redakcji sekretów w nagraniach: maskowanie nagłówków, maskowanie pól
///     w treści JSON, zapis informacji o miejscach redakcji oraz skanowanie magazynu
///     pod kątem typowych wzorców sekretów.
/// </summary>
public class RecordingRedactionTests
{
    [Fact]
    public void T01_Redactor_Should_Mask_Sensitive_Fields_In_Json_Body()
    {
        var body = """{"model":"llama3.2","api_key":"sekret","messages":[{"content":"cześć"}]}""";

        var redacted = LlmRecordingRedactor.RedactContent(body, LlmRecordingRedactionOptions.Default);

        Assert.NotNull(redacted.Content);
        Assert.DoesNotContain("sekret", redacted.Content);
        Assert.Contains(LlmRecordingRedactor.Placeholder, redacted.Content);
        Assert.Contains("api_key", redacted.RedactedFields);
        Assert.True(redacted.HasRedactions);
    }

    [Fact]
    public void T02_Redactor_Should_Keep_Content_Without_Sensitive_Fields()
    {
        var body = """{"model":"llama3.2","messages":[{"content":"cześć"}]}""";

        var redacted = LlmRecordingRedactor.RedactContent(body, LlmRecordingRedactionOptions.Default);

        Assert.Equal(body, redacted.Content);
        Assert.Empty(redacted.RedactedFields);
        Assert.False(redacted.HasRedactions);
    }

    [Fact]
    public void T03_Redactor_Should_Keep_Non_Json_Content_Unchanged()
    {
        var body = "to nie jest json";

        var redacted = LlmRecordingRedactor.RedactContent(body, LlmRecordingRedactionOptions.Default);

        Assert.Equal(body, redacted.Content);
        Assert.Empty(redacted.RedactedFields);
    }

    [Fact]
    public void T04_Redactor_Should_Mask_Nested_Sensitive_Fields()
    {
        var body = """{"outer":{"inner":{"password":"sekret"}}}""";

        var redacted = LlmRecordingRedactor.RedactContent(body, LlmRecordingRedactionOptions.Default);

        Assert.NotNull(redacted.Content);
        Assert.DoesNotContain("sekret", redacted.Content);
        Assert.Contains("outer.inner.password", redacted.RedactedFields);
    }

    [Fact]
    public void T05_Redaction_Options_Should_Allow_Custom_Field_List()
    {
        var options = new LlmRecordingRedactionOptions(sensitiveFields: ["token"]);

        var redacted = LlmRecordingRedactor.RedactContent("""{"token":"abc","api_key":"def"}""", options);

        Assert.NotNull(redacted.Content);
        Assert.DoesNotContain("abc", redacted.Content);
        Assert.Contains("def", redacted.Content);
        Assert.Contains("token", redacted.RedactedFields);
    }

    [Fact]
    public void T06_Sanitizer_Should_Record_Redaction_Places_In_Exchange()
    {
        var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["Authorization"] = "Bearer sekret",
            ["Content-Type"] = "application/json"
        };

        var request = new LlmTransportRequest(
            System.Net.Http.HttpMethod.Post,
            new Uri("http://localhost:11434/api/chat"),
            headers,
            """{"model":"llama3.2","api_key":"sekret"}""");

        var responseHeaders = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["Set-Cookie"] = "session=sekret"
        };

        var capture = new LlmRecordingCapture(request, HttpStatusCode.OK, responseHeaders, "{}");
        var metadata = CreateMetadata();

        var exchange = LlmRecordingSanitizer.CreateExchange(capture, metadata);

        Assert.Equal(LlmRecordingRedactor.Placeholder, exchange.Request.Headers["Authorization"]);
        Assert.Equal(LlmRecordingRedactor.Placeholder, exchange.Response.Headers["Set-Cookie"]);
        Assert.Equal("application/json", exchange.Request.Headers["Content-Type"]);
        Assert.Contains("Authorization", exchange.Redaction.RedactedHeaders);
        Assert.Contains("Set-Cookie", exchange.Redaction.RedactedHeaders);
        Assert.Contains("api_key", exchange.Redaction.RedactedFields);
        Assert.False(exchange.Redaction.IsEmpty);
    }

    [Fact]
    public void T07_Sanitizer_Should_Not_Redact_Response_Body_When_Disabled()
    {
        var request = new LlmTransportRequest(
            System.Net.Http.HttpMethod.Post,
            new Uri("http://localhost:11434/api/chat"),
            new Dictionary<string, string>(),
            """{"model":"llama3.2"}""");

        var responseHeaders = new Dictionary<string, string>();
        var capture = new LlmRecordingCapture(request, HttpStatusCode.OK, responseHeaders, """{"api_key":"sekret"}""");
        var metadata = CreateMetadata();

        var exchange = LlmRecordingSanitizer.CreateExchange(
            capture,
            metadata,
            LlmRecordingRedactionOptions.HeadersOnly);

        Assert.Equal("""{"api_key":"sekret"}""", exchange.Response.Body);
        Assert.Empty(exchange.Redaction.RedactedFields);
    }

    [Fact]
    public void T08_Secret_Scanner_Should_Find_Token_In_Content()
    {
        var findings = LlmRecordingSecretScanner.Scan("""{"api_key":"sk-abcdefghijklmnopqrstuv"}""");

        Assert.NotEmpty(findings);
    }

    [Fact]
    public void T09_Secret_Scanner_Should_Not_Find_Secret_In_Redacted_Recording()
    {
        var request = new LlmTransportRequest(
            System.Net.Http.HttpMethod.Post,
            new Uri("http://localhost:11434/api/chat"),
            new Dictionary<string, string>(),
            """{"model":"llama3.2","api_key":"sk-abcdefghijklmnopqrstuv"}""");

        var capture = new LlmRecordingCapture(
            request,
            HttpStatusCode.OK,
            new Dictionary<string, string>(),
            "{}");

        var exchange = LlmRecordingSanitizer.CreateExchange(capture, CreateMetadata());

        var findings = LlmRecordingSecretScanner.Scan(exchange);

        Assert.Empty(findings);
    }

    [Fact]
    public void T10_Redaction_Profiles_Should_Return_Registered_Options()
    {
        try
        {
            var options = new LlmRecordingRedactionOptions(sensitiveFields: ["token"]);
            LlmRecordingRedactionProfiles.Register(LlmHostKind.OpenAi, options);

            var actual = LlmRecordingRedactionProfiles.Get(LlmHostKind.OpenAi);

            Assert.Same(options, actual);
        }
        finally
        {
            LlmRecordingRedactionProfiles.Reset(LlmHostKind.OpenAi);
        }
    }

    private static LlmRecordingMetadata CreateMetadata()
    {
        return new LlmRecordingMetadata(
            new DateTimeOffset(2026, 12, 29, 10, 0, 0, TimeSpan.Zero),
            LlmHostKind.Ollama,
            LlmProtocolVariant.NativeOllama,
            "0.40.26",
            new LlmModelId("llama3.2"),
            new LlmScenarioId("chat-basic"));
    }
}
