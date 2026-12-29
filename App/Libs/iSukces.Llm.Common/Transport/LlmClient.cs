#pragma warning disable CS0618
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using iSukces.Llm.Common.Domain;
using iSukces.Llm.Common.Hosts;
using iSukces.Llm.Common.Streaming;

namespace iSukces.Llm.Common;

/// <summary>
///     Transport HTTP do hosta LLM. Klient nie zna ścieżek wywołań - wynikają one z protokołu
///     (<see cref="ILlmProtocol" />), a adres bazowy, uwierzytelnianie, timeout i diagnostyka
///     są przekazywane przez <see cref="LlmClientOptions" />. Wykonanie żądania jest delegowane
///     do warstwy <see cref="ILlmTransport" />, dzięki czemu można podstawić implementację
///     nagrywającą albo odtwarzającą odpowiedzi.
/// </summary>
public class LlmClient : IDisposable
{
    private readonly bool       _ownsHttpClient;
    private readonly ILlmProtocol _protocol;
    private readonly LlmClientOptions _options;
    private readonly Uri _baseUri;
    private readonly ILlmTransport _transport;
    private readonly HttpClient? _ownedHttpClient;
    private bool _disposed;

    /// <summary>
    ///     Tworzy klienta z własnym <see cref="HttpClient" />.
    /// </summary>
    public LlmClient(LlmClientOptions options, ILlmProtocol protocol)
        : this(options, protocol, null)
    {
    }

    /// <summary>
    ///     Tworzy klienta z własnym <see cref="HttpClient" /> na podstawie adresu bazowego.
    /// </summary>
    public LlmClient(string baseAddress, ILlmProtocol protocol)
        : this(LlmClientOptions.ForAddress(baseAddress), protocol, null)
    {
    }

    /// <summary>
    ///     Tworzy klienta z wstrzykniętym <see cref="HttpClient" />. Wstrzyknięty klient nie jest
    ///     zwalniany przez ten obiekt - właścicielem pozostaje caller.
    /// </summary>
    public LlmClient(LlmClientOptions options, ILlmProtocol protocol, HttpClient? httpClient)
        : this(options, protocol, CreateHttpTransport(options, httpClient, out var ownedClient), ownedClient is not null)
    {
        _ownedHttpClient = ownedClient;
    }

    /// <summary>
    ///     Tworzy klienta z wstrzykniętą warstwą transportu. Warstwa transportu jest w pełni
    ///     odpowiedzialna za wykonanie żądania - klient zajmuje się wyłącznie obsługą błędów,
    ///     diagnostyką i interpretacją odpowiedzi.
    /// </summary>
    public LlmClient(LlmClientOptions options, ILlmProtocol protocol, ILlmTransport transport, bool ownsTransport = false)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(protocol);
        ArgumentNullException.ThrowIfNull(transport);

        if (string.IsNullOrWhiteSpace(options.BaseAddress))
            throw new ArgumentException("Adres bazowy hosta nie może być pusty.", nameof(options));

        _options   = options;
        _protocol  = protocol;
        _baseUri   = new Uri(options.BaseAddress, UriKind.Absolute);
        _transport = transport;
        _ownsHttpClient = ownsTransport;
    }

    /// <summary>
    ///     Warstwa transportu używana przez klienta.
    /// </summary>
    public ILlmTransport Transport => _transport;

    /// <summary>
    ///     Zdarzenie diagnostyczne zgłaszane po każdym żądaniu HTTP. Nie zawiera sekretów.
    /// </summary>
    public event EventHandler<LlmDiagnosticEvent>? Diagnostic;

    /// <summary>
    ///     Protokół używany przez klienta.
    /// </summary>
    public ILlmProtocol Protocol => _protocol;

    /// <summary>
    ///     Adres bazowy hosta.
    /// </summary>
    public Uri BaseAddress => _baseUri;

    /// <summary>
    ///     Wykonuje rozmowę z modelem i zwraca odpowiedź w dotychczasowym formacie.
    /// </summary>
    public Task<TOut> CallCompletions(ChatRequest chatRequest)
    {
        ArgumentNullException.ThrowIfNull(chatRequest);
        return CallCompletionsAsync(chatRequest, CancellationToken.None);
    }

    /// <summary>
    ///     Wykonuje rozmowę z modelem i zwraca odpowiedź w dotychczasowym formacie.
    /// </summary>
    public async Task<TOut> CallCompletionsAsync(ChatRequest chatRequest, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(chatRequest);

        var requestJson = _protocol.Serialize(chatRequest, true);
        var responseJson = await SendJsonAsync(HttpMethod.Post, _protocol.ChatCompletionsPath, requestJson, cancellationToken)
            .ConfigureAwait(false);
        return _protocol.DeserializeChatResponse(responseJson);
    }

    /// <summary>
    ///     Wykonuje rozmowę z modelem i zwraca odpowiedź w modelu domenowym.
    /// </summary>
    public async Task<ConversationResponse> CallCompletionsAsync(Conversation conversation, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(conversation);

        // Funkcje nieobsługiwane przez hosta są zgłaszane jawnie, a nie pomijane po cichu.
        _protocol.EnsureConversationSupported(conversation);

        var requestJson = _protocol.Serialize(conversation, true);
        var responseJson = await SendJsonAsync(HttpMethod.Post, _protocol.ChatCompletionsPath, requestJson, cancellationToken)
            .ConfigureAwait(false);
        return _protocol.DeserializeConversationResponse(responseJson);
    }

    /// <summary>
    ///     Wykonuje rozmowę z modelem w trybie strumieniowym i zwraca kolejne zdarzenia
    ///     odpowiedzi. Zakończenie, anulowanie i błąd mają rozróżnialne wyniki:
    ///     zakończenie to zdarzenie <see cref="LlmCompletedEvent" />, anulowanie jest
    ///     zgłaszane jako <see cref="OperationCanceledException" />, a błąd transportu
    ///     jako <see cref="LlmTransportException" />.
    /// </summary>
    public async IAsyncEnumerable<LlmStreamEvent> CallCompletionsStreamAsync(
        Conversation conversation,
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(conversation);

        _protocol.EnsureConversationSupported(conversation);
        _protocol.EnsureSupported(LlmHostCapabilities.Streaming);

        var requestJson = _protocol.SerializeStreaming(conversation, true);

        using var response = await SendStreamRequestAsync(requestJson, cancellationToken).ConfigureAwait(false);

        await foreach (var streamEvent in LlmStreamReader.ReadAsync(response, _protocol, cancellationToken).ConfigureAwait(false))
            yield return streamEvent;
    }

    /// <summary>
    ///     Wykonuje rozmowę z modelem w trybie strumieniowym i zwraca złożoną odpowiedź
    ///     wraz z informacją o sposobie zakończenia strumienia.
    /// </summary>
    public async Task<LlmStreamResult> CallCompletionsStreamingAsync(
        Conversation conversation,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(conversation);

        var accumulator = new LlmStreamAccumulator();
        var finishReason = FinishReason.Unknown;
        var usage        = new TokenUsage();
        var id           = string.Empty;
        var model        = conversation.Model;

        try
        {
            await foreach (var streamEvent in CallCompletionsStreamAsync(conversation, cancellationToken).ConfigureAwait(false))
            {
                accumulator.Add(streamEvent);

                if (streamEvent is LlmCompletedEvent completed)
                {
                    finishReason = completed.FinishReason;
                    usage        = completed.Usage;
                    id           = completed.Id;
                    model        = completed.Model;
                }
            }
        }
        catch (OperationCanceledException ex) when (cancellationToken.IsCancellationRequested)
        {
            return LlmStreamResult.Cancelled(ex);
        }
        catch (LlmTransportException ex)
        {
            return LlmStreamResult.Failed(ex);
        }

        var response = accumulator.Build(finishReason, usage, id, model);
        return LlmStreamResult.Completed(response);
    }

    /// <summary>
    ///     Zwraca listę modeli udostępnianych przez hosta.
    /// </summary>
    public Task<List<LlmModel>> GetModelsAsync()
    {
        return GetModelsAsync(CancellationToken.None);
    }

    /// <summary>
    ///     Zwraca listę modeli udostępnianych przez hosta.
    /// </summary>
    public async Task<List<LlmModel>> GetModelsAsync(CancellationToken cancellationToken)
    {
        _protocol.EnsureSupported(LlmHostCapabilities.ModelsList);

        var responseJson = await SendJsonAsync(HttpMethod.Get, _protocol.ModelsPath, null, cancellationToken)
            .ConfigureAwait(false);
        return _protocol.DeserializeModels(responseJson);
    }

    /// <summary>
    ///     Buduje pełny adres wywołania z adresu bazowego i ścieżki zależnej od protokołu.
    /// </summary>
    public Uri BuildRequestUri(string path)
    {
        ArgumentNullException.ThrowIfNull(path);

        var basePath = _baseUri.AbsolutePath.TrimEnd('/');
        var suffix  = path.StartsWith('/') ? path : "/" + path;
        var builder = new UriBuilder(_baseUri)
        {
            Path = basePath + suffix
        };
        return builder.Uri;
    }

    private static ILlmTransport CreateHttpTransport(LlmClientOptions options, HttpClient? httpClient, out HttpClient? ownedClient)
    {
        ArgumentNullException.ThrowIfNull(options);

        // Adres bazowy jest sprawdzany przed utworzeniem klienta HTTP, aby błąd
        // był zgłaszany w jednolitej postaci niezależnie od wariantu konstruktora.
        if (string.IsNullOrWhiteSpace(options.BaseAddress))
            throw new ArgumentException("Adres bazowy hosta nie może być pusty.", nameof(options));

        if (httpClient is not null)
        {
            ownedClient = null;
            return new HttpLlmTransport(httpClient);
        }

        var created = new HttpClient
        {
            BaseAddress = new Uri(options.BaseAddress, UriKind.Absolute),
            // Limit czasu obsługuje transport (pozwala odróżnić timeout od anulowania przez użytkownika),
            // więc wewnętrzny limit klienta HTTP zostaje wyłączony.
            Timeout = Timeout.InfiniteTimeSpan
        };

        ownedClient = created;
        return new HttpLlmTransport(created, true);
    }

    private async Task<LlmTransportResponse> SendStreamRequestAsync(string json, CancellationToken cancellationToken)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        var uri = BuildRequestUri(_protocol.ChatCompletionsPath);
        var stopwatch = Stopwatch.StartNew();

        using var timeoutSource = new CancellationTokenSource();
        using var linkedSource  = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeoutSource.Token);

        if (_options.Timeout is { } timeout && timeout > TimeSpan.Zero)
            timeoutSource.CancelAfter(timeout);

        try
        {
            var request = CreateTransportRequest(HttpMethod.Post, uri, json);
            var response = await _transport.SendAsync(request, linkedSource.Token).ConfigureAwait(false);

            if (!response.IsSuccessStatusCode)
            {
                var body = await response.ReadAsStringAsync(linkedSource.Token).ConfigureAwait(false);

                var error = new LlmTransportException(
                    $"Host LLM zwrócił błąd {(int)response.StatusCode} ({response.StatusCode}).",
                    response.StatusCode,
                    Truncate(body),
                    uri.ToString(),
                    HttpMethod.Post.Method);

                ReportDiagnostic(HttpMethod.Post, uri, response.StatusCode, stopwatch.Elapsed, false, error.Message);
                response.Dispose();
                throw error;
            }

            ReportDiagnostic(HttpMethod.Post, uri, response.StatusCode, stopwatch.Elapsed, true, null);
            return response;
        }
        catch (OperationCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            var error = new LlmTransportException(
                $"Przekroczono limit czasu oczekiwania na odpowiedź hosta ({_options.Timeout}).",
                null,
                null,
                uri.ToString(),
                HttpMethod.Post.Method,
                true,
                ex);
            ReportDiagnostic(HttpMethod.Post, uri, null, stopwatch.Elapsed, false, error.Message);
            throw error;
        }
        catch (HttpRequestException ex)
        {
            var error = new LlmTransportException(
                $"Błąd komunikacji z hostem LLM: {ex.Message}",
                null,
                null,
                uri.ToString(),
                HttpMethod.Post.Method,
                false,
                ex);
            ReportDiagnostic(HttpMethod.Post, uri, null, stopwatch.Elapsed, false, error.Message);
            throw error;
        }
    }

    private async Task<string> SendJsonAsync(HttpMethod method, string path, string? json, CancellationToken cancellationToken)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        var uri = BuildRequestUri(path);
        var stopwatch = Stopwatch.StartNew();

        using var timeoutSource = new CancellationTokenSource();
        using var linkedSource  = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeoutSource.Token);

        if (_options.Timeout is { } timeout && timeout > TimeSpan.Zero)
            timeoutSource.CancelAfter(timeout);

        try
        {
            var request = CreateTransportRequest(method, uri, json);

            using var response = await _transport.SendAsync(request, linkedSource.Token).ConfigureAwait(false);

            var body = await response.ReadAsStringAsync(linkedSource.Token).ConfigureAwait(false);

            if (!response.IsSuccessStatusCode)
            {
                var error = new LlmTransportException(
                    $"Host LLM zwrócił błąd {(int)response.StatusCode} ({response.StatusCode}).",
                    response.StatusCode,
                    Truncate(body),
                    uri.ToString(),
                    method.Method);
                ReportDiagnostic(method, uri, response.StatusCode, stopwatch.Elapsed, false, error.Message);
                throw error;
            }

            ReportDiagnostic(method, uri, response.StatusCode, stopwatch.Elapsed, true, null);
            return body;
        }
        catch (OperationCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            var error = new LlmTransportException(
                $"Przekroczono limit czasu oczekiwania na odpowiedź hosta ({_options.Timeout}).",
                null,
                null,
                uri.ToString(),
                method.Method,
                true,
                ex);
            ReportDiagnostic(method, uri, null, stopwatch.Elapsed, false, error.Message);
            throw error;
        }
        catch (HttpRequestException ex)
        {
            var error = new LlmTransportException(
                $"Błąd komunikacji z hostem LLM: {ex.Message}",
                null,
                null,
                uri.ToString(),
                method.Method,
                false,
                ex);
            ReportDiagnostic(method, uri, null, stopwatch.Elapsed, false, error.Message);
            throw error;
        }
    }

    private LlmTransportRequest CreateTransportRequest(HttpMethod method, Uri uri, string? json)
    {
        var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        if (!string.IsNullOrEmpty(_options.ApiKey))
            headers["Authorization"] = "Bearer " + _options.ApiKey;

        foreach (var header in _options.DefaultHeaders)
            headers[header.Key] = header.Value;

        return new LlmTransportRequest(method, uri, headers, json);
    }

    private string? Truncate(string? body)
    {
        if (string.IsNullOrEmpty(body))
            return body;

        var max = _options.ErrorBodyMaxLength;
        if (max <= 0)
            return null;

        return body.Length <= max ? body : body[..max];
    }

    private void ReportDiagnostic(HttpMethod method, Uri uri, System.Net.HttpStatusCode? statusCode, TimeSpan duration, bool isSuccess, string? errorMessage)
    {
        var handler = Diagnostic;
        if (handler is null)
            return;

        var diagnosticEvent = new LlmDiagnosticEvent(method.Method, uri.ToString(), statusCode, duration, isSuccess, errorMessage);
        handler(this, diagnosticEvent);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;
        if (!_ownsHttpClient)
            return;

        if (_ownedHttpClient is not null)
            _ownedHttpClient.Dispose();
        else if (_transport is IDisposable disposableTransport)
            disposableTransport.Dispose();

        GC.SuppressFinalize(this);
    }
}

#pragma warning restore CS0618
