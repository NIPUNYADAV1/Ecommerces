
using System.Threading.RateLimiting;
using System.Text;
using System.Text.Json;
using Ecommerce.Api.Data;
using Ecommerce.Api.Models;
using Ecommerce.Api.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.AspNetCore.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

var envFilePath = Path.Combine(builder.Environment.ContentRootPath, ".env");

if (File.Exists(envFilePath))
{
    foreach (var line in File.ReadLines(envFilePath))
    {
        var entry = line.Trim();

        if (entry.Length == 0 || entry.StartsWith('#'))
        {
            continue;
        }

        var separator = entry.IndexOf('=');

        if (separator <= 0)
        {
            throw new InvalidOperationException(
                $"Invalid entry in {envFilePath}; expected KEY=VALUE.");
        }

        var key = entry[..separator].Trim();
        var value = entry[(separator + 1)..].Trim();

        if (value.StartsWith('"'))
        {
            value = JsonSerializer.Deserialize<string>(value)
                ?? throw new InvalidOperationException(
                    $"Invalid quoted value for {key} in {envFilePath}.");
        }
        else if (value.Length >= 2 && value[0] == '\'' && value[^1] == '\'')
        {
            value = value[1..^1];
        }

        if (Environment.GetEnvironmentVariable(key) is null)
        {
            Environment.SetEnvironmentVariable(key, value);
        }
    }

    builder.Configuration.AddEnvironmentVariables();
}

// ==========================================
// 1. Read JWT Configuration
// ==========================================

var jwtKey = builder.Configuration["Jwt:Key"];
var jwtIssuer = builder.Configuration["Jwt:Issuer"];
var jwtAudience = builder.Configuration["Jwt:Audience"];

if (string.IsNullOrWhiteSpace(jwtKey))
{
    throw new InvalidOperationException(
        "Jwt:Key is missing. Set Jwt__Key in backend\\.env or the process environment.");
}

if (Encoding.UTF8.GetByteCount(jwtKey) < 32)
{
    throw new InvalidOperationException(
        "Jwt:Key must contain at least 32 bytes.");
}

if (string.IsNullOrWhiteSpace(jwtIssuer) ||
    string.IsNullOrWhiteSpace(jwtAudience))
{
    throw new InvalidOperationException(
        "Jwt:Issuer and Jwt:Audience must be configured.");
}

// ==========================================
// 2. Read MySQL Connection String
// ==========================================

var connectionString = builder.Configuration
    .GetConnectionString("Default");

if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException(
        "ConnectionStrings:Default is missing. Set ConnectionStrings__Default in backend\\.env or the process environment.");
}

// ==========================================
// 3. Register Application Services
// ==========================================

builder.Services.AddControllers();
builder.Services.AddOpenApi();

// Database Connection
builder.Services.AddDbContext<StoreDbContext>(options =>
    options.UseMySql(
        connectionString,
        ServerVersion.AutoDetect(connectionString)));

// Password Hashing
builder.Services.AddScoped<
    IPasswordHasher<AppUser>,
    PasswordHasher<AppUser>>();

// Custom Services
builder.Services.AddScoped<ITokenService, TokenService>();

builder.Services.AddHttpClient<IRazorpayService, RazorpayService>();

builder.Services.AddHttpClient<IOpenRouterChatService, OpenRouterChatService>(client =>
{
    client.BaseAddress = new Uri("https://openrouter.ai/api/v1/");
    client.Timeout = TimeSpan.FromSeconds(60);
});

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    options.AddPolicy("chat", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                AutoReplenishment = true
            }));
});

// ==========================================
// 4. Configure CORS for Angular
// ==========================================

builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
    {
        var frontendOrigin =
            builder.Configuration["Frontend:Origin"]
            ?? "http://localhost:4200";

        policy.WithOrigins(frontendOrigin)
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

// ==========================================
// 5. Configure JWT Authentication
// ==========================================

builder.Services.AddAuthentication(
    JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters =
            new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,

                ValidIssuer = jwtIssuer,
                ValidAudience = jwtAudience,

                IssuerSigningKey = new SymmetricSecurityKey(
                    Encoding.UTF8.GetBytes(jwtKey)),

                ClockSkew = TimeSpan.FromSeconds(30)
            };
    });

builder.Services.AddAuthorization();

// ==========================================
// 6. Build Application
// ==========================================

var app = builder.Build();

// OpenAPI
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

// Middleware Pipeline
app.UseRouting();
app.UseCors("Frontend");
app.UseRateLimiter();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.MapGet("/", () => Results.Ok(new
{
    status = "ok",
    message = "Marketplace API is running.",
    products = "/api/products",
    openApi = "/openapi/v1.json"
}));

app.MapGet("/health", () => Results.Ok(new { status = "healthy" }));

// ==========================================
// 7. Database Initialization
// ==========================================

await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider
        .GetRequiredService<StoreDbContext>();

    await db.Database.EnsureCreatedAsync();
    await StoreSchemaInitializer.EnsureSellerSchemaAsync(db);

    // ======================================
    // 8. Create Initial Admin
    // ======================================

    var adminEmail = builder.Configuration["InitialAdmin:Email"];
    var adminPassword = builder.Configuration["InitialAdmin:Password"];

    if (!string.IsNullOrWhiteSpace(adminEmail) &&
        !string.IsNullOrWhiteSpace(adminPassword))
    {
        var normalizedEmail = adminEmail.Trim().ToLowerInvariant();

        var existingAdmin = await db.Users
            .SingleOrDefaultAsync(user => user.Email == normalizedEmail);

        if (existingAdmin is null)
        {
            var admin = new AppUser
            {
                Name = normalizedEmail.Split('@')[0],
                Email = normalizedEmail,
                PasswordHash = "",
                Role = "Admin"
            };

            var passwordHasher = scope.ServiceProvider
                .GetRequiredService<IPasswordHasher<AppUser>>();

            admin.PasswordHash = passwordHasher.HashPassword(
                admin,
                adminPassword);

            db.Users.Add(admin);

            await db.SaveChangesAsync();
        }
        else if (existingAdmin.Role != "Admin")
        {
            throw new InvalidOperationException(
                "InitialAdmin:Email already belongs to a customer. Configure a different admin email.");
        }
    }

    // ======================================
    // 9. Insert Sample Products
    // ======================================

    if (!await db.Products.AnyAsync())
    {
        db.Products.AddRange(
            new Product
            {
                Name = "Everyday Ceramic Mug",
                Description = "A comfortable, handcrafted mug for slow mornings and long afternoons.",
                ImageUrl = "https://images.unsplash.com/photo-1514228742587-6b1558fcca3d?auto=format&fit=crop&w=900&q=85",
                Price = 399m,
                Stock = 35
            },
            new Product
            {
                Name = "Canvas Market Tote",
                Description = "A sturdy reusable carry-all made for errands, books, and weekends away.",
                ImageUrl = "https://images.unsplash.com/photo-1590874103328-eac38a683ce7?auto=format&fit=crop&w=900&q=85",
                Price = 799m,
                Stock = 24
            },
            new Product
            {
                Name = "Linen Blend Throw",
                Description = "A softly textured layer to bring warmth and calm to your favourite corner.",
                ImageUrl = "https://images.unsplash.com/photo-1600210492486-724fe5c67fb0?auto=format&fit=crop&w=900&q=85",
                Price = 2499m,
                Stock = 12
            },
            new Product
            {
                Name = "Glass Water Bottle",
                Description = "A simple, reusable bottle with a protective sleeve for everyday hydration.",
                ImageUrl = "https://images.unsplash.com/photo-1602143407151-7111542de6e8?auto=format&fit=crop&w=900&q=85",
                Price = 599m,
                Stock = 40
            },
            new Product
            {
                Name = "Desk Plant Planter",
                Description = "A minimal ceramic home for a little greenery on your desk or windowsill.",
                ImageUrl = "https://images.unsplash.com/photo-1485955900006-10f4d324d411?auto=format&fit=crop&w=900&q=85",
                Price = 899m,
                Stock = 18
            },
            new Product
            {
                Name = "Soft Knit Cushion",
                Description = "A tactile cushion cover that adds a warm, easy accent to the living room.",
                ImageUrl = "https://images.unsplash.com/photo-1584100936595-c0654b55a2e2?auto=format&fit=crop&w=900&q=85",
                Price = 1299m,
                Stock = 16
            }
        );

        await db.SaveChangesAsync();
    }

    // Keep sample images visible for products created before image URLs were added.
    var sampleImages = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["Everyday Ceramic Mug"] = "https://images.unsplash.com/photo-1514228742587-6b1558fcca3d?auto=format&fit=crop&w=900&q=85",
        ["Canvas Market Tote"] = "https://images.unsplash.com/photo-1590874103328-eac38a683ce7?auto=format&fit=crop&w=900&q=85",
        ["Linen Blend Throw"] = "https://images.unsplash.com/photo-1600210492486-724fe5c67fb0?auto=format&fit=crop&w=900&q=85",
        ["Glass Water Bottle"] = "https://images.unsplash.com/photo-1602143407151-7111542de6e8?auto=format&fit=crop&w=900&q=85",
        ["Desk Plant Planter"] = "https://images.unsplash.com/photo-1485955900006-10f4d324d411?auto=format&fit=crop&w=900&q=85",
        ["Soft Knit Cushion"] = "https://images.unsplash.com/photo-1584100936595-c0654b55a2e2?auto=format&fit=crop&w=900&q=85"
    };

    var sampleProducts = await db.Products
        .Where(product => product.ImageUrl == "")
        .ToListAsync();

    var updatedImages = false;

    foreach (var product in sampleProducts)
    {
        if (sampleImages.TryGetValue(product.Name, out var imageUrl))
        {
            product.ImageUrl = imageUrl;
            updatedImages = true;
        }
    }

    if (updatedImages)
    {
        await db.SaveChangesAsync();
    }
}

// ==========================================
// 10. Run Application
// ==========================================

app.Run();
