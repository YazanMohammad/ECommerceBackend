using ECommerceBackend.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ECommerceBackend.Infrastructure.Data.Configurations;

public class BannerConfiguration : IEntityTypeConfiguration<Banner>
{
    public void Configure(EntityTypeBuilder<Banner> builder)
    {
        builder.Property(b => b.Title).IsRequired().HasMaxLength(200);
        builder.Property(b => b.Subtitle).HasMaxLength(500);
        builder.Property(b => b.ImageUrl).IsRequired().HasMaxLength(500);
        builder.Property(b => b.LinkUrl).HasMaxLength(500);
        builder.Property(b => b.Position).IsRequired().HasMaxLength(50);
    }
}
