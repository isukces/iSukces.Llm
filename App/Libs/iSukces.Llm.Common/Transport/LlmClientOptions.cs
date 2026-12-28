using System.Collections.Generic;

namespace iSukces.Llm.Common;

/// <summary>
///     Konfiguracja transportu HTTP używana przez <see cref="LlmClient" />.
/// </summary>
public sealed class LlmClientOptions
{
    /// <summary>
    ///     Adres bazowy hosta, np. <c>http://localhost:1234/v1</c>. Ścieżka adresu bazowego jest
    ///     zachowywana - do niej dołączane są ścieżki zależne od protokołu.
    /// </summary>
    public string BaseAddress { get; set; } = string.Empty;

    /// <summary>
    ///     Maksymalny czas oczekiwania na odpowiedź hosta. <c>null</c> oznacza brak limitu
    ///     narzuconego przez transport (obowiązuje wtedy limit klienta HTTP).
    /// </summary>
    public TimeSpan? Timeout { get; set; } = TimeSpan.FromSeconds(200);

    /// <summary>
    ///     Token uwierzytelniający. Przesyłany jako nagłówek <c>Authorization: Bearer</c>.
    ///     Wartość nigdy nie trafia do komunikatów diagnostycznych ani do treści wyjątków.
    /// </summary>
    public string? ApiKey { get; set; }

    /// <summary>
    ///     Dodatkowe nagłówki HTTP wysyłane z każdym żądaniem.
    /// </summary>
    public IDictionary<string, string> DefaultHeaders { get; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    ///     Maksymalna długość fragmentu treści odpowiedzi dołączanego do wyjątku transportowego.
    /// </summary>
    public int ErrorBodyMaxLength { get; set; } = 2048;

    /// <summary>
    ///     Tworzy opcje na podstawie adresu bazowego.
    /// </summary>
    public static LlmClientOptions ForAddress(string baseAddress)
    {
        return new LlmClientOptions
        {
            BaseAddress = baseAddress
        };
    }
}
