using ECommerceBackend.Domain.Common;

namespace ECommerceBackend.Domain.Entities;

public class ProductVariant : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string SKU { get; set; } = string.Empty;
    public decimal? PriceAdjustment { get; set; }
    public int StockQuantity { get; set; }
    public string? Color { get; set; }
    public string? Size { get; set; }
    public bool IsActive { get; set; } = true;

    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;
}
