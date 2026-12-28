using iSukces.Llm.Common.Domain;

namespace iSukces.Llm.Common;

public interface ILlmProtocol
{
    TOut DeserializeChatResponse(string json);
    string Serialize<T>(T obj, bool humanFriendly = false);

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
