using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace iSukces.Llm.Common.Recordings;

/// <summary>
///     Redakcja nagłówków i treści w nagraniach. Nagranie nie może zawierać sekretów,
///     więc nagłówki autoryzacyjne są zastępowane symbolicznym placeholderem, a nazwa
///     zredagowanego nagłówka trafia do nagrania. Analogicznie maskowane są wrażliwe
///     pola w treści JSON.
/// </summary>
public static class LlmRecordingRedactor
{
    /// <summary>
    ///     Wartość zastępująca sekret w nagraniu.
    /// </summary>
    public const string Placeholder = "***redacted***";

    private static readonly string[] SensitiveHeaders =
    [
        "authorization",
        "proxy-authorization",
        "x-api-key",
        "api-key",
        "cookie",
        "set-cookie"
    ];

    /// <summary>
    ///     Sprawdza, czy nagłówek zawiera sekret.
    /// </summary>
    /// <param name="headerName">Nazwa nagłówka.</param>
    public static bool IsSensitive(string headerName)
    {
        ArgumentNullException.ThrowIfNull(headerName);

        foreach (var sensitive in SensitiveHeaders)
        {
            if (string.Equals(headerName, sensitive, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }

    /// <summary>
    ///     Zastępuje wartości nagłówków zawierających sekrety placeholderem.
    /// </summary>
    /// <param name="headers">Nagłówki do zredagowania.</param>
    /// <param name="redactedHeaderNames">Nazwy nagłówków, których wartość została zredagowana.</param>
    public static IReadOnlyDictionary<string, string> Redact(
        IReadOnlyDictionary<string, string> headers,
        out IReadOnlyList<string> redactedHeaderNames)
    {
        return Redact(headers, LlmRecordingRedactionOptions.Default, out redactedHeaderNames);
    }

    /// <summary>
    ///     Zastępuje wartości nagłówków zawierających sekrety placeholderem, zgodnie
    ///     z konfiguracją redakcji.
    /// </summary>
    /// <param name="headers">Nagłówki do zredagowania.</param>
    /// <param name="options">Konfiguracja redakcji.</param>
    /// <param name="redactedHeaderNames">Nazwy nagłówków, których wartość została zredagowana.</param>
    public static IReadOnlyDictionary<string, string> Redact(
        IReadOnlyDictionary<string, string> headers,
        LlmRecordingRedactionOptions options,
        out IReadOnlyList<string> redactedHeaderNames)
    {
        ArgumentNullException.ThrowIfNull(headers);
        ArgumentNullException.ThrowIfNull(options);

        var result = new Dictionary<string, string>(headers.Count, StringComparer.OrdinalIgnoreCase);
        var redacted = new List<string>();

        foreach (var header in headers)
        {
            if (options.IsSensitiveHeader(header.Key))
            {
                result[header.Key] = Placeholder;
                redacted.Add(header.Key);
                continue;
            }

            result[header.Key] = header.Value;
        }

        redactedHeaderNames = redacted;
        return result;
    }

    /// <summary>
    ///     Maskuje wrażliwe pola w treści JSON. Treść, która nie jest poprawnym
    ///     JSON-em, jest zwracana bez zmian - nagranie ma wiernie odtwarzać to,
    ///     co host zwrócił.
    /// </summary>
    /// <param name="content">Treść do zredagowania.</param>
    /// <param name="options">Konfiguracja redakcji.</param>
    public static LlmRedactedContent RedactContent(string? content, LlmRecordingRedactionOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        if (string.IsNullOrWhiteSpace(content))
            return new LlmRedactedContent(content, []);

        JToken root;
        try
        {
            root = JToken.Parse(content);
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            // Treść nie jest poprawnym JSON-em - nie ma czego maskować.
            return new LlmRedactedContent(content, []);
        }

        var redactedFields = new List<string>();
        RedactToken(root, string.Empty, options, redactedFields);

        if (redactedFields.Count == 0)
            return new LlmRedactedContent(content, []);

        var json = root.ToString(Newtonsoft.Json.Formatting.None);
        return new LlmRedactedContent(json, redactedFields);
    }

    private static void RedactToken(
        JToken token,
        string path,
        LlmRecordingRedactionOptions options,
        List<string> redactedFields)
    {
        switch (token)
        {
            case JObject jsonObject:
                RedactObject(jsonObject, path, options, redactedFields);
                break;
            case JArray jsonArray:
                RedactArray(jsonArray, path, options, redactedFields);
                break;
        }
    }

    private static void RedactObject(
        JObject jsonObject,
        string path,
        LlmRecordingRedactionOptions options,
        List<string> redactedFields)
    {
        var properties = jsonObject.Properties().ToList();
        foreach (var property in properties)
        {
            var propertyPath = CombinePath(path, property.Name);

            if (options.IsSensitiveField(property.Name))
            {
                property.Value = Placeholder;
                redactedFields.Add(propertyPath);
                continue;
            }

            RedactToken(property.Value, propertyPath, options, redactedFields);
        }
    }

    private static void RedactArray(
        JArray jsonArray,
        string path,
        LlmRecordingRedactionOptions options,
        List<string> redactedFields)
    {
        for (var index = 0; index < jsonArray.Count; index++)
        {
            var itemPath = path + "[" + index + "]";
            RedactToken(jsonArray[index], itemPath, options, redactedFields);
        }
    }

    private static string CombinePath(string path, string name)
    {
        return path.Length == 0 ? name : path + "." + name;
    }
}
