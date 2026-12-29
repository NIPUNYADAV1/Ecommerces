namespace Ecommerce.Api.DTOs;

public sealed record OrderItemDto(
    int Id,
    string ProductName,
    decimal UnitPrice,
    int Quantity,
    string Status);
public sealed record OrderDto(
    int Id,
    string TrackingNumber,
    string Status,
    decimal Total,
    DateTime CreatedAt,
    IReadOnlyList<OrderItemDto> Items);

public sealed record CreatePaymentOrderResponse(string KeyId, string RazorpayOrderId, int Amount, string Currency);
public sealed record VerifyPaymentRequest(int OrderId, string RazorpayPaymentId, string RazorpaySignature);
public sealed record UpdateOrderStatusRequest(string Status);
