using Ecommerce.Api.DTOs;
using Ecommerce.Api.Models;

namespace Ecommerce.Api.Services;

public interface IRazorpayService
{
    Task<CreatePaymentOrderResponse> CreateOrderAsync(StoreOrder order, CancellationToken cancellationToken);
    bool VerifyPaymentSignature(string orderId, string paymentId, string signature);
}
