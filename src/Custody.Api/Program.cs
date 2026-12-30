using Custody.Api.Hubs;
using Custody.Application.Contracts;
using Custody.Application.Interfaces;
using Custody.Infrastructure.Messaging;
using Custody.Infrastructure.Persistence;
using Custody.Infrastructure.Services;
using MassTransit;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddSignalR();

builder.Services.AddCors(options =>
    options.AddDefaultPolicy(p => p
        .WithOrigins("http://localhost:4200")
        .AllowAnyHeader()
        .AllowAnyMethod()
        .AllowCredentials()));

var connString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("ConnectionStrings:DefaultConnection is required.");

builder.Services.AddDbContext<CustodyDbContext>(opt => opt.UseNpgsql(connString));
builder.Services.AddScoped<ICustodyLedgerService, CustodyLedgerService>();
builder.Services.AddSingleton<ICustodyRealtimeNotifier, SignalRCustodyRealtimeNotifier>();

builder.Services.AddMassTransit(x =>
{
    x.AddConsumer<Sese023Consumer>();
    x.AddConsumer<Camt053Consumer>();

    x.AddEntityFrameworkOutbox<CustodyDbContext>(o =>
    {
        o.UsePostgres();
        o.UseBusOutbox();
    });

    x.UsingRabbitMq((context, cfg) =>
    {
        var rabbitHost = builder.Configuration["RabbitMq:Host"] ?? "localhost";
        cfg.Host(rabbitHost, "/", h =>
        {
            h.Username("guest");
            h.Password("guest");
        });
        cfg.ConfigureEndpoints(context);
    });
});

var app = builder.Build();
app.UseCors();
app.UseSwagger();
app.UseSwaggerUI();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<CustodyDbContext>();
    await CustodyDbContextSeed.InitializeAsync(db);
}

app.MapHub<CustodyHub>("/hubs/custody");

app.MapGet("/api/accounts", async (CustodyDbContext db) =>
    await db.Accounts.OrderBy(a => a.AccountNumber).ToListAsync());

app.MapGet("/api/settlements", async (CustodyDbContext db) =>
    await db.Settlements.OrderByDescending(s => s.SettlementDate).Take(100).ToListAsync());

app.MapGet("/api/ledger", async (CustodyDbContext db) =>
    await db.JournalEntries.OrderByDescending(j => j.CreatedAt).Take(100).ToListAsync());

app.MapPost("/api/settlements/resolve-break", async (ResolveBreakCommand cmd, ICustodyLedgerService svc, CancellationToken ct) =>
{
    var updated = await svc.ResolveBreakManuallyAsync(cmd, ct);
    return Results.Ok(updated);
});

// Chaos & Institutional Feed Simulator
app.MapPost("/api/simulator/run", async (string scenario, IPublishEndpoint bus, CustodyDbContext db, CancellationToken ct) =>
{
    var msgId = $"SESE-{DateTimeOffset.UtcNow:yyyyMMddHHmmssfff}";
    var usdNostro = Guid.Parse("11111111-1111-1111-1111-111111111111");
    var usdFund = Guid.Parse("22222222-2222-2222-2222-222222222222");

    var instruction = new Sese023SettlementInstructed(
        msgId, "US0378331005", "USD", usdNostro, usdFund, 250_000.0000m,
        DateTimeOffset.UtcNow, DateTimeOffset.UtcNow);

    await bus.Publish(instruction, ct);

    if (scenario == "clean-match")
    {
        await bus.Publish(new Camt053StatementConfirmed($"CAMT-{Guid.NewGuid():N}", msgId, "USD", 250_000.0000m, DateTimeOffset.UtcNow), ct);
    }
    else if (scenario == "penny-break")
    {
        await bus.Publish(new Camt053StatementConfirmed($"CAMT-{Guid.NewGuid():N}", msgId, "USD", 249_999.9700m, DateTimeOffset.UtcNow), ct);
    }
    else if (scenario == "duplicate-storm")
    {
        var feed = new Camt053StatementConfirmed($"CAMT-{Guid.NewGuid():N}", msgId, "USD", 250_000.0000m, DateTimeOffset.UtcNow);
        await bus.Publish(feed, ct);
        await bus.Publish(feed, ct);
        await bus.Publish(feed, ct);
    }

    await db.SaveChangesAsync(ct); // Flushes MassTransit Outbox atomically
    return Results.Accepted($"/api/settlements", new { MessageId = msgId, Scenario = scenario });
});

app.Run();
