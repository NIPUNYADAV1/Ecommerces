using System.ComponentModel.DataAnnotations;

namespace Ecommerce.Api.Models;

public sealed class AppUser
{
    public int Id { get; set; }

    [MaxLength(120)]
    public string Name { get; set; } = "";
    public required string Email { get; set; }
    public required string PasswordHash { get; set; }
    public string Role { get; set; } = "Customer";
}
