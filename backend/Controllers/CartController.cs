using System.Security.Claims;
using Ecommerce.Api.Data;
using Ecommerce.Api.DTOs;
using Ecommerce.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Ecommerce.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public sealed class CartController(StoreDbContext db) : ControllerBase
{
    private int UserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet]
    public async Task<ActionResult<CartDto>> Get()
    {
        var items = await db.CartItems.AsNoTracking().Where(item => item.UserId == UserId)
            .Select(item => new CartItemDto(item.ProductId, item.Product.Name, item.Product.ImageUrl,
                item.Product.Price, item.Quantity, item.Product.Price * item.Quantity))
            .ToListAsync();
        return Ok(new CartDto(items, items.Sum(item => item.Subtotal)));
    }

    [HttpPost("items")]
    public async Task<IActionResult> Add(AddCartItemRequest request)
    {
        var product = await db.Products.FindAsync(request.ProductId);
        if (product is null || !product.IsActive)
            return NotFound(new { message = "Product not found." });
        var item = await db.CartItems.SingleOrDefaultAsync(candidate =>
            candidate.UserId == UserId && candidate.ProductId == request.ProductId);
        var quantity = (item?.Quantity ?? 0) + request.Quantity;
        if (quantity > product.Stock) return Conflict(new { message = "Requested quantity exceeds available stock." });
        if (item is null)
        {
            db.CartItems.Add(new CartItem { UserId = UserId, ProductId = product.Id, Quantity = request.Quantity });
        }
        else
        {
            item.Quantity = quantity;
        }
        await db.SaveChangesAsync();
        return NoContent();
    }

    [HttpPut("items/{productId:int}")]
    public async Task<IActionResult> Update(int productId, UpdateCartItemRequest request)
    {
        var item = await db.CartItems.Include(candidate => candidate.Product)
            .SingleOrDefaultAsync(candidate => candidate.UserId == UserId && candidate.ProductId == productId);
        if (item is null) return NotFound();
        if (!item.Product.IsActive)
            return Conflict(new { message = "This product is no longer available." });
        if (request.Quantity > item.Product.Stock)
            return Conflict(new { message = "Requested quantity exceeds available stock." });
        item.Quantity = request.Quantity;
        await db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("items/{productId:int}")]
    public async Task<IActionResult> Remove(int productId)
    {
        var item = await db.CartItems.SingleOrDefaultAsync(candidate =>
            candidate.UserId == UserId && candidate.ProductId == productId);
        if (item is null) return NotFound();
        db.CartItems.Remove(item);
        await db.SaveChangesAsync();
        return NoContent();
    }
}
