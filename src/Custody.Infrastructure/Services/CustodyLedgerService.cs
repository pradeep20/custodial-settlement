using System.Text.Json;
using Custody.Application.Contracts;
using Custody.Application.Interfaces;
using Custody.Domain.Entities;
using Custody.Domain.Services;
using Custody.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Custody.Infrastructure.Services;

public sealed class CustodyLedgerService : ICustodyLedgerService
{
    private readonly CustodyDbContext _db;
    private readonly ICustodyRealtimeNotifier _notifier;

    public CustodyLedgerService(CustodyDbContext db, ICustodyRealtimeNotifier notifier)
    {
        _db = db;
        _notifier = notifier;
    }

    public async Task<SettlementInstruction> IngestInstructionAsync(Sese023SettlementInstructed msg, CancellationToken ct)
    {
        var existing = await _db.Settlements.FirstOrDefaultAsync(x => x.MessageId == msg.MessageId, ct);
        if (existing is not null)
            return existing; // Idempotent guard

        var instruction = new SettlementInstruction
        {
            MessageId = msg.MessageId,
            Isin = msg.Isin,
            Currency = msg.Currency,
            DebitAccountId = msg.DebitAccountId,
            CreditAccountId = msg.CreditAccountId,
            ExpectedAmount = msg.ExpectedAmount,
            TradeDate = msg.TradeDate,
            SettlementDate = msg.SettlementDate,
            Status = SettlementStatus.PendingInstruction,
            AuditTrailJson = AppendAudit("[]", "SYSTEM", $"Ingested sese.023 instruction for {msg.ExpectedAmount:F4} {msg.Currency}")
        };

        _db.Settlements.Add(instruction);
        await _db.SaveChangesAsync(ct);

        await _notifier.NotifyStateChangedAsync(
            new CustodyStateChangedNotification("InstructionIngested", instruction, null, DateTimeOffset.UtcNow),
            ct);

        return instruction;
    }

    public async Task<SettlementInstruction?> ReconcileCustodianFeedAsync(Camt053StatementConfirmed feed, CancellationToken ct)
    {
        await using var tx = await _db.Database.BeginTransactionAsync(ct);

        var settlement = await _db.Settlements
            .FirstOrDefaultAsync(x => x.MessageId == feed.RelatedMessageId, ct);

        if (settlement is null)
            return null;

        if (settlement.Status == SettlementStatus.Settled)
            return settlement; // Already settled idempotently

        settlement.CustodianConfirmedAmount = feed.ConfirmedAmount;

        if (settlement.ExpectedAmount != feed.ConfirmedAmount)
        {
            var delta = feed.ConfirmedAmount - settlement.ExpectedAmount;
            settlement.Status = SettlementStatus.BreakAmountMismatch;
            settlement.BreakReason = $"Amount mismatch: Expected {settlement.ExpectedAmount:F4}, Custodian {feed.ConfirmedAmount:F4} (Delta {delta:F4})";
            settlement.AuditTrailJson = AppendAudit(settlement.AuditTrailJson, "RECON_ENGINE", settlement.BreakReason);
            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            await _notifier.NotifyStateChangedAsync(
                new CustodyStateChangedNotification("ReconciliationBreakDetected", settlement, null, DateTimeOffset.UtcNow),
                ct);

            return settlement;
        }

        var updatedAccounts = await ExecuteDoubleEntryPostingAsync(
            settlement.Id,
            settlement.DebitAccountId,
            settlement.CreditAccountId,
            settlement.Currency,
            feed.ConfirmedAmount,
            $"SETTLE:{settlement.MessageId}",
            ct);

        settlement.Status = SettlementStatus.Settled;
        settlement.BreakReason = null;
        settlement.AuditTrailJson = AppendAudit(settlement.AuditTrailJson, "RECON_ENGINE", $"Matched & Settled via camt.053 ({feed.StatementId})");

        await _db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        await _notifier.NotifyStateChangedAsync(
            new CustodyStateChangedNotification("SettlementCompleted", settlement, updatedAccounts, DateTimeOffset.UtcNow),
            ct);

        return settlement;
    }

    public async Task<SettlementInstruction> ResolveBreakManuallyAsync(ResolveBreakCommand cmd, CancellationToken ct)
    {
        await using var tx = await _db.Database.BeginTransactionAsync(ct);

        var settlement = await _db.Settlements.FirstOrDefaultAsync(x => x.Id == cmd.SettlementId, ct)
            ?? throw new KeyNotFoundException("Settlement not found.");

        if (settlement.Status == SettlementStatus.Settled)
            return settlement;

        var amountToPost = cmd.ForceApproveCustodianAmount && settlement.CustodianConfirmedAmount.HasValue
            ? settlement.CustodianConfirmedAmount.Value
            : settlement.ExpectedAmount;

        var updatedAccounts = await ExecuteDoubleEntryPostingAsync(
            settlement.Id,
            settlement.DebitAccountId,
            settlement.CreditAccountId,
            settlement.Currency,
            amountToPost,
            $"OVERRIDE:{settlement.MessageId}",
            ct);

        settlement.Status = SettlementStatus.Settled;
        settlement.BreakReason = null;
        settlement.AuditTrailJson = AppendAudit(
            settlement.AuditTrailJson,
            cmd.OperatorId,
            $"Manual Break Override ({amountToPost:F4} {settlement.Currency}): {cmd.ResolutionNote}");

        await _db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        await _notifier.NotifyStateChangedAsync(
            new CustodyStateChangedNotification("BreakManuallyResolved", settlement, updatedAccounts, DateTimeOffset.UtcNow),
            ct);

        return settlement;
    }

    public async Task DistributeCorporateActionAsync(
        Guid corpActionId,
        Guid omnibusDividendAccountId,
        IReadOnlyList<(Guid AccountId, decimal Units)> holdings,
        CancellationToken ct)
    {
        await using var tx = await _db.Database.BeginTransactionAsync(ct);

        var ca = await _db.CorporateActions.FirstOrDefaultAsync(x => x.Id == corpActionId, ct)
            ?? throw new KeyNotFoundException("Corporate action not found.");

        if (ca.IsDistributed)
            return;

        var weights = holdings.Select(h => new PositionWeight(h.AccountId, h.Units)).ToList();
        var allocations = CorporateActionAllocator.AllocateProRata(ca.TotalPoolAmount, weights);
        var touchedAccounts = new Dictionary<Guid, CustodialAccount>();

        foreach (var alloc in allocations.Where(a => a.AllocatedAmount > 0))
        {
            var accounts = await ExecuteDoubleEntryPostingAsync(
                ca.Id,
                omnibusDividendAccountId,
                alloc.AccountId,
                ca.Currency,
                alloc.AllocatedAmount,
                $"CORPACT:{ca.CorpActionRef}",
                ct);

            foreach (var acc in accounts)
                touchedAccounts[acc.Id] = acc;
        }

        ca.IsDistributed = true;
        await _db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        await _notifier.NotifyStateChangedAsync(
            new CustodyStateChangedNotification("CorporateActionDistributed", null, touchedAccounts.Values.ToList(), DateTimeOffset.UtcNow),
            ct);
    }

    private async Task<IReadOnlyList<CustodialAccount>> ExecuteDoubleEntryPostingAsync(
        Guid transactionId,
        Guid debitAccountId,
        Guid creditAccountId,
        string currency,
        decimal amount,
        string reference,
        CancellationToken ct)
    {
        // Deterministic lock ordering to prevent deadlocks
        var orderedIds = new[] { debitAccountId, creditAccountId }.OrderBy(id => id).ToArray();

        var lockedAccounts = await _db.Accounts
            .FromSqlInterpolated($"""SELECT * FROM "Accounts" WHERE "Id" = ANY({orderedIds}) ORDER BY "Id" FOR UPDATE""")
            .ToListAsync(ct);

        var debitAcc = lockedAccounts.First(a => a.Id == debitAccountId);
        var creditAcc = lockedAccounts.First(a => a.Id == creditAccountId);

        if (debitAcc.Currency != currency || creditAcc.Currency != currency)
            throw new InvalidOperationException("Currency mismatch across custodial accounts.");

        debitAcc.Balance -= amount;
        debitAcc.UpdatedAt = DateTimeOffset.UtcNow;

        creditAcc.Balance += amount;
        creditAcc.UpdatedAt = DateTimeOffset.UtcNow;

        _db.JournalEntries.AddRange(
            new JournalEntry
            {
                TransactionId = transactionId,
                AccountId = debitAccountId,
                Currency = currency,
                Direction = EntryDirection.Debit,
                Amount = amount,
                Reference = reference
            },
            new JournalEntry
            {
                TransactionId = transactionId,
                AccountId = creditAccountId,
                Currency = currency,
                Direction = EntryDirection.Credit,
                Amount = amount,
                Reference = reference
            });

        return lockedAccounts;
    }

    private static string AppendAudit(string existingJson, string actor, string note)
    {
        var list = JsonSerializer.Deserialize<List<object>>(existingJson) ?? new List<object>();
        list.Add(new { Timestamp = DateTimeOffset.UtcNow, Actor = actor, Note = note });
        return JsonSerializer.Serialize(list);
    }
}
