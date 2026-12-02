using System.Collections.ObjectModel;
using Front.UniversalTables.Models;
using Front.UniversalTables.Services;
using VmModel = Common.Models.Vm.Vm;

namespace Front.Services;

internal sealed class CmdbTableDefaults : ITableDefaultsProvider
{
    private static readonly IReadOnlyDictionary<string, object?> NewServer = new Dictionary<string, object?>
    {
        [nameof(VmModel.On)] = true,
        [nameof(VmModel.TypeId)] = EnumVmType.Virtual.ToGuid()
    };

    public IReadOnlyDictionary<string, object?> Defaults(Type modelType, ChangeKind kind) =>
        modelType == typeof(VmModel) && kind == ChangeKind.Add
            ? NewServer
            : ReadOnlyDictionary<string, object?>.Empty;
}
