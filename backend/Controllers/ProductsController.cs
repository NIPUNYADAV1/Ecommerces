using Ecommerce.Api.Data;
using Ecommerce.Api.DTOs;
using Ecommerce.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace Ecommerce.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class ProductsController(StoreDbContext db) : ControllerBase
{
    private int UserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ProductDto>>> List([FromQuery] string? search)
    {
        var query = db.Products.AsNoTracking()
            .Where(product => product.IsActive)
            .AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(product => product.Name.Contains(term) || product.Description.Contains(term));
        }
        var products = await query.OrderBy(product => product.Name)
            .Select(product => new ProductDto(
                product.Id, product.Name, product.Description, product.ImageUrl,
                product.Price, product.Stock, product.IsActive))
            .ToListAsync();
        return Ok(products);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ProductDto>> Get(int id)
    {
        var product = await db.Products.AsNoTracking()
            .SingleOrDefaultAsync(candidate => candidate.Id == id && candidate.IsActive);
        return product is null
            ? NotFound()
            : Ok(new ProductDto(
                product.Id, product.Name, product.Description, product.ImageUrl,
                product.Price, product.Stock, product.IsActive));
    }

    [Authorize(Roles = "Admin,Seller")]
    [HttpGet("manage")]
    public async Task<ActionResult<IReadOnlyList<ProductDto>>> Manage()
    {
        var query = db.Products.AsNoTracking().AsQueryable();
        if (User.IsInRole("Seller"))
        {
            query = query.Where(product => product.SellerId == UserId);
        }

        var products = await query.OrderBy(product => product.Name)
            .Select(product => new ProductDto(
                product.Id, product.Name, product.Description, product.ImageUrl,
                product.Price, product.Stock, product.IsActive))
            .ToListAsync();
        return Ok(products);
    }

    [Authorize(Roles = "Admin,Seller")]
    [HttpPost]
    public async Task<ActionResult<ProductDto>> Create(ProductRequest request)
    {
        var product = new Product
        {
            Name = request.Name.Trim(),
            Description = request.Description?.Trim() ?? "",
            ImageUrl = request.ImageUrl?.Trim() ?? "",
            Price = request.Price,
            Stock = request.Stock,
            SellerId = User.IsInRole("Seller") ? UserId : null
        };
        db.Products.Add(product);
        await db.SaveChangesAsync();
        return CreatedAtAction(nameof(Get), new { id = product.Id },
            new ProductDto(
                product.Id, product.Name, product.Description, product.ImageUrl,
                product.Price, product.Stock, product.IsActive));
    }

    [Authorize(Roles = "Admin,Seller")]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, ProductRequest request)
    {
        var product = await db.Products.SingleOrDefaultAsync(candidate =>
            candidate.Id == id && (User.IsInRole("Admin") || candidate.SellerId == UserId));
        if (product is null) return NotFound();
        product.Name = request.Name.Trim();
        product.Description = request.Description?.Trim() ?? "";
        product.ImageUrl = request.ImageUrl?.Trim() ?? "";
        product.Price = request.Price;
        product.Stock = request.Stock;
        await db.SaveChangesAsync();
        return NoContent();
    }

    [Authorize(Roles = "Admin,Seller")]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var product = await db.Products.SingleOrDefaultAsync(candidate =>
            candidate.Id == id && (User.IsInRole("Admin") || candidate.SellerId == UserId));
        if (product is null) return NotFound();
        await using var transaction = await db.Database.BeginTransactionAsync();
        var cartItems = await db.CartItems.Where(item => item.ProductId == id).ToListAsync();
        db.CartItems.RemoveRange(cartItems);
        product.IsActive = false;
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return NoContent();
    }

    [Authorize(Roles = "Admin,Seller")]
    [HttpPatch("{id:int}/restore")]
    public async Task<IActionResult> Restore(int id)
    {
        var product = await db.Products.SingleOrDefaultAsync(candidate =>
            candidate.Id == id && (User.IsInRole("Admin") || candidate.SellerId == UserId));
        if (product is null) return NotFound();
        product.IsActive = true;
        await db.SaveChangesAsync();
        return NoContent();
    }
}
