namespace ECommerceBackend.Application.DTOs.Settings;

public class SiteSettingDto
{
    public int Id { get; set; }
    public string Key { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    public string? DisplayName { get; set; }
    public string? Description { get; set; }
    public string Group { get; set; } = string.Empty;
    public string ValueType { get; set; } = "string";
    public bool IsPublic { get; set; }
}

public class UpdateSettingDto
{
    public string Key { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
}

public class UpdateSettingsBatchDto
{
    public List<UpdateSettingDto> Settings { get; set; } = new();
}
