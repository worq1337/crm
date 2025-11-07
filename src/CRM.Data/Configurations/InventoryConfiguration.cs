using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using CRM.Domain.Models;

namespace CRM.Data.Configurations;

public class InventoryConfiguration : IEntityTypeConfiguration<Inventory>
{
    public void Configure(EntityTypeBuilder<Inventory> builder)
    {
        builder.ToTable("inventory");

        builder.HasKey(i => i.GroupId);
        builder.Property(i => i.GroupId).HasColumnName("group_id");

        builder.Property(i => i.OnHand)
            .HasColumnName("on_hand")
            .HasDefaultValue(0)
            .IsRequired();

        builder.Property(i => i.Reserved)
            .HasColumnName("reserved")
            .HasDefaultValue(0)
            .IsRequired();

        // Available - вычисляемое поле, не хранится в БД
        builder.Ignore(i => i.Available);

        // Check constraints через raw SQL в миграции
        // CHECK (on_hand >= 0)
        // CHECK (reserved >= 0)
    }
}

