using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Threading.RateLimiting;
using CartesAutomobiles.Api;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.SignalR;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

var jwtSecret = builder.Configuration["Jwt:Secret"] ?? "";
if (jwtSecret.Length < 32)
    throw new InvalidOperationException("Jwt:Secret must contain at least 32 characters.");

builder.Services.AddSingleton<TokenService>();
builder.Services.AddSingleton<MarketStore>();
builder.Services.AddSignalR(options => options.EnableDetailedErrors = false);
builder.Services.AddOpenApi();
builder.Services.AddHealthChecks();
builder.Services.AddHostedService<QuoteWorker>();
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenService(builder.Configuration).ValidationParameters();
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var token = context.Request.Query["access_token"];
                if (!string.IsNullOrEmpty(token) && context.HttpContext.Request.Path.StartsWithSegments("/hubs/market"))
                    context.Token = token;
                return Task.CompletedTask;
            }
        };
    });
builder.Services.AddAuthorization();
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 180,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));
    options.OnRejected = async (context, token) =>
    {
        context.HttpContext.Response.ContentType = "application/json";
        await context.HttpContext.Response.WriteAsJsonAsync(new
        {
            code = "RATE_LIMIT_EXCEEDED",
            message = "Trop de requêtes. Réessayez dans quelques instants.",
            correlationId = context.HttpContext.TraceIdentifier,
            errors = Array.Empty<object>()
        }, token);
    };
    options.AddPolicy("registration", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromHours(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));
});

var app = builder.Build();
app.UseStaticFiles();
app.UseForwardedHeaders();
app.Use(async (context, next) =>
{
    var correlation = context.Request.Headers["X-Correlation-Id"].FirstOrDefault();
    if (!string.IsNullOrWhiteSpace(correlation) && correlation.Length <= 128)
        context.TraceIdentifier = correlation;
    context.Response.Headers["X-Correlation-Id"] = context.TraceIdentifier;
    try
    {
        await next();
    }
    catch (ApiException exception)
    {
        context.Response.StatusCode = exception.Status;
        await context.Response.WriteAsJsonAsync(new
        {
            code = exception.Code,
            message = exception.Message,
            correlationId = context.TraceIdentifier,
            errors = Array.Empty<object>()
        });
    }
    catch (Exception exception)
    {
        context.RequestServices.GetRequiredService<ILoggerFactory>()
            .CreateLogger("UnhandledException")
            .LogError(exception, "Unhandled error. CorrelationId: {CorrelationId}", context.TraceIdentifier);
        if (!context.Response.HasStarted)
        {
            context.Response.StatusCode = StatusCodes.Status500InternalServerError;
            await context.Response.WriteAsJsonAsync(new
            {
                code = "INTERNAL_ERROR",
                message = "Une erreur interne est survenue.",
                correlationId = context.TraceIdentifier,
                errors = Array.Empty<object>()
            });
        }
    }
});
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapHealthChecks("/health", new HealthCheckOptions
{
    ResponseWriter = async (context, _) =>
{
    context.Response.ContentType = "application/json";
    await context.Response.WriteAsJsonAsync(new
    {
        status = "healthy",
        group = context.RequestServices.GetRequiredService<MarketStore>().Group,
        timestamp = DateTimeOffset.UtcNow
    });
}
}).AllowAnonymous();

app.MapPost("/auth/login", (LoginRequest request, MarketStore store, TokenService tokens) =>
{
    var user = store.Authenticate(request.Username, request.Password);
    return Results.Ok(tokens.Create(user));
}).AllowAnonymous().WithName("Login");

app.MapPost("/auth/register", (RegisterRequest request, MarketStore store, TokenService tokens) =>
{
    var user = store.Register(request);
    return Results.Created("/auth/me", tokens.Create(user));
}).AllowAnonymous().WithName("Register").RequireRateLimiting("registration");

app.MapPost("/auth/refresh", (RefreshRequest request, MarketStore store, TokenService tokens) =>
{
    var userId = tokens.ValidateRefresh(request.RefreshToken);
    return Results.Ok(tokens.Create(store.GetUser(userId)));
}).AllowAnonymous().WithName("RefreshToken");

app.MapGet("/cards", (MarketStore store, string? search, string? name, string? brand, string? model,
    string? rarity, string? sort, int page = 1, int pageSize = 20) =>
    Results.Ok(store.GetCards(search, name ?? brand, model, rarity, sort, page, pageSize)))
    .AllowAnonymous().WithName("GetCards");
app.MapGet("/cards/{id:guid}", (Guid id, MarketStore store) => Results.Ok(store.GetCard(id)))
    .AllowAnonymous().WithName("GetCard");
app.MapGet("/cards/{id:guid}/quotes", (Guid id, MarketStore store, int limit = 50) => Results.Ok(store.GetQuotes(id, limit)))
    .AllowAnonymous().WithName("GetQuotes");
app.MapGet("/cards/{id:guid}/offers", (Guid id, MarketStore store) => Results.Ok(store.GetOffers(id)))
    .AllowAnonymous().WithName("GetOffers");

app.MapStarterOnboarding();
// Only AutoMasters (G2) receives this extension. Other deployed groups keep
// their current application and contract.
if (builder.Configuration.GetValue("Boosters:Enabled", builder.Configuration["Group"] == "g2"))
    app.MapBoosters();
var secured = app.MapGroup("").RequireAuthorization();
secured.MapGet("/auth/me", (ClaimsPrincipal principal, MarketStore store) =>
{
    var user = store.GetUser(principal.UserId());
    return Results.Ok(new { user.Id, user.Username, user.DisplayName, user.Balance, group = store.Group });
});
secured.MapPost("/orders/buy", async (BuyRequest request, HttpContext context, MarketStore store, IHubContext<MarketHub> hub) =>
{
    var result = store.Buy(context.User.UserId(), request, context.Request.Headers["Idempotency-Key"].ToString());
    await hub.PublishAsync(result.Events);
    return Results.Ok(result.Value);
}).WithName("BuyOffer");
secured.MapPost("/offers", async (CreateOfferRequest request, ClaimsPrincipal principal, MarketStore store, IHubContext<MarketHub> hub) =>
{
    var result = store.CreateOffer(principal.UserId(), request);
    await hub.PublishAsync(result.Events);
    return Results.Created("/offers", result.Value);
}).WithName("CreateOffer");
secured.MapPatch("/offers/{id:guid}", async (Guid id, UpdateOfferRequest request, ClaimsPrincipal principal, MarketStore store, IHubContext<MarketHub> hub) =>
{
    var result = store.UpdateOffer(principal.UserId(), id, request);
    await hub.PublishAsync(result.Events);
    return Results.Ok(result.Value);
}).WithName("UpdateOffer");
secured.MapDelete("/offers/{id:guid}", async (Guid id, ClaimsPrincipal principal, MarketStore store, IHubContext<MarketHub> hub) =>
{
    var result = store.DeleteOffer(principal.UserId(), id);
    await hub.PublishAsync(result.Events);
    return Results.Ok(result.Value);
}).WithName("DeleteOffer");
secured.MapPost("/offers/{id:guid}/reservations", async (Guid id, CreateReservationRequest request, ClaimsPrincipal principal, MarketStore store, IHubContext<MarketHub> hub) =>
{
    var result = store.Reserve(principal.UserId(), id, request);
    await hub.PublishAsync(result.Events);
    return Results.Created("/reservations", result.Value);
}).WithName("CreateReservation");
secured.MapDelete("/reservations/{id:guid}", async (Guid id, ClaimsPrincipal principal, MarketStore store, IHubContext<MarketHub> hub) =>
{
    var result = store.CancelReservation(principal.UserId(), id);
    await hub.PublishAsync(result.Events);
    return Results.Ok(result.Value);
}).WithName("CancelReservation");
secured.MapGet("/portfolio", (ClaimsPrincipal principal, MarketStore store) => Results.Ok(store.GetPortfolio(principal.UserId())))
    .WithName("GetPortfolio");
secured.MapGet("/transactions", (ClaimsPrincipal principal, MarketStore store, int page = 1, int pageSize = 20) =>
    Results.Ok(store.GetTransactions(principal.UserId(), page, pageSize))).WithName("GetTransactions");
secured.MapGet("/conditional-orders", (ClaimsPrincipal principal, MarketStore store) =>
    Results.Ok(store.GetConditionalOrders(principal.UserId()))).WithName("GetConditionalOrders");
secured.MapPost("/conditional-orders", (CreateConditionalOrderRequest request, ClaimsPrincipal principal, MarketStore store) =>
{
    var result = store.CreateConditionalOrder(principal.UserId(), request);
    return Results.Created("/conditional-orders", result.Value);
}).WithName("CreateConditionalOrder");
secured.MapPatch("/conditional-orders/{id:guid}", (Guid id, UpdateConditionalOrderRequest request, ClaimsPrincipal principal, MarketStore store) =>
    Results.Ok(store.UpdateConditionalOrder(principal.UserId(), id, request).Value)).WithName("UpdateConditionalOrder");
secured.MapDelete("/conditional-orders/{id:guid}", (Guid id, ClaimsPrincipal principal, MarketStore store) =>
    Results.Ok(store.DeleteConditionalOrder(principal.UserId(), id).Value)).WithName("DeleteConditionalOrder");
secured.MapPost("/gifts", async (GiftRequest request, ClaimsPrincipal principal, MarketStore store, IHubContext<MarketHub> hub) =>
{
    var result = store.Gift(principal.UserId(), request);
    await hub.PublishAsync(result.Events);
    return Results.Ok(result.Value);
}).WithName("GiftCard");
secured.MapGet("/notifications", (ClaimsPrincipal principal, MarketStore store) =>
    Results.Ok(store.GetNotifications(principal.UserId()))).WithName("GetNotifications");
secured.MapPatch("/notifications/{id:guid}/read", (Guid id, ClaimsPrincipal principal, MarketStore store) =>
    Results.Ok(store.MarkNotificationRead(principal.UserId(), id))).WithName("ReadNotification");

app.MapHub<MarketHub>("/hubs/market").RequireAuthorization();
app.MapOpenApi().AllowAnonymous();
var swaggerHtml = """
<!doctype html><html lang="fr"><head><meta charset="utf-8"><title>Cartes automobiles API</title>
<link rel="stylesheet" href="https://unpkg.com/swagger-ui-dist@5/swagger-ui.css"></head>
<body><div id="swagger-ui"></div><script src="https://unpkg.com/swagger-ui-dist@5/swagger-ui-bundle.js"></script>
<script>SwaggerUIBundle({url:'/openapi/v1.json',dom_id:'#swagger-ui',persistAuthorization:true});</script></body></html>
""";
app.MapGet("/swagger", () => Results.Content(swaggerHtml, "text/html; charset=utf-8")).AllowAnonymous();
app.MapGet("/admin", () => Results.Content(AdminUi.Html, "text/html; charset=utf-8")).AllowAnonymous();
app.MapGet("/", (MarketStore store) => Results.Ok(new
{
    name = "Cartes automobiles API",
    group = store.Group,
    documentation = "/swagger",
    openApi = "/openapi/v1.json",
    signalR = "/hubs/market",
    gettingStarted = "/getting-started"
})).AllowAnonymous();

app.MapPost("/admin/reset", (HttpContext context, IConfiguration configuration, MarketStore store) =>
{
    if (!IsAdmin(context, configuration))
        return Results.Unauthorized();
    store.Reset();
    return Results.Ok(new { status = "reset", group = store.Group, timestamp = DateTimeOffset.UtcNow });
}).AllowAnonymous();

app.MapGet("/admin/cards", (HttpContext context, IConfiguration configuration, MarketStore store) =>
    IsAdmin(context, configuration) ? Results.Ok(store.AdminGetCards()) : Results.Unauthorized())
    .AllowAnonymous().WithName("AdminGetCards");
app.MapPost("/admin/cards", async (AdminCreateCardRequest request, HttpContext context,
    IConfiguration configuration, MarketStore store, IHubContext<MarketHub> hub) =>
{
    if (!IsAdmin(context, configuration)) return Results.Unauthorized();
    var result = store.AdminCreateCard(request);
    await hub.PublishAsync(result.Events);
    return Results.Created("/admin/cards", result.Value);
}).AllowAnonymous().WithName("AdminCreateCard");
app.MapPut("/admin/cards/{id:guid}", async (Guid id, AdminUpdateCardRequest request, HttpContext context,
    IConfiguration configuration, MarketStore store, IHubContext<MarketHub> hub) =>
{
    if (!IsAdmin(context, configuration)) return Results.Unauthorized();
    var result = store.AdminUpdateCard(id, request);
    await hub.PublishAsync(result.Events);
    return Results.Ok(result.Value);
}).AllowAnonymous().WithName("AdminUpdateCard");
app.MapDelete("/admin/cards/{id:guid}", (Guid id, HttpContext context, IConfiguration configuration, MarketStore store) =>
{
    if (!IsAdmin(context, configuration)) return Results.Unauthorized();
    store.AdminDeleteCard(id);
    return Results.NoContent();
}).AllowAnonymous().WithName("AdminDeleteCard");

app.MapGet("/admin/users", (HttpContext context, IConfiguration configuration, MarketStore store) =>
    IsAdmin(context, configuration) ? Results.Ok(store.AdminGetUsers()) : Results.Unauthorized())
    .AllowAnonymous().WithName("AdminGetUsers");
app.MapPost("/admin/users", (AdminCreateUserRequest request, HttpContext context,
    IConfiguration configuration, MarketStore store) =>
{
    if (!IsAdmin(context, configuration)) return Results.Unauthorized();
    var user = store.AdminCreateUser(request);
    return Results.Created($"/admin/users/{user.Id}", new { user.Id, user.Username, user.DisplayName, user.Balance });
}).AllowAnonymous().WithName("AdminCreateUser");
app.MapPut("/admin/users/{id:guid}", (Guid id, AdminUpdateUserRequest request, HttpContext context,
    IConfiguration configuration, MarketStore store) =>
{
    if (!IsAdmin(context, configuration)) return Results.Unauthorized();
    return Results.Ok(store.AdminUpdateUser(id, request));
}).AllowAnonymous().WithName("AdminUpdateUser");
app.MapDelete("/admin/users/{id:guid}", (Guid id, HttpContext context, IConfiguration configuration, MarketStore store) =>
{
    if (!IsAdmin(context, configuration)) return Results.Unauthorized();
    store.AdminDeleteUser(id);
    return Results.NoContent();
}).AllowAnonymous().WithName("AdminDeleteUser");

app.Run();

static bool IsAdmin(HttpContext context, IConfiguration configuration)
{
    var expected = configuration["Admin:Token"];
    var supplied = context.Request.Headers["X-Admin-Token"].ToString();
    if (string.IsNullOrWhiteSpace(expected) || string.IsNullOrWhiteSpace(supplied)) return false;
    var expectedBytes = Encoding.UTF8.GetBytes(expected);
    var suppliedBytes = Encoding.UTF8.GetBytes(supplied);
    return expectedBytes.Length == suppliedBytes.Length
        && CryptographicOperations.FixedTimeEquals(expectedBytes, suppliedBytes);
}

static class ClaimsExtensions
{
    public static Guid UserId(this ClaimsPrincipal principal)
    {
        var value = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(value, out var id)
            ? id
            : throw new ApiException(StatusCodes.Status401Unauthorized, "INVALID_TOKEN", "Jeton invalide.");
    }
}

public partial class Program;
