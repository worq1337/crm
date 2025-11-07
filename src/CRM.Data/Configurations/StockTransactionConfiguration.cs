using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using CRM.Domain.Models;
using CRM.Domain.Enums;

namespace CRM.Data.Configurations;

public class StockTransactionConfiguration : IEntityTypeConfiguration<StockTransaction>
{
    public void Configure(EntityTypeBuilder<StockTransaction> builder)
    {
        builder.ToTable("stock_transactions");

        builder.HasKey(t => t.Id);
        builder.Property(t => t.Id).HasColumnName("id");

        builder.Property(t => t.GroupId)
            .HasColumnName("group_id")
            .IsRequired();

        builder.Property(t => t.Kind)
            .HasColumnName("kind")
            .HasConversion(
                v => v.ToString(),
                v => (TransactionKind)Enum.Parse(typeof(TransactionKind), v, true))
            .IsRequired();

        builder.Property(t => t.QtyChange)
            .HasColumnName("qty_change")
            .IsRequired();

        builder.Property(t => t.Reference)
            .HasColumnName("reference")
            .HasMaxLength(200);

        builder.Property(t => t.Comment)
            .HasColumnName("comment");

        builder.Property(t => t.CreatedAt)
            .HasColumnName("created_at")
            .HasDefaultValueSql("datetime('now')")
            .IsRequired();

        // Индексы
        builder.HasIndex(t => t.GroupId);
        builder.HasIndex(t => new { t.Kind, t.CreatedAt });
    }
}

