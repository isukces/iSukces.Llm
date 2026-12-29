using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace iSukces.Llm.Common;

/// <summary>
///     Realna implementacja warstwy transportu - wykonuje żądanie przez <see cref="HttpClient" />.
///     Klient HTTP jest wstrzykiwany, dzięki czemu testy mogą podstawić własny
///     <see cref="HttpMessageHandler" />.
/// </summary>
public sealed class HttpLlmTransport : ILlmTransport, IDisposable
{
    private readonly HttpClient _httpClient;
    private readonly bool       _ownsHttpClient;
    private bool                _disposed;

    /// <summary>
    ///     Tworzy transport na podstawie wstrzykniętego klienta HTTP. Klient nie jest
    ///     zwalniany przez ten obiekt - właścicielem pozostaje caller.
    /// </summary>
    public HttpLlmTransport(HttpClient httpClient)
        : this(httpClient, false)
    {
    }

    /// <summary>
    ///     Tworzy transport na podstawie wstrzykniętego klienta HTTP.
    /// </summary>
    /// <param name="httpClient">Klient HTTP używany do wykonywania żądań.</param>
    /// <param name="ownsHttpClient">
    ///     <c>true</c>, gdy transport ma zwolnić klient HTTP przy <see cref="Dispose" />.
    /// </param>
    public HttpLlmTransport(HttpClient httpClient, bool ownsHttpClient)
    {
        ArgumentNullException.ThrowIfNull(httpClient);
        _httpClient     = httpClient;
        _ownsHttpClient = ownsHttpClient;
    }

    /// <inheritdoc />
    public async Task<LlmTransportResponse> SendAsync(LlmTransportRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        using var message = new HttpRequestMessage(request.Method, request.Uri);

        if (request.JsonBody is not null)
            message.Content = new StringContent(request.JsonBody, Encoding.UTF8, "application/json");

        foreach (var header in request.Headers)
            message.Headers.TryAddWithoutValidation(header.Key, header.Value);

        var response = await _httpClient
            .SendAsync(message, HttpCompletionOption.ResponseHeadersRead, cancellationToken)
            .ConfigureAwait(false);

        var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        AddHeaders(headers, response.Headers);
        AddHeaders(headers, response.Content.Headers);

        var stream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);

        return new LlmTransportResponse(response.StatusCode, headers, stream, response);
    }

    private static void AddHeaders(IDictionary<string, string> target, HttpHeaders source)
    {
        foreach (var header in source)
        {
            var value = string.Join(",", header.Value);
            target[header.Key] = value;
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;
        if (_ownsHttpClient)
            _httpClient.Dispose();
    }
}
