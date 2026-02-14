using ECommerceBackend.Domain.Common;

namespace ECommerceBackend.Domain.Entities;

public class SiteSetting : BaseEntity
{
    public string Key { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    public string? DisplayName { get; set; }
    public string? Description { get; set; }
    public string Group { get; set; } = string.Empty;
    public string ValueType { get; set; } = "string";
    public bool IsPublic { get; set; }
}
