using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using CRM.Domain.Models;

namespace CRM.Data.Configurations;

public class BomLinkConfiguration : IEntityTypeConfiguration<BomLink>
{
    public void Configure(EntityTypeBuilder<BomLink> builder)
    {
        builder.ToTable("bom_links");

        builder.HasKey(b => b.Id);
        builder.Property(b => b.Id).HasColumnName("id");

        builder.Property(b => b.RadioGroupId)
            .HasColumnName("radio_group_id")
            .IsRequired();

        builder.Property(b => b.AccessoryGroupId)
            .HasColumnName("accessory_group_id")
            .IsRequired();

        builder.Property(b => b.QuantityPerKit)
            .HasColumnName("quantity_per_kit")
            .HasDefaultValue(1)
            .IsRequired();

        builder.Property(b => b.Required)
            .HasColumnName("required")
            .HasDefaultValue(true)
            .IsRequired();

        // Уникальная пара Radio + Accessory
        builder.HasIndex(b => new { b.RadioGroupId, b.AccessoryGroupId }).IsUnique();

        // Связи
        builder.HasOne(b => b.Radio)
            .WithMany(p => p.BomLinks)
            .HasForeignKey(b => b.RadioGroupId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(b => b.Accessory)
            .WithMany()
            .HasForeignKey(b => b.AccessoryGroupId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

