using System.Security.Claims;
using Ecommerce.Api.Data;
using Ecommerce.Api.DTOs;
using Ecommerce.Api.Models;
using Ecommerce.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Ecommerce.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public sealed class OrdersController(StoreDbContext db, IRazorpayService razorpay) : ControllerBase
{
    private int UserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpPost]
    public async Task<ActionResult<OrderDto>> Place()
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        var cart = await db.CartItems.Include(item => item.Product)
            .Where(item => item.UserId == UserId).ToListAsync();
        if (cart.Count == 0) return BadRequest(new { message = "Your cart is empty." });
        if (cart.Any(item => !item.Product.IsActive))
            return Conflict(new { message = "One or more products are no longer available." });
        if (cart.Any(item => item.Quantity > item.Product.Stock))
            return Conflict(new { message = "One or more products no longer have enough stock." });

        var order = new StoreOrder
        {
            UserId = UserId,
            Total = cart.Sum(item => item.Product.Price * item.Quantity),
            TrackingNumber = $"EC-{Guid.NewGuid():N}".ToUpperInvariant(),
            Items = cart.Select(item => new OrderItem
            {
                ProductId = item.ProductId,
                ProductName = item.Product.Name,
                UnitPrice = item.Product.Price,
                Quantity = item.Quantity,
                Status = "AwaitingPayment"
            }).ToList()
        };
        foreach (var item in cart) item.Product.Stock -= item.Quantity;
        db.Orders.Add(order);
        db.CartItems.RemoveRange(cart);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return Ok(ToDto(order));
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<OrderDto>>> List()
    {
        var orders = await db.Orders.AsNoTracking().Include(order => order.Items)
            .Where(order => order.UserId == UserId).OrderByDescending(order => order.CreatedAt).ToListAsync();
        return Ok(orders.Select(ToDto));
    }

    [Authorize(Roles = "Seller")]
    [HttpGet("seller")]
    public async Task<ActionResult<IReadOnlyList<OrderDto>>> SellerOrders()
    {
        var sellerId = UserId;
        var orders = await db.Orders.AsNoTracking()
            .Where(order => order.Items.Any(item => item.Product.SellerId == sellerId))
            .Include(order => order.Items)
                .ThenInclude(item => item.Product)
            .OrderByDescending(order => order.CreatedAt)
            .ToListAsync();
        return Ok(orders.Select(order => ToSellerDto(order, sellerId)));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<OrderDto>> Get(int id)
    {
        var order = await db.Orders.AsNoTracking().Include(candidate => candidate.Items)
            .SingleOrDefaultAsync(candidate => candidate.Id == id && candidate.UserId == UserId);
        return order is null ? NotFound() : Ok(ToDto(order));
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Cancel(int id)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        var order = await db.Orders.Include(candidate => candidate.Items)
            .SingleOrDefaultAsync(candidate => candidate.Id == id && candidate.UserId == UserId);
        if (order is null) return NotFound();
        if (order.Status != "AwaitingPayment")
            return Conflict(new { message = "Only unpaid orders can be cancelled." });

        var productIds = order.Items.Select(item => item.ProductId).Distinct().ToList();
        var products = await db.Products.Where(product => productIds.Contains(product.Id))
            .ToDictionaryAsync(product => product.Id);
        foreach (var item in order.Items)
        {
            if (products.TryGetValue(item.ProductId, out var product))
                product.Stock += item.Quantity;
        }
        order.Status = "Cancelled";
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return NoContent();
    }

    [HttpPost("{id:int}/payment")]
    public async Task<ActionResult<CreatePaymentOrderResponse>> CreatePayment(int id, CancellationToken cancellationToken)
    {
        var order = await db.Orders.SingleOrDefaultAsync(candidate => candidate.Id == id && candidate.UserId == UserId);
        if (order is null) return NotFound();
        if (order.Status != "AwaitingPayment") return Conflict(new { message = "This order is not awaiting payment." });
        var paymentOrder = await razorpay.CreateOrderAsync(order, cancellationToken);
        if (order.RazorpayOrderId is null)
        {
            order.RazorpayOrderId = paymentOrder.RazorpayOrderId;
            await db.SaveChangesAsync();
        }
        return Ok(paymentOrder);
    }

    [HttpPost("verify-payment")]
    public async Task<IActionResult> VerifyPayment(VerifyPaymentRequest request)
    {
        var order = await db.Orders.Include(candidate => candidate.Items).SingleOrDefaultAsync(candidate =>
            candidate.Id == request.OrderId && candidate.UserId == UserId);
        if (order is null) return NotFound();
        if (order.Status == "Paid") return Ok(new { message = "Payment already verified." });
        if (order.Status != "AwaitingPayment" || string.IsNullOrWhiteSpace(order.RazorpayOrderId))
            return Conflict(new { message = "No active payment exists for this order." });
        if (!razorpay.VerifyPaymentSignature(order.RazorpayOrderId, request.RazorpayPaymentId, request.RazorpaySignature))
            return BadRequest(new { message = "Payment signature is invalid." });

        order.Status = "Paid";
        foreach (var item in order.Items)
        {
            item.Status = "Packing";
        }
        await db.SaveChangesAsync();
        return Ok(new { message = "Payment verified.", trackingNumber = order.TrackingNumber });
    }

    [Authorize(Roles = "Seller")]
    [HttpPatch("items/{itemId:int}/status")]
    public async Task<IActionResult> UpdateSellerItemStatus(int itemId, UpdateOrderStatusRequest request)
    {
        var item = await db.OrderItems
            .Include(candidate => candidate.Order)
            .Include(candidate => candidate.Product)
            .SingleOrDefaultAsync(candidate => candidate.Id == itemId && candidate.Product.SellerId == UserId);
        if (item is null) return NotFound();
        if (item.Order.Status is not ("Paid" or "Processing" or "Shipped"))
            return Conflict(new { message = "Order items can only be fulfilled after payment." });

        var nextStatus = item.Status switch
        {
            "Packing" => "OutForDelivery",
            "OutForDelivery" => "Delivered",
            _ => null
        };
        if (request.Status != nextStatus)
            return Conflict(new { message = "Order items must move from Packing to OutForDelivery, then Delivered." });

        item.Status = request.Status;
        await db.SaveChangesAsync();
        return NoContent();
    }

    [Authorize(Roles = "Admin")]
    [HttpGet("admin")]
    public async Task<ActionResult<IReadOnlyList<OrderDto>>> ListAll()
    {
        var orders = await db.Orders.AsNoTracking().Include(order => order.Items)
            .OrderByDescending(order => order.CreatedAt).ToListAsync();
        return Ok(orders.Select(ToDto));
    }

    [Authorize(Roles = "Admin")]
    [HttpPatch("{id:int}/status")]
    public async Task<IActionResult> UpdateStatus(int id, UpdateOrderStatusRequest request)
    {
        var order = await db.Orders.FindAsync(id);
        if (order is null) return NotFound();
        var nextStatus = order.Status switch
        {
            "Paid" => "Processing",
            "Processing" => "Shipped",
            "Shipped" => "Delivered",
            _ => null
        };
        if (request.Status != nextStatus)
            return Conflict(new { message = "Orders must move from Paid to Processing, Shipped, then Delivered." });
        order.Status = request.Status;
        await db.SaveChangesAsync();
        return NoContent();
    }

    private static OrderDto ToDto(StoreOrder order) =>
        new(order.Id, order.TrackingNumber, order.Status, order.Total, order.CreatedAt,
            order.Items.Select(item => new OrderItemDto(item.Id, item.ProductName, item.UnitPrice, item.Quantity, item.Status)).ToList());

    private static OrderDto ToSellerDto(StoreOrder order, int sellerId)
    {
        var sellerItems = order.Items.Where(item => item.Product.SellerId == sellerId).ToList();
        return new OrderDto(
            order.Id,
            order.TrackingNumber,
            order.Status,
            sellerItems.Sum(item => item.UnitPrice * item.Quantity),
            order.CreatedAt,
            sellerItems.Select(item => new OrderItemDto(item.Id, item.ProductName, item.UnitPrice, item.Quantity, item.Status)).ToList());
    }
}
