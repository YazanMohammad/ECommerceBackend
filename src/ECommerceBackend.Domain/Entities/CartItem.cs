using ECommerceBackend.Domain.Common;

namespace ECommerceBackend.Domain.Entities;

public class CartItem : BaseEntity
{
    public int Quantity { get; set; }

    public int CartId { get; set; }
    public Cart Cart { get; set; } = null!;
    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;
    public int? ProductVariantId { get; set; }
    public ProductVariant? ProductVariant { get; set; }
}
