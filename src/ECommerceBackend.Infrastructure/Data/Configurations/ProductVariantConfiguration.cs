using ECommerceBackend.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ECommerceBackend.Infrastructure.Data.Configurations;

public class ProductVariantConfiguration : IEntityTypeConfiguration<ProductVariant>
{
    public void Configure(EntityTypeBuilder<ProductVariant> builder)
    {
        builder.Property(pv => pv.Name).IsRequired().HasMaxLength(100);
        builder.Property(pv => pv.SKU).IsRequired().HasMaxLength(50);
        builder.Property(pv => pv.PriceAdjustment).HasColumnType("decimal(18,2)");
        builder.Property(pv => pv.Color).HasMaxLength(50);
        builder.Property(pv => pv.Size).HasMaxLength(50);

        builder.HasOne(pv => pv.Product)
            .WithMany(p => p.Variants)
            .HasForeignKey(pv => pv.ProductId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
