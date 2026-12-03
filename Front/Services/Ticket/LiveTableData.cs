using DirectoryGroup = Common.Models.Group.Group;
using DirectoryUser = Common.Models.User.User;
using ItSystemModel = Common.Models.ItSystem.ItSystem;
using VmModel = Common.Models.Vm.Vm;
using IpModel = Common.Models.Ip.Ip;
using Common.Models.Rule;
using Common.Interfaces.Models;
using Common.Models.Ip;
using Common.Models.Shd;
using Common.Models.Hardware;
using Common.Models.Backup;
using Common.Models.Vm;
using Common.Models.Handbook;
using Front.Models.Cmdb.Ip;
using Front.Models.Cmdb.ItSystem;
using Front.Models.Cmdb.Rule;
using Front.UniversalTables.Models;
using Front.UniversalTables.Services;

namespace Front.Services.Ticket;

public static class LiveTableData
{
    private static readonly HashSet<Type> CatalogReferences =
    [
        typeof(Common.Models.Team.Team), typeof(Usage), typeof(VmType), typeof(VmVirtualizationCluster), typeof(HardwareServer), typeof(Os),
        typeof(VmFunction), typeof(BackupType), typeof(ShdLun), typeof(ClusterMethod), typeof(IpType), typeof(RuleNetObject)
    ];

    internal static bool IsCatalogReference(Type type) => CatalogReferences.Contains(type);

    internal static bool IsExternalReference(Type type) => type == typeof(IpModel) || type == typeof(DirectoryUser) ||
        type == typeof(DirectoryGroup) || IsCatalogReference(type);

    internal static IReadOnlyList<IModel> CatalogRows(Type type, WebDataService cache, CurrentUserService user)
    {
        var setting = cache.GetCache(type);
        return [.. setting.Rows.Where(row => setting.CanReadRow(row, user))];
    }

    public static CompositeTableDataSource Create(WebDataService webData, CurrentUserService currentUser, Guid systemId, TableModelRegistry registry)
    {
        ItSystemModel? SystemRow() => (ItSystemModel?)webData.FindCatalogRow(typeof(ItSystemModel), systemId);
        static IEnumerable<IpModel> CurrentIps(ItSystemModel itSystem) => itSystem.Vms.SelectMany(vm => vm.Ips).Concat(itSystem.Clusters.SelectMany(cluster => cluster.Ips))
            .Where(ip => ip.TicketId is null);
        static IEnumerable<RuleServerNet> ServerRules(ItSystemModel itSystem) => CurrentIps(itSystem)
            .SelectMany(ip => ip.ServerNetSources.Concat(ip.ServerNetTargets)).DistinctBy(rule => rule.Id);
        static IEnumerable<RuleExternalNet> ExternalRules(ItSystemModel itSystem) => CurrentIps(itSystem).SelectMany(ip => ip.ExternalNets);

        bool CanReadCollectionField(Type type, string field)
        {
            var model = webData.Meta.MetaData.GetValueOrDefault(webData.GetCache(type).Name);
            return currentUser.IsAccess(model?.Fields.FirstOrDefault(f => f.Name == field), EnumLevelAccess.Read);
        }
        IReadOnlyList<object> ReadRows(Type type)
        {
            if (type == typeof(DirectoryUser) || type == typeof(DirectoryGroup) || IsCatalogReference(type)) return CatalogRows(type, webData, currentUser);
            if (SystemRow() is not { } itSystem) return [];
            if (type == typeof(ItSystemModel)) return [itSystem];
            if (type == typeof(VmModel)) return [.. itSystem.Vms];
            if (type == typeof(Cluster)) return [.. itSystem.Clusters];
            if (type == typeof(VmDisk)) return [.. itSystem.Vms.SelectMany(vm => vm.Disks)];
            if (type == typeof(VmAdmin)) return [.. itSystem.Vms.SelectMany(vm => vm.Admins)];
            if (type == typeof(VmSoftware)) return [.. itSystem.Vms.SelectMany(vm => vm.Softwares)];
            if (type == typeof(VmDnsName)) return [.. itSystem.Clusters.SelectMany(cluster => cluster.DnsNames)];
            if (type == typeof(VmAlias)) return [.. itSystem.Vms.SelectMany(vm => vm.Aliases), .. itSystem.Clusters.SelectMany(cluster => cluster.Aliases)];
            if (type == typeof(IpModel)) return [.. CurrentIps(itSystem)];
            if (type == typeof(RuleServerNet)) return [.. ServerRules(itSystem)];
            if (type == typeof(RuleExternalNet)) return [.. ExternalRules(itSystem)];
            if (type == typeof(RuleExternalIp)) return [.. ExternalRules(itSystem).SelectMany(rule => rule.Ips)];
            if (type == typeof(RuleUserNet)) return [.. itSystem.RuleUserNets];
            if (type == typeof(RuleUserNetAccess)) return [.. itSystem.RuleUserNets.SelectMany(rule => rule.UserNetAccesses)];
            return [];
        }
        IReadOnlyList<object> ReferenceRows(Type type)
        {
            if (type != typeof(IpModel)) return ReadRows(type);
            if (SystemRow() is not { } itSystem) return [];
            var rules = ServerRules(itSystem).ToList();
            var ips = CurrentIps(itSystem);
            if (CanReadCollectionField(typeof(RuleServerNet), nameof(RuleServerNet.SourceId)))
                ips = ips.Concat(rules.Select(rule => rule.Source).OfType<IpModel>());
            if (CanReadCollectionField(typeof(RuleServerNet), nameof(RuleServerNet.TargetId)))
                ips = ips.Concat(rules.Select(rule => rule.Target).OfType<IpModel>());
            return [.. ips.Where(ip => ip.TicketId is null).DistinctBy(ip => ip.Id)];
        }
        return new(new(TableMode.Live, currentUser.UserId), registry, ReadRows,
            session: _ => [], tracked: _ => false, deleted: _ => new HashSet<Guid>(), state: _ => new(false, false),
            difference: _ => CellDifference.None, canEdit: _ => false)
        {
            ReferenceRows = ReferenceRows,
            CachedReference = row => webData.PassportReference(row, currentUser),
            CollectionFieldAccess = CanReadCollectionField,
            CollectionItemAccess = item => webData.GetData().TryGetValue(item.GetObjectType(), out var setting) && setting.CanReadRow(item, currentUser)
        };
    }
}
