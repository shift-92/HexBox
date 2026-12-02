using VmModel = Common.Models.Vm.Vm;
using Common.Models.Vm;
using Common.Models.Hardware;
using Common.Models.Handbook;
using Front.UniversalTables.Services;
using Front.UniversalTables.Configuration;
using static Front.UniversalTables.Configuration.ColumnReadRequirement;

namespace Front.Models.Cmdb.Hardware;

internal sealed class HardwareSiteAccess(ITableDataSource data)
{
    internal const string AccessNote = "Чтобы увидеть название площадки, пользователь должен входить в команду оборудования выбранного сервера или иметь роль администратора.";
    private static readonly ColumnReadRequirement[] ServerFields =
    [
        CollectionField(typeof(HardwareServer), nameof(HardwareServer.Id)),
        CollectionField(typeof(HardwareMain), nameof(HardwareMain.SiteId)),
        CollectionField(typeof(Site), nameof(Site.Name))
    ];
    internal static readonly ColumnReadPath ClusterPath = new(null,
        [.. ServerFields, Model(typeof(VmVirtualizationCluster)), CollectionField(typeof(HardwareServer), nameof(HardwareServer.ClusterId))]);
    private static readonly ColumnReadPath DirectServer = new("Через сервер ВМ",
        [CollectionField(typeof(VmModel), nameof(VmModel.ServerId)), .. ServerFields]);
    private static readonly ColumnReadRequirement VmCluster = CollectionField(typeof(VmModel), nameof(VmModel.VirtualizationClusterId));
    internal static readonly ColumnReadPath[] VmPaths =
        [DirectServer, new("Через первый сервер кластера виртуализации", [VmCluster, .. ClusterPath.Requirements])];

    private Site? ServerSite(HardwareServer? server) =>
        server?.Hardware?.Site is { } site && data.CanReadCollectionItem(server) && data.CanReadCollectionItem(server.Hardware) && data.CanReadCollectionItem(site) ? site : null;

    internal Site? Read(VmVirtualizationCluster cluster) =>
        ClusterPath.Allows(data) && data.CanReadCollectionItem(cluster) ? ServerSite(cluster.Servers.FirstOrDefault()) : null;

    internal Site? Read(VmModel vm)
    {
        if (!data.CanReadCollectionItem(vm)) return null;
        if (vm.ServerId.HasValue)
            return DirectServer.Allows(data) ? ServerSite(vm.Server) : null;
        return vm.VirtualizationCluster is { } cluster && VmCluster.Allows(data)
            ? Read(cluster) : null;
    }
}
