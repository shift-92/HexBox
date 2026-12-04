namespace Front.Services;

public class MetaDataService(IServiceProvider provider)
{
    private Dictionary<string, Meta> _metaData = new(StringComparer.OrdinalIgnoreCase);

    public Dictionary<string, Meta> MetaData
    {
        get => _metaData;
        set => _metaData = new Dictionary<string, Meta>(value, StringComparer.OrdinalIgnoreCase);
    }

    public Dictionary<string, string> AccessNames { get; set; } = [];

    public async Task Start(CancellationToken ct)
    {
        using var scope = provider.CreateScope();
        var back = scope.ServiceProvider.GetRequiredService<BackService>();
        MetaData = (await back.Meta(ct)).JsonDeserialize(new Dictionary<string, Meta>());
        foreach (var meta in MetaData.Values)
        {
            AccessNames.Add(meta.Access, meta.DisplayName);
            foreach (var field in meta.Fields) if (!string.IsNullOrEmpty(field.Access) && !AccessNames.ContainsKey(field.Access)) AccessNames.Add(field.Access, string.Format("{0}: {1}", meta.DisplayName, field.DisplayName));
        }
    }

    public class Meta
    {
        public string DisplayName { get; set; } = string.Empty;

        public bool IsTemporal { get; set; }

        public string Access { get; set; } = string.Empty;

        public EnumLevelAccess AccessLevels { get; set; }

        public MetaField[] Fields { get; set; } = [];
    }

    public class MetaField
    {
        public string Name { get; set; } = string.Empty;

        public string Access { get; set; } = string.Empty;

        public EnumLevelAccess AccessLevels { get; set; }

        public string DisplayName { get; set; } = string.Empty;

        public string? Type { get; set; }

        public bool Nullable { get; set; }

        public bool Key { get; set; }

        public bool Index { get; set; }

        public int MinimumLength { get; set; }

        private int? _maximumLength;
        public bool HasLengthConstraint => _maximumLength.HasValue;
        public int MaximumLength { get => _maximumLength.GetValueOrDefault(); set => _maximumLength = value; }

        private long? _minimum;
        public bool HasRangeConstraint => _minimum.HasValue;
        public long Min { get => _minimum.GetValueOrDefault(); set => _minimum = value; }

        public long Max { get; set; }

        public bool Latin { get; set; }

        public bool NotEmpty { get; set; }

        public bool IpAddress { get; set; }

        public bool Subnet { get; set; }

        public bool IsUrl { get; set; }
    }
}
