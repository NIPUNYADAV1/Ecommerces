# Marketplace

An Angular storefront with an ASP.NET Core MVC API, MySQL persistence, JWT authentication, customer carts and order tracking, admin catalog management, and Razorpay test-mode checkout.

## Requirements

- .NET 10 SDK
- Node.js 22+ and npm
- MySQL 8+, with the `Oncom` database available (the API creates its tables on first start)

## Configure and run the API

Copy `backend/.env.example` to `backend/.env` and set your local secrets there. The backend loads `backend/.env` automatically; process environment variables override values in that file. Keep `.env` private and use a strong, unique JWT signing key (at least 32 bytes). Razorpay and OpenRouter secrets must only be configured on the backend.

```powershell
Set-Location backend
dotnet run --urls http://localhost:5000
```

The initial admin account is created only when both `InitialAdmin__Email` and `InitialAdmin__Password` are set, and only if that admin account does not already exist. Public registration always creates a customer account. Six starter products are added when the product catalog is empty. Store these environment variables securely and use the exact Razorpay test key pair from your Razorpay dashboard.
The optional shopping assistant uses `OPENROUTER_API_KEY`, read only by the backend process. Its model and app metadata are configured in `backend/appsettings.json`. Never put the provider key in frontend code or commit it to configuration files. Rotate the key previously shared in chat before enabling the assistant.

The sample JWT issuer and audience in `backend/appsettings.json` are `ChatApp` and `ChatAppUsers`, with a 60-minute expiry. Override the sample signing key for every real deployment.

## Run the Angular app

In another terminal:

```powershell
Set-Location frontend
npm install
npm start
```

Browse to `http://localhost:4200`. The Angular API base URL is `http://localhost:5000/api`, configurable in `frontend/src/environments/environment.ts`. Use Razorpay's test payment methods in the checkout dialog.

## API overview

- `POST /api/auth/register`, `POST /api/auth/login`
- Public registration collects a display name and accepts `Customer` or `Seller`; `Admin` accounts are provisioned only from backend configuration
- `GET /api/products?search=...`; admins and sellers can create, update, and remove products; sellers can manage only their own listings
- Authenticated `GET /api/cart`, cart item add/update/remove
- Authenticated `POST /api/orders`, order list and tracking, unpaid order cancellation, payment-order creation/retry, payment verification
- `GET /api/orders/seller` and `PATCH /api/orders/items/{itemId}/status` let sellers manage their own order lines through `Packing`, `OutForDelivery`, and `Delivered`
- Admin-only order list and fulfillment management
- `POST /api/chat` sends a bounded conversation to the server-configured shopping assistant; requests are rate limited and the assistant receives only currently available public catalog details

Removing a product hides it from the storefront and active carts while preserving order history; admins and sellers can restore their own removed listings. On startup, the backend adds the seller ownership, product visibility, and per-item fulfillment columns to an existing MySQL schema without dropping existing data.
