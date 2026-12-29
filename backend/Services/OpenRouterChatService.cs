using System.Net.Http.Headers;
using System.Text.Json;
using Ecommerce.Api.DTOs;

namespace Ecommerce.Api.Services;

public sealed class OpenRouterChatService(HttpClient httpClient, IConfiguration configuration)
    : IOpenRouterChatService
{
    private readonly string? _apiKey = Environment.GetEnvironmentVariable("OPENROUTER_API_KEY");
    private readonly string _model =
        configuration["OpenRouter:Model"] ?? "openai/gpt-4o-mini";

    public bool IsConfigured => !string.IsNullOrWhiteSpace(_apiKey);

    public async Task<string> GetReplyAsync(
        string systemPrompt,
        IReadOnlyList<ChatMessageRequest> messages,
        CancellationToken cancellationToken)
    {
        if (!IsConfigured)
        {
            throw new InvalidOperationException("Set OPENROUTER_API_KEY to enable the assistant.");
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, "chat/completions");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _apiKey);
        request.Headers.TryAddWithoutValidation(
            "HTTP-Referer",
            configuration["OpenRouter:SiteUrl"] ?? "http://localhost:4200");
        request.Headers.TryAddWithoutValidation(
            "X-Title",
            configuration["OpenRouter:AppName"] ?? "Marketplace");

        var chatMessages = new List<object>
        {
            new { role = "system", content = systemPrompt }
        };
        chatMessages.AddRange(messages.Select(message => new
        {
            role = message.Role,
            content = message.Content.Trim()
        }));

        request.Content = JsonContent.Create(new
        {
            model = _model,
            messages = chatMessages,
            temperature = 0.4,
            max_tokens = 350
        });

        using var response = await httpClient.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException(
                $"OpenRouter returned HTTP {(int)response.StatusCode}.");
        }

        await using var responseStream = await response.Content.ReadAsStreamAsync(cancellationToken);
        using var document = await JsonDocument.ParseAsync(responseStream, cancellationToken: cancellationToken);
        var reply = document.RootElement
            .GetProperty("choices")[0]
            .GetProperty("message")
            .GetProperty("content")
            .GetString();
        if (string.IsNullOrWhiteSpace(reply))
        {
            throw new InvalidOperationException("OpenRouter returned an empty assistant response.");
        }

        return reply.Trim();
    }
}
