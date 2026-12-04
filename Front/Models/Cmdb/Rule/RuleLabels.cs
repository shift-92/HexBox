using Common.Interfaces.Models;
using Common.Models.Rule;

namespace Front.Models.Cmdb.Rule;

internal static class RuleLabels
{
    internal static string? For(IModel row, Func<IModel, string, bool> read, Func<Type, Guid, IModel?> find)
    {
        var label = new NetworkDescriptions(read, find).TryFormat(row, shortLabel: true);
        return label == string.Empty ? row.Id.ToString() : label;
    }
}
