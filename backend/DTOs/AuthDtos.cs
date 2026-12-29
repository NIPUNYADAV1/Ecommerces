using System.ComponentModel.DataAnnotations;

namespace Ecommerce.Api.DTOs;

public sealed record RegisterRequest(
    [Required, MaxLength(120)] string Name,
    [Required, EmailAddress, MaxLength(254)] string Email,
    [Required, MinLength(8), MaxLength(128)] string Password,
    [RegularExpression("^(Customer|Seller)$", ErrorMessage = "Role must be Customer or Seller.")]
    string Role = "Customer");

public sealed record LoginRequest(
    [Required, EmailAddress] string Email,
    [Required] string Password);

public sealed record AuthResponse(string Token, string Name, string Email, string Role, DateTime ExpiresAt);
