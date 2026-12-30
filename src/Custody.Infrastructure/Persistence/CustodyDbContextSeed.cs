using Custody.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Custody.Infrastructure.Persistence;

public static class CustodyDbContextSeed
{
    private static readonly CustodialAccount[] SeedAccounts =
    [
        new() { Id = Guid.Parse("11111111-1111-1111-1111-111111111111"), AccountNumber = "NT-NOSTRO-USD-01", ClientCode = "NORTHERN-OMNIBUS", Currency = "USD", Balance = 50_000_000.0000m },
        new() { Id = Guid.Parse("22222222-2222-2222-2222-222222222222"), AccountNumber = "NT-FUND-ALPHA-USD", ClientCode = "VANGUARD-INST-01", Currency = "USD", Balance = 12_500_000.0000m },
        new() { Id = Guid.Parse("33333333-3333-3333-3333-333333333333"), AccountNumber = "NT-NOSTRO-EUR-01", ClientCode = "NORTHERN-OMNIBUS", Currency = "EUR", Balance = 30_000_000.0000m },
        new() { Id = Guid.Parse("44444444-4444-4444-4444-444444444444"), AccountNumber = "NT-FUND-BETA-EUR", ClientCode = "BLACKROCK-EU-02", Currency = "EUR", Balance = 8_750_000.0000m }
    ];

    public static async Task InitializeAsync(CustodyDbContext db, CancellationToken cancellationToken = default)
    {
        await db.Database.EnsureCreatedAsync(cancellationToken);

        var seedIds = SeedAccounts.Select(account => account.Id).ToArray();
        var existingIds = await db.Accounts
            .Where(account => seedIds.Contains(account.Id))
            .Select(account => account.Id)
            .ToListAsync(cancellationToken);
        var existingIdSet = existingIds.ToHashSet();
        var missingAccounts = SeedAccounts.Where(account => !existingIdSet.Contains(account.Id));

        db.Accounts.AddRange(missingAccounts);
        await db.SaveChangesAsync(cancellationToken);
    }
}
