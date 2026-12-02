namespace Back.Models.Meta;

public class MetaField
{
    public string Name { get; set; } = string.Empty;
    public string Access { get; set; } = string.Empty;
    public EnumLevelAccess AccessLevels { get; set; }
    public string AccessLevelsString { get; set; } = string.Empty;
    public EnumLevelAccess MyAccess { get; set; }
    public string MyAccessString { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string? Type { get; set; }
    public bool Nullable { get; set; }
    public bool Key { get; set; }
    public bool Index { get; set; }
    public int MinimumLength { get; set; }
    public int MaximumLength { get; set; }

    public long Min { get; set; }

    public long Max { get; set; }

    public bool Latin { get; set; }
    public bool NotEmpty { get; set; }
    public bool IpAddress { get; set; }
    public bool Subnet { get; set; }
    public bool IsUrl { get; set; }
}