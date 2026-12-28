using iSukces.Llm.Common.Domain;

namespace iSukces.Llm.Common;

public interface ILlmProtocol
{
    TOut DeserializeChatResponse(string json);
    string Serialize<T>(T obj, bool humanFriendly = false);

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
}
