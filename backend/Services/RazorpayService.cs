using System.Globalization;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Ecommerce.Api.DTOs;
using Ecommerce.Api.Models;

namespace Ecommerce.Api.Services;

public sealed class RazorpayService(HttpClient httpClient, IConfiguration configuration) : IRazorpayService
{
    private readonly string _keyId = configuration["Razorpay:KeyId"]
        ?? throw new InvalidOperationException("Set Razorpay:KeyId using the Razorpay__KeyId environment variable.");
    private readonly string _keySecret = configuration["Razorpay:KeySecret"]
        ?? throw new InvalidOperationException("Set Razorpay:KeySecret using the Razorpay__KeySecret environment variable.");

    public async Task<CreatePaymentOrderResponse> CreateOrderAsync(StoreOrder order, CancellationToken cancellationToken)
    {
        EnsureTestCredentials();
        if (!string.IsNullOrWhiteSpace(order.RazorpayOrderId))
        {
            return new CreatePaymentOrderResponse(_keyId, order.RazorpayOrderId, ToPaise(order.Total), "INR");
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.razorpay.com/v1/orders");
        var auth = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{_keyId}:{_keySecret}"));
        request.Headers.Authorization = new AuthenticationHeaderValue("Basic", auth);
        request.Content = JsonContent.Create(new
        {
            amount = ToPaise(order.Total),
            currency = "INR",
            receipt = order.TrackingNumber,
            notes = new { orderId = order.Id.ToString(CultureInfo.InvariantCulture) }
        });

        using var response = await httpClient.SendAsync(request, cancellationToken);
        var payload = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException($"Razorpay order creation failed ({(int)response.StatusCode}): {payload}");
        }

        using var document = JsonDocument.Parse(payload);
        var razorpayOrderId = document.RootElement.GetProperty("id").GetString()
            ?? throw new InvalidOperationException("Razorpay returned an order without an id.");
        return new CreatePaymentOrderResponse(_keyId, razorpayOrderId, ToPaise(order.Total), "INR");
    }

    public bool VerifyPaymentSignature(string orderId, string paymentId, string signature)
    {
        EnsureTestCredentials();
        var key = Encoding.UTF8.GetBytes(_keySecret);
        var message = Encoding.UTF8.GetBytes($"{orderId}|{paymentId}");
        var expected = HMACSHA256.HashData(key, message);
        byte[] provided;
        try
        {
            provided = Convert.FromHexString(signature);
        }
        catch (FormatException)
        {
            return false;
        }
        return CryptographicOperations.FixedTimeEquals(expected, provided);
    }

    private static int ToPaise(decimal amount) =>
        checked((int)decimal.Round(amount * 100m, 0, MidpointRounding.AwayFromZero));

    private void EnsureTestCredentials()
    {
        if (string.IsNullOrWhiteSpace(_keyId) || string.IsNullOrWhiteSpace(_keySecret))
            throw new InvalidOperationException("Set Razorpay__KeyId and Razorpay__KeySecret to enable checkout.");
        if (!_keyId.StartsWith("rzp_test_", StringComparison.Ordinal))
            throw new InvalidOperationException("Checkout is restricted to Razorpay test-mode keys.");
    }
}
