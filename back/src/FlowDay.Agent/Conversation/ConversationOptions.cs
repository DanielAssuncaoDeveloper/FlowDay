namespace FlowDay.Agent.Conversation;

public sealed class ConversationOptions
{
    public const string SectionName = "Conversation";

    public string PlaceholderReply { get; set; } = "Recebi sua mensagem.";

    public string FallbackReply { get; set; } = "Não consegui responder agora. Tenta de novo em instantes.";
}
