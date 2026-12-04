namespace Back.Models.Meta;

public class MetaObject
{
    public string DisplayName { get; set; } = string.Empty;
    public bool IsTemporal { get; set; }
    public string Access { get; set; } = string.Empty;
    public EnumLevelAccess AccessLevels { get; set; }
    public string AccessLevelsString { get; set; } = string.Empty;
    public EnumLevelAccess MyAccess { get; set; }
    public string MyAccessString { get; set; } = string.Empty;
    public MetaField[] Fields { get; set; } = [];
}
