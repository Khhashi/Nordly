using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Caching.Distributed;
using Nordly.Domain.Services;
using Nordly.Domain.Interfaces;
using Microsoft.EntityFrameworkCore;
using Nordly.Infrastructure.Data;
using Nordly.Infrastructure.Repositories;
using Nordly.Web;
using Nordly.Web.Services;
using System.Globalization;
using System.Threading.RateLimiting;

// Norsk tusenskille (1 227 kr). Resten av formateringen er uendret, så dette virker også uten språkdata i containeren.
var culture = (CultureInfo)CultureInfo.InvariantCulture.Clone();
culture.NumberFormat.NumberGroupSeparator = "\u00a0";
CultureInfo.DefaultThreadCurrentCulture = culture;
CultureInfo.CurrentCulture = culture;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorPages();
var rawConnectionString = builder.Configuration.GetConnectionString("DefaultConnection")
                          ?? throw new InvalidOperationException("ConnectionStrings:DefaultConnection is required.");
var connectionString = DatabaseConnectionString.Normalize(rawConnectionString);
builder.Services.AddDbContextFactory<OrderDbContext>(options => options.UseNpgsql(connectionString));
builder.Services.AddSingleton<TimeProvider>(TimeProvider.System);
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("passwordless-login", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(15),
                QueueLimit = 0,
                AutoReplenishment = true
            }));
});
builder.Services.AddIdentityCore<CustomerAccount>(options =>
    {
        options.User.RequireUniqueEmail = true;
        options.SignIn.RequireConfirmedEmail = true;
    })
    .AddEntityFrameworkStores<OrderDbContext>()
    .AddSignInManager()
    .AddDefaultTokenProviders();
builder.Services.AddAuthentication(IdentityConstants.ApplicationScheme)
    .AddIdentityCookies();
builder.Services.AddDataProtection()
    .PersistKeysToDbContext<OrderDbContext>()
    .SetApplicationName("Nordly");
builder.Services.AddSingleton<PostgresDistributedCache>();
builder.Services.AddSingleton<IDistributedCache>(serviceProvider =>
    serviceProvider.GetRequiredService<PostgresDistributedCache>());
builder.Services.AddHostedService<DistributedCacheCleanupService>();
builder.Services.AddSingleton<NewsletterUnsubscribeToken>();
builder.Services.AddScoped<NewsletterUnsubscribeLink>();
builder.Services.AddScoped<NewsletterSignupPreparation>();
builder.Services.AddScoped<NewsletterSignupStore>();
builder.Services.AddScoped<NewsletterSignupDelivery>();
builder.Services.AddScoped<NewsletterSignupService>();
builder.Services.AddScoped<NewsletterSignupRequest>();
builder.Services.AddScoped<PasswordlessLoginService>();
builder.Services.AddHostedService<PasswordlessLoginCodeCleanupService>();
builder.Services.AddHostedService<DemoDataRetentionService>();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromHours(2);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});
builder.Services.AddScoped<OrderService>();
builder.Services.AddScoped<IOrderRepository, OrderRepository>();
if (!string.IsNullOrWhiteSpace(builder.Configuration["Email:BrevoApiKey"]))
{
    builder.Services.AddHttpClient<IOrderConfirmationEmailSender, BrevoOrderConfirmationEmailSender>();
    builder.Services.AddHttpClient<IWelcomeEmailSender, BrevoWelcomeEmailSender>();
    builder.Services.AddHttpClient<IPasswordlessLoginEmailSender, BrevoPasswordlessLoginEmailSender>();
}
else
{
    builder.Services.AddScoped<IOrderConfirmationEmailSender, SmtpOrderConfirmationEmailSender>();
    builder.Services.AddScoped<IWelcomeEmailSender, NoWelcomeEmailSender>();
    builder.Services.AddScoped<IPasswordlessLoginEmailSender, NoPasswordlessLoginEmailSender>();
}
builder.Services.AddScoped<CheckoutOrderProcessor>();

var app = builder.Build();

// Render avslutter HTTPS foran appen. Les X-Forwarded-Proto så appen vet at forespørselen var https.
var forwardedHeaders = new ForwardedHeadersOptions
{
    ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto
};
forwardedHeaders.KnownIPNetworks.Clear();
forwardedHeaders.KnownProxies.Clear();
app.UseForwardedHeaders(forwardedHeaders);

var stripeSecretKey = app.Configuration["Stripe:SecretKey"];
StripeTestModeValidator.EnsureTestMode(stripeSecretKey);

if (!app.Environment.IsDevelopment())
{
    var stripeWebhookSecret = app.Configuration["Stripe:WebhookSecret"];
    if (string.IsNullOrWhiteSpace(stripeSecretKey) || string.IsNullOrWhiteSpace(stripeWebhookSecret))
    {
        throw new InvalidOperationException("Stripe:SecretKey and Stripe:WebhookSecret must be configured in production.");
    }
}

await StartupDatabaseRetry.ExecuteAsync(async () =>
{
    // Use a fresh context for each attempt, so failed connections are not reused.
    await using var scope = app.Services.CreateAsyncScope();
    var db = scope.ServiceProvider.GetRequiredService<OrderDbContext>();
    var pendingMigrations = (await db.Database.GetPendingMigrationsAsync()).ToArray();
    if (pendingMigrations.Length > 0)
    {
        throw new InvalidOperationException(
            $"Database migrations are pending ({string.Join(", ", pendingMigrations)}). Apply them before starting Nordly.");
    }

    if (!await db.Products.AnyAsync())
    {
        db.Products.AddRange(StorefrontCatalog.Products.Select(product =>
            new Nordly.Domain.Entities.Product(product.Name, product.Price)
            {
                Id = product.Id
            }));
        await db.SaveChangesAsync();
    }
}, app.Logger, TimeSpan.FromSeconds(2));

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

if (app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}

// Bare egne skript og stilark lastes, og ingen andre nettsteder kan vise butikken i en ramme.
// Stripe må stå i form-action fordi betalingsskjemaet sendes videre dit.
app.Use(async (context, next) =>
{
    var headers = context.Response.Headers;
    headers.ContentSecurityPolicy =
        "default-src 'self'; script-src 'self'; style-src 'self' 'unsafe-inline'; img-src 'self' data:; "
        + "object-src 'none'; base-uri 'self'; frame-ancestors 'none'; form-action 'self' https://checkout.stripe.com";
    headers.XContentTypeOptions = "nosniff";
    headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
    await next();
});
app.UseStaticFiles();
app.UseRouting();
app.UseRateLimiter();
app.UseSession();
app.Use(async (context, next) =>
{
    await context.Session.LoadAsync(context.RequestAborted);
    await next();
});
app.UseAuthentication();
app.UseAuthorization();
// Lett keep-alive for cron-job.org: ingen database, ingen sesjon. Holder Render våken uten å vekke Neon.
app.MapGet("/ping", () => Results.Text("ok")).ShortCircuit();
// Full sjekk som også når databasen. Brukes av Render sin healthCheckPath.
app.MapGet("/health", async (OrderDbContext db, CancellationToken cancellationToken) =>
    await db.Database.CanConnectAsync(cancellationToken)
        ? Results.Ok("healthy")
        : Results.Problem("Database is unavailable.", statusCode: StatusCodes.Status503ServiceUnavailable))
    .ShortCircuit();
app.MapPost("/api/stripe/webhook", async (HttpRequest request, CheckoutOrderProcessor processor, IConfiguration configuration) =>
{
    var webhookSecret = configuration["Stripe:WebhookSecret"];
    if (string.IsNullOrWhiteSpace(webhookSecret))
        return Results.Problem("Stripe webhook secret is not configured.", statusCode: StatusCodes.Status503ServiceUnavailable);

    var json = await new StreamReader(request.Body).ReadToEndAsync();
    Stripe.Event stripeEvent;
    try
    {
        stripeEvent = Stripe.EventUtility.ConstructEvent(json, request.Headers["Stripe-Signature"], webhookSecret);
    }
    catch (Stripe.StripeException)
    {
        return Results.BadRequest();
    }

    // Ordren opprettes her selv om kunden lukker nettleseren før bekreftelsessiden lastes.
    // CheckoutOrderProcessor sørger for at samme betaling bare gir én ordre og én e-post.
    if (stripeEvent.Type is "checkout.session.completed" or "checkout.session.async_payment_succeeded"
        && stripeEvent.Data.Object is Stripe.Checkout.Session session)
    {
        await processor.ProcessPaidSessionAsync(session);
    }

    return Results.Ok();
});
app.MapRazorPages();

app.Run();
