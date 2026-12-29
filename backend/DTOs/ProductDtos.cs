using System.ComponentModel.DataAnnotations;

namespace Ecommerce.Api.DTOs;

public sealed record ProductDto(
    int Id,
    string Name,
    string Description,
    string ImageUrl,
    decimal Price,
    int Stock,
    bool IsActive);

public sealed record ProductRequest(
    [Required, MaxLength(120)] string Name,
    [MaxLength(2000)] string? Description,
    [MaxLength(500), Url] string? ImageUrl,
    [Range(typeof(decimal), "0.01", "99999999")] decimal Price,
    [Range(0, 100000)] int Stock);

public sealed record AddCartItemRequest(
    [Range(1, int.MaxValue)] int ProductId,
    [Range(1, 100)] int Quantity);

public sealed record UpdateCartItemRequest([Range(1, 100)] int Quantity);
public sealed record CartItemDto(int ProductId, string Name, string ImageUrl, decimal UnitPrice, int Quantity, decimal Subtotal);
public sealed record CartDto(IReadOnlyList<CartItemDto> Items, decimal Total);
