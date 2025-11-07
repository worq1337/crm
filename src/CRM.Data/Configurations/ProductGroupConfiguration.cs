using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using CRM.Domain.Models;
using CRM.Domain.Enums;

namespace CRM.Data.Configurations;

public class ProductGroupConfiguration : IEntityTypeConfiguration<ProductGroup>
{
    public void Configure(EntityTypeBuilder<ProductGroup> builder)
    {
        builder.ToTable("product_groups");

        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).HasColumnName("id");

        builder.Property(p => p.Type)
            .HasColumnName("type")
            .HasConversion(
                v => v.ToString().ToLower(),
                v => (ProductType)Enum.Parse(typeof(ProductType), v, true))
            .IsRequired();

        builder.Property(p => p.UnifiedName)
            .HasColumnName("unified_name")
            .HasMaxLength(500)
            .IsRequired();

        builder.Property(p => p.Brand)
            .HasColumnName("brand")
            .HasMaxLength(200);

        builder.Property(p => p.Model)
            .HasColumnName("model")
            .HasMaxLength(200);

        builder.Property(p => p.Sku)
            .HasColumnName("sku")
            .HasMaxLength(100);

        builder.Property(p => p.Unit)
            .HasColumnName("unit")
            .HasMaxLength(20)
            .HasDefaultValue("шт")
            .IsRequired();

        builder.Property(p => p.MinStock)
            .HasColumnName("min_stock")
            .HasDefaultValue(0)
            .IsRequired();

        builder.Property(p => p.IsArchived)
            .HasColumnName("is_archived")
            .HasDefaultValue(false)
            .IsRequired();

        builder.Property(p => p.Notes)
            .HasColumnName("notes");

        builder.Property(p => p.CreatedAt)
            .HasColumnName("created_at")
            .HasDefaultValueSql("datetime('now')")
            .IsRequired();

        builder.Property(p => p.UpdatedAt)
            .HasColumnName("updated_at");

        // Индексы
        builder.HasIndex(p => p.UnifiedName).IsUnique();
        builder.HasIndex(p => p.Sku).IsUnique();
        builder.HasIndex(p => p.Type);
        builder.HasIndex(p => p.IsArchived);

        // Связи
        builder.HasMany(p => p.Aliases)
            .WithOne(a => a.ProductGroup)
            .HasForeignKey(a => a.GroupId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(p => p.Inventory)
            .WithOne(i => i.ProductGroup)
            .HasForeignKey<Inventory>(i => i.GroupId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(p => p.Transactions)
            .WithOne(t => t.ProductGroup)
            .HasForeignKey(t => t.GroupId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

