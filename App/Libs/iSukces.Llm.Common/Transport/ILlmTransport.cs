using System.Threading;
using System.Threading.Tasks;

namespace iSukces.Llm.Common;

/// <summary>
///     Warstwa wykonania żądania HTTP do hosta LLM. Klient <see cref="LlmClient" /> nie zna
///     szczegółów transportu - dzięki temu można podstawić implementację nagrywającą
///     albo odtwarzającą odpowiedzi, przechodząc tą samą ścieżką serializacji
///     i deserializacji co w produkcji.
/// </summary>
public interface ILlmTransport
{
    /// <summary>
    ///     Wykonuje żądanie i zwraca odpowiedź hosta. Treść odpowiedzi jest dostępna
    ///     jako strumień, aby można ją było odczytać w całości albo w trybie strumieniowym.
    /// </summary>
    Task<LlmTransportResponse> SendAsync(LlmTransportRequest request, CancellationToken cancellationToken);
}
