using System.Collections.Generic;
using iSukces.Llm.Common.Domain;
using iSukces.Llm.Common.Hosts;
using iSukces.Llm.Common.Schema;
using iSukces.Llm.Common.Streaming;

namespace iSukces.Llm.Common;

public interface ILlmProtocol
{
    TOut DeserializeChatResponse(string json);
    string Serialize<T>(T obj, bool humanFriendly = false);

    /// <summary>
    ///     Profil hosta obsługiwanego przez ten protokół. Opisuje potwierdzone możliwości
    ///     hosta, jego domyślny adres bazowy oraz wymagania wobec generatora schematów.
    /// </summary>
    LlmHostProfile HostProfile => LlmHostProfiles.OpenAiCompatible;

    /// <summary>
    ///     Cechy generatora schematów JSON wymagane przez hosta.
    ///     Domyślnie pochodzą z profilu hosta.
    /// </summary>
    JSchemaFeatures GetFeatures() => HostProfile.SchemaFeatures;

    /// <summary>
    ///     Informacja, czy protokół potrafi obsłużyć strumieniową odpowiedź. Różni się
    ///     od deklaracji profilu hosta - profil opisuje hosta, protokół opisuje format.
    /// </summary>
    bool SupportsStreaming => true;

    /// <summary>
    ///     Sprawdza, czy host udostępnia wskazaną możliwość. Gdy jej nie udostępnia,
    ///     zgłaszany jest <see cref="LlmUnsupportedFeatureException" /> - brakujące możliwości
    ///     nie są obiecywane domyślnie.
    /// </summary>
    void EnsureSupported(LlmHostCapabilities capability)
    {
        var profile = HostProfile;
        if (!profile.Supports(capability))
            throw new LlmUnsupportedFeatureException(profile, capability);

        if (capability == LlmHostCapabilities.Streaming && !SupportsStreaming)
            throw new LlmUnsupportedFeatureException(profile, capability);
    }

    /// <summary>
    ///     Sprawdza, czy host udostępnia wszystkie funkcje wymagane przez rozmowę.
    ///     Funkcje nieobsługiwane przez hosta powodują jawne zgłoszenie błędu zamiast
    ///     cichego pominięcia żądanej opcji.
    /// </summary>
    void EnsureConversationSupported(Conversation conversation)
    {
        ArgumentNullException.ThrowIfNull(conversation);

        EnsureSupported(LlmHostCapabilities.Chat);

        if (conversation.Tools.Length > 0)
            EnsureSupported(LlmHostCapabilities.Tools);

        if (conversation.ToolChoice != ToolChoice.Empty)
            EnsureSupported(LlmHostCapabilities.ToolChoice);

        if (conversation.ResponseFormat is not null)
            EnsureSupported(LlmHostCapabilities.StructuredResponse);
    }

    /// <summary>
    ///     Ścieżka wywołania rozmowy, dołączana do adresu bazowego hosta.
    ///     Domyślnie zakładana jest ścieżka zgodna z API OpenAI.
    /// </summary>
    string ChatCompletionsPath => "/chat/completions";

    /// <summary>
    ///     Ścieżka wywołania listy modeli, dołączana do adresu bazowego hosta.
    ///     Domyślnie zakładana jest ścieżka zgodna z API OpenAI.
    /// </summary>
    string ModelsPath => "/models";

    /// <summary>
    ///     Serializuje rozmowę do postaci żądania zrozumiałej dla hosta.
    /// </summary>
    string Serialize(Conversation conversation, bool humanFriendly = false)
    {
        throw new NotSupportedException($"Protokół {GetType().Name} nie obsługuje modelu domenowego rozmowy.");
    }

    /// <summary>
    ///     Deserializuje odpowiedź hosta do postaci modelu domenowego.
    /// </summary>
    ConversationResponse DeserializeConversationResponse(string json)
    {
        throw new NotSupportedException($"Protokół {GetType().Name} nie obsługuje modelu domenowego rozmowy.");
    }

    /// <summary>
    ///     Deserializuje odpowiedź listy modeli do postaci wspólnej dla hostów.
    ///     Domyślnie zakładany jest format API OpenAI (obiekt z tablicą <c>data</c>).
    /// </summary>
    List<LlmModel> DeserializeModels(string json)
    {
        var response = JsonConvert.DeserializeObject<LlmModelsResponse>(json, LlmJsonUtils.DefaultSettings);
        return response?.Data ?? new List<LlmModel>();
    }

    /// <summary>
    ///     Sposób ramkowania strumienia odpowiedzi. Różni hosty przesyłają fragmenty
    ///     w różnych formatach - transport korzysta z tej informacji, aby rozdzielić
    ///     strumień na fragmenty.
    /// </summary>
    LlmStreamFraming StreamFraming => LlmStreamFraming.ServerSentEvents;

    /// <summary>
    ///     Serializuje rozmowę do postaci żądania strumieniowego zrozumiałego dla hosta.
    /// </summary>
    string SerializeStreaming(Conversation conversation, bool humanFriendly = false)
    {
        throw new NotSupportedException($"Protokół {GetType().Name} nie obsługuje strumieniowej odpowiedzi.");
    }

    /// <summary>
    ///     Parsuje pojedynczy fragment strumienia odpowiedzi do zdarzeń modelu domenowego.
    ///     Fragmentem jest treść pola <c>data</c> (SSE) lub jedna linia JSON (NDJSON).
    /// </summary>
    IEnumerable<LlmStreamEvent> ParseStreamChunk(string json)
    {
        throw new NotSupportedException($"Protokół {GetType().Name} nie obsługuje strumieniowej odpowiedzi.");
    }
}
