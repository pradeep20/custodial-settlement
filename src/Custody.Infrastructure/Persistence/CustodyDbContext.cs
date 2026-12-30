using Custody.Domain.Entities;
using MassTransit;
using Microsoft.EntityFrameworkCore;

namespace Custody.Infrastructure.Persistence;

public sealed class CustodyDbContext : DbContext
{
    public CustodyDbContext(DbContextOptions<CustodyDbContext> options) : base(options) { }

    public DbSet<CustodialAccount> Accounts => Set<CustodialAccount>();
    public DbSet<JournalEntry> JournalEntries => Set<JournalEntry>();
    public DbSet<SettlementInstruction> Settlements => Set<SettlementInstruction>();
    public DbSet<CorporateActionEvent> CorporateActions => Set<CorporateActionEvent>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<CustodialAccount>(b =>
        {
            b.HasKey(x => x.Id);
            b.HasIndex(x => x.AccountNumber).IsUnique();
            b.Property(x => x.Currency).HasMaxLength(3).IsRequired();
            b.Property(x => x.Balance).HasPrecision(19, 4);
        });

        modelBuilder.Entity<JournalEntry>(b =>
        {
            b.HasKey(x => x.Id);
            b.HasIndex(x => x.TransactionId);
            b.HasIndex(x => new { x.AccountId, x.CreatedAt });
            b.Property(x => x.Currency).HasMaxLength(3).IsRequired();
            b.Property(x => x.Amount).HasPrecision(19, 4);
        });

        modelBuilder.Entity<SettlementInstruction>(b =>
        {
            b.HasKey(x => x.Id);
            b.HasIndex(x => x.MessageId).IsUnique();
            b.Property(x => x.Isin).HasMaxLength(12).IsRequired();
            b.Property(x => x.Currency).HasMaxLength(3).IsRequired();
            b.Property(x => x.ExpectedAmount).HasPrecision(19, 4);
            b.Property(x => x.CustodianConfirmedAmount).HasPrecision(19, 4);
            b.Property(x => x.AuditTrailJson).HasColumnType("jsonb");
        });

        modelBuilder.Entity<CorporateActionEvent>(b =>
        {
            b.HasKey(x => x.Id);
            b.HasIndex(x => x.CorpActionRef).IsUnique();
            b.Property(x => x.TotalPoolAmount).HasPrecision(19, 4);
        });

        // MassTransit EF Core Transactional Outbox & Inbox
        modelBuilder.AddInboxStateEntity();
        modelBuilder.AddOutboxMessageEntity();
        modelBuilder.AddOutboxStateEntity();
    }
}
