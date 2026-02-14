using ECommerceBackend.Domain.Common;

namespace ECommerceBackend.Domain.Entities;

public class Banner : AuditableEntity
{
    public string Title { get; set; } = string.Empty;
    public string? Subtitle { get; set; }
    public string ImageUrl { get; set; } = string.Empty;
    public string? LinkUrl { get; set; }
    public int DisplayOrder { get; set; }
    public bool IsActive { get; set; } = true;
    public string Position { get; set; } = "hero";
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
}
