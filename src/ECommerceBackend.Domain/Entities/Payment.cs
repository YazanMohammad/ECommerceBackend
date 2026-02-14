using ECommerceBackend.Domain.Common;
using ECommerceBackend.Domain.Enums;

namespace ECommerceBackend.Domain.Entities;

public class Payment : BaseEntity
{
    public PaymentMethod Method { get; set; }
    public PaymentStatus Status { get; set; } = PaymentStatus.Pending;
    public decimal Amount { get; set; }
    public string? TransactionId { get; set; }
    public string? ProviderResponse { get; set; }

    public int OrderId { get; set; }
    public Order Order { get; set; } = null!;
}
