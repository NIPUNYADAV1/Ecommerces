using System.ComponentModel.DataAnnotations;

namespace Ecommerce.Api.Models;

public sealed class Product
{
    public int Id { get; set; }

    [MaxLength(120)]
    public required string Name { get; set; }

    [MaxLength(2000)]
    public string Description { get; set; } = "";

    [MaxLength(500)]
    public string ImageUrl { get; set; } = "";

    public decimal Price { get; set; }
    public int Stock { get; set; }
    public bool IsActive { get; set; } = true;
    public int? SellerId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
