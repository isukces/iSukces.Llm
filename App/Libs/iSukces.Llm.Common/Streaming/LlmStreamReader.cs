using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace iSukces.Llm.Common.Streaming;

/// <summary>
///     Czytnik strumienia odpowiedzi HTTP. Rozdziela surowe dane na fragmenty zgodnie
///     z ramkowaniem używanym przez hosta (SSE lub NDJSON) i przekazuje je do parsera
///     protokołu.
/// </summary>
internal static class LlmStreamReader
{
    /// <summary>
    ///     Odczytuje strumień odpowiedzi i przekazuje kolejne fragmenty do parsera.
    /// </summary>
    public static async IAsyncEnumerable<LlmStreamEvent> ReadAsync(
        HttpResponseMessage response,
        ILlmProtocol protocol,
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
        using var reader = new StreamReader(stream);

        var framing = protocol.StreamFraming;
        var buffer  = new ChunkBuffer();

        while (!reader.EndOfStream)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var line = await reader.ReadLineAsync(cancellationToken).ConfigureAwait(false);
            if (line is null)
                break;

            var chunk = buffer.Extract(line, framing);
            if (chunk is null)
                continue;

            foreach (var streamEvent in protocol.ParseStreamChunk(chunk))
                yield return streamEvent;
        }

        // Strumień może zakończyć się bez pustej linii - ostatni fragment należy
        // oddać mimo to.
        var last = buffer.Flush();
        if (last is not null)
        {
            foreach (var streamEvent in protocol.ParseStreamChunk(last))
                yield return streamEvent;
        }
    }

    /// <summary>
    ///     Bufor fragmentów strumienia. Stan jest lokalny dla jednego odczytu,
    ///     dzięki czemu odczyty nie współdzielą się ze sobą.
    /// </summary>
    private sealed class ChunkBuffer
    {
        private string? _pendingData;

        public string? Extract(string line, LlmStreamFraming framing)
        {
            if (framing == LlmStreamFraming.NewLineDelimitedJson)
            {
                var trimmed = line.Trim();
                return trimmed.Length == 0 ? null : trimmed;
            }

            // Server-Sent Events - treść zdarzenia kończy się pustą linią.
            if (line.Length == 0)
                return Flush();

            if (!line.StartsWith("data:", StringComparison.Ordinal))
                return null;

            var value = line["data:".Length..].Trim();
            if (value.Length == 0)
                return null;

            if (value == "[DONE]")
                return Flush();

            _pendingData = _pendingData is null ? value : _pendingData + "\n" + value;
            return null;
        }

        public string? Flush()
        {
            var data = _pendingData;
            _pendingData = null;
            return data;
        }
    }
}
