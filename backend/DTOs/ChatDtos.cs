using System.ComponentModel.DataAnnotations;

namespace Ecommerce.Api.DTOs;

public sealed record ChatMessageRequest(
    [Required, RegularExpression("^(user|assistant)$")] string Role,
    [Required, MaxLength(2000)] string Content);

public sealed record ChatRequest(
    [Required, MinLength(1), MaxLength(12)] IReadOnlyList<ChatMessageRequest> Messages);

public sealed record ChatResponse(string Reply);
