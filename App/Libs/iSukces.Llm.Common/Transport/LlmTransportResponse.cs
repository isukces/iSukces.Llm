using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace iSukces.Llm.Common;

/// <summary>
///     Odpowiedź hosta zwrócona przez warstwę transportu. Treść jest udostępniana jako
///     strumień, aby ten sam wynik mógł być wykorzystany zarówno do odczytu całej treści,
///     jak i do parsowania strumienia odpowiedzi.
/// </summary>
public sealed class LlmTransportResponse : IDisposable
{
    private readonly IDisposable? _ownedResource;
    private bool _disposed;

    /// <summary>
    ///     Tworzy odpowiedź transportu.
    /// </summary>
    /// <param name="statusCode">Status HTTP odpowiedzi.</param>
    /// <param name="headers">Nagłówki odpowiedzi.</param>
    /// <param name="content">Strumień z treścią odpowiedzi.</param>
    /// <param name="ownedResource">Zasób do zwolnienia przy <see cref="Dispose" />, np. obiekt odpowiedzi HTTP.</param>
    public LlmTransportResponse(
        HttpStatusCode statusCode,
        IReadOnlyDictionary<string, string> headers,
        Stream content,
        IDisposable? ownedResource = null)
    {
        ArgumentNullException.ThrowIfNull(headers);
        ArgumentNullException.ThrowIfNull(content);

        StatusCode    = statusCode;
        Headers       = headers;
        Content       = content;
        _ownedResource = ownedResource;
    }

    /// <summary>
    ///     Status HTTP odpowiedzi.
    /// </summary>
    public HttpStatusCode StatusCode { get; }

    /// <summary>
    ///     Nagłówki odpowiedzi.
    /// </summary>
    public IReadOnlyDictionary<string, string> Headers { get; }

    /// <summary>
    ///     Strumień z treścią odpowiedzi.
    /// </summary>
    public Stream Content { get; }

    /// <summary>
    ///     Informuje, czy odpowiedź zakończyła się powodzeniem.
    /// </summary>
    public bool IsSuccessStatusCode => (int)StatusCode is >= 200 and < 300;

    /// <summary>
    ///     Odczytuje całą treść odpowiedzi jako tekst.
    /// </summary>
    public async Task<string> ReadAsStringAsync(CancellationToken cancellationToken)
    {
        using var reader = new StreamReader(Content, Encoding.UTF8, leaveOpen: true);
        return await reader.ReadToEndAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;
        Content.Dispose();
        _ownedResource?.Dispose();
    }
}
