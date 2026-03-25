using System.Text.Json;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using NFCPay.Application;
using NFCPay.Application.Abstractions;
using NFCPay.Application.Models;
using NFCPay.Application.Services;
using NFCPay.Domain.Ids;
using NFCPay.Domain.ValueObjects;
using NFCPay.Infrastructure;
using NFCPay.Infrastructure.Persistence;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();

builder.Host.UseSerilog((ctx, lc) =>
    lc.ReadFrom.Configuration(ctx.Configuration)
        .Enrich.FromLogContext()
        .WriteTo.Console());

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddFixedWindowLimiter("resolve", o =>
    {
        o.PermitLimit = 30;
        o.Window = TimeSpan.FromMinutes(1);
    });
    options.AddFixedWindowLimiter("execute", o =>
    {
        o.PermitLimit = 10;
        o.Window = TimeSpan.FromMinutes(1);
    });
});

builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddApplication(builder.Configuration);

builder.Services.AddOpenTelemetry()
    .ConfigureResource(r => r.AddService(serviceName: "NFCPay.Api"))
    .WithTracing(tracing =>
    {
        tracing
            .AddAspNetCoreInstrumentation()
            .AddHttpClientInstrumentation();

        var otlp = builder.Configuration["OTEL_EXPORTER_OTLP_ENDPOINT"];
        if (!string.IsNullOrWhiteSpace(otlp))
        {
            tracing.AddOtlpExporter();
        }
    })
    .WithMetrics(metrics =>
    {
        metrics
            .AddAspNetCoreInstrumentation()
            .AddRuntimeInstrumentation()
            ;

        var otlp = builder.Configuration["OTEL_EXPORTER_OTLP_ENDPOINT"];
        if (!string.IsNullOrWhiteSpace(otlp))
        {
            metrics.AddOtlpExporter();
        }
    });

builder.Services.AddHealthChecks();

var app = builder.Build();

app.UseSerilogRequestLogging();
app.UseRateLimiter();

// Correlation ID (simple MVP)
app.Use(async (ctx, next) =>
{
    var cid = ctx.Request.Headers.TryGetValue("X-Correlation-Id", out var v) && !string.IsNullOrWhiteSpace(v)
        ? v.ToString()
        : Guid.NewGuid().ToString("N");
    ctx.Response.Headers["X-Correlation-Id"] = cid;
    ctx.Items["CorrelationId"] = cid;
    await next();
});

// Exception mapping
app.Use(async (ctx, next) =>
{
    try
    {
        await next();
    }
    catch (Exception ex)
    {
        var (status, code, msg) = ex switch
        {
            NFCPay.Domain.Primitives.DomainException de => (StatusCodes.Status400BadRequest, ErrorCodes.Validation, de.Message),
            _ => (StatusCodes.Status500InternalServerError, ErrorCodes.Internal, "Unexpected error")
        };

        ctx.Response.StatusCode = status;
        ctx.Response.ContentType = "application/json";
        await ctx.Response.WriteAsync(JsonSerializer.Serialize(new { error = new ApiError(code, msg, ex is NFCPay.Domain.Primitives.DomainException ? null : ex.Message) }));
    }
});

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapHealthChecks("/health/live");
app.MapHealthChecks("/health/ready");

// --- Auth stub (MVP) ---
static bool TryGetUser(HttpContext ctx, out UserId userId, out string role)
{
    userId = default;
    role = "passenger";
    if (!ctx.Request.Headers.TryGetValue("X-User-Id", out var v)) return false;
    if (!Guid.TryParse(v.ToString(), out var g)) return false;
    userId = new UserId(g);
    if (ctx.Request.Headers.TryGetValue("X-Role", out var r) && !string.IsNullOrWhiteSpace(r))
    {
        role = r.ToString();
    }
    return true;
}

// --- API ---
app.MapPost("/v1/payment-intents", async (HttpContext ctx, PaymentIntentCreateDto dto, PaymentService svc, CancellationToken ct) =>
{
    if (!TryGetUser(ctx, out _, out var role) || !string.Equals(role, "driver", StringComparison.OrdinalIgnoreCase))
    {
        return Results.Unauthorized();
    }

    var merchantId = new MerchantId(dto.MerchantId);
    var money = Money.Of(dto.Amount, Currency.From(dto.Currency));
    var ttl = TimeSpan.FromSeconds(dto.ExpiresInSeconds is <= 0 or > 600 ? 180 : dto.ExpiresInSeconds);

    var (intent, token) = await svc.CreateIntentAsync(merchantId, money, ttl, ct);
    return Results.Ok(new
    {
        paymentIntentId = intent.Id.Value,
        intentToken = token,
        expiresAt = intent.ExpiresAt
    });
})
.WithName("CreatePaymentIntent");

app.MapGet("/v1/payment-intents/{id:guid}", async (Guid id, IPaymentIntentRepository repo, CancellationToken ct) =>
{
    var intent = await repo.GetByIdAsync(new PaymentIntentId(id), ct);
    return intent is null
        ? Results.NotFound(new { error = new ApiError(ErrorCodes.NotFound, "PaymentIntent not found") })
        : Results.Ok(new
        {
            id = intent.Id.Value,
            merchantId = intent.MerchantId.Value,
            amount = intent.Amount.Amount,
            currency = intent.Amount.Currency.Code,
            status = intent.Status.ToString(),
            expiresAt = intent.ExpiresAt,
            createdAt = intent.CreatedAt,
            paidAt = intent.PaidAt
        });
})
.WithName("GetPaymentIntent");

app.MapPost("/v1/payment-intents/resolve", async (ResolveIntentDto dto, PaymentService svc, CancellationToken ct) =>
{
    var deviceId = dto.DeviceId is null ? (DeviceId?)null : new DeviceId(dto.DeviceId.Value);
    var (intent, _) = await svc.ResolveIntentAsync(dto.IntentToken, deviceId, ct);
    return Results.Ok(new
    {
        paymentIntentId = intent.Id.Value,
        merchantId = intent.MerchantId.Value,
        amount = intent.Amount.Amount,
        currency = intent.Amount.Currency.Code,
        status = intent.Status.ToString(),
        expiresAt = intent.ExpiresAt
    });
})
.RequireRateLimiting("resolve")
.WithName("ResolvePaymentIntent");

app.MapPost("/v1/payment-attempts", async (HttpContext ctx, ExecuteAttemptDto dto, PaymentService svc, IIdempotencyStore idem, CancellationToken ct) =>
{
    if (!TryGetUser(ctx, out var userId, out var role) || !string.Equals(role, "passenger", StringComparison.OrdinalIgnoreCase))
    {
        return Results.Unauthorized();
    }

    if (!ctx.Request.Headers.TryGetValue("Idempotency-Key", out var idemHeader) || string.IsNullOrWhiteSpace(idemHeader))
    {
        return Results.BadRequest(new { error = new ApiError(ErrorCodes.IdempotencyKeyMissing, "Idempotency-Key header is required") });
    }

    var idemKey = idemHeader.ToString();
    var scope = $"payment_attempt::{userId.Value:N}";
    var cached = await idem.TryGetAsync(scope, idemKey, ct);
    if (cached.Found)
    {
        return Results.Json(JsonSerializer.Deserialize<JsonElement>(cached.ResponseJson!), statusCode: cached.StatusCode);
    }

    var attempt = await svc.ExecutePaymentAsync(
        dto.IntentToken,
        userId,
        new DeviceId(dto.DeviceId),
        idemKey,
        dto.DevicePlatform,
        dto.AppVersion,
        ct);

    var response = new
    {
        paymentAttemptId = attempt.Id.Value,
        paymentIntentId = attempt.IntentId.Value,
        status = attempt.Status.ToString(),
        completedAt = attempt.CompletedAt,
        debitLedgerEntryId = attempt.DebitLedgerEntryId?.Value,
        creditLedgerEntryId = attempt.CreditLedgerEntryId?.Value
    };

    var json = JsonSerializer.Serialize(response);
    await idem.StoreAsync(scope, idemKey, json, StatusCodes.Status200OK, ttl: TimeSpan.FromMinutes(10), ct);
    return Results.Ok(response);
})
.RequireRateLimiting("execute")
.WithName("ExecutePaymentAttempt");

app.MapGet("/v1/payment-attempts/{id:guid}", async (Guid id, NFCPayDbContext db, CancellationToken ct) =>
{
    var attempt = await db.PaymentAttempts.FirstOrDefaultAsync(x => x.Id == new PaymentAttemptId(id), ct);
    return attempt is null
        ? Results.NotFound(new { error = new ApiError(ErrorCodes.NotFound, "PaymentAttempt not found") })
        : Results.Ok(new
        {
            id = attempt.Id.Value,
            paymentIntentId = attempt.IntentId.Value,
            passengerUserId = attempt.PassengerUserId.Value,
            deviceId = attempt.DeviceId.Value,
            status = attempt.Status.ToString(),
            createdAt = attempt.CreatedAt,
            completedAt = attempt.CompletedAt,
            failureReason = attempt.FailureReason
        });
})
.WithName("GetPaymentAttempt");

app.MapPost("/v1/webhooks/psp/{provider}", async (HttpRequest request, string provider) =>
{
    // Placeholder: verify provider-specific signature headers and body.
    // For MVP, accept and log.
    using var reader = new StreamReader(request.Body);
    var body = await reader.ReadToEndAsync();
    return Results.Accepted(uri: null, value: new { provider, received = true, length = body.Length });
})
.WithName("PspWebhookStub");

app.Run();

public sealed record PaymentIntentCreateDto(Guid MerchantId, decimal Amount, string Currency, int ExpiresInSeconds);
public sealed record ResolveIntentDto(string IntentToken, Guid? DeviceId);
public sealed record ExecuteAttemptDto(string IntentToken, Guid DeviceId, string DevicePlatform, string AppVersion);
