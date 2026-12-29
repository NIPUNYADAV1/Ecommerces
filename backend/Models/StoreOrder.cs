namespace Ecommerce.Api.Models;

public sealed class StoreOrder
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public AppUser User { get; set; } = null!;
    public decimal Total { get; set; }
    public string Status { get; set; } = "AwaitingPayment";
    public string TrackingNumber { get; set; } = "";
    public string? RazorpayOrderId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public List<OrderItem> Items { get; set; } = [];
}
