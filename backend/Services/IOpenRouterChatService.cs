using Ecommerce.Api.DTOs;

namespace Ecommerce.Api.Services;

public interface IOpenRouterChatService
{
    bool IsConfigured { get; }
    Task<string> GetReplyAsync(
        string systemPrompt,
        IReadOnlyList<ChatMessageRequest> messages,
        CancellationToken cancellationToken);
}
