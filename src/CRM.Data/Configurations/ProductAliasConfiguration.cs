using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using CRM.Domain.Models;

namespace CRM.Data.Configurations;

public class ProductAliasConfiguration : IEntityTypeConfiguration<ProductAlias>
{
    public void Configure(EntityTypeBuilder<ProductAlias> builder)
    {
        builder.ToTable("product_aliases");

        builder.HasKey(a => a.Id);
        builder.Property(a => a.Id).HasColumnName("id");

        builder.Property(a => a.GroupId)
            .HasColumnName("group_id")
            .IsRequired();

        builder.Property(a => a.Alias)
            .HasColumnName("alias")
            .HasMaxLength(500)
            .IsRequired();

        builder.Property(a => a.NormalizedAlias)
            .HasColumnName("normalized_alias")
            .HasMaxLength(500)
            .IsRequired();

        builder.Property(a => a.IsPrimary)
            .HasColumnName("is_primary")
            .HasDefaultValue(false)
            .IsRequired();

        builder.Property(a => a.CreatedAt)
            .HasColumnName("created_at")
            .HasDefaultValueSql("datetime('now')")
            .IsRequired();

        // Индексы
        builder.HasIndex(a => a.NormalizedAlias).IsUnique();
        builder.HasIndex(a => a.GroupId);
    }
}

