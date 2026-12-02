using Common.Models.Ticket;
using ServiceModel = Common.Models.Service.Service;
using DirectoryGroup = Common.Models.Group.Group;
using RoleModel = Common.Models.Role.Role;
using Common.Models.Role;
using Common.Models.Team;
using TeamModel = Common.Models.Team.Team;
using DirectoryUser = Common.Models.User.User;
using Common.Models.ItSystem;
using ItSystemModel = Common.Models.ItSystem.ItSystem;
using VmModel = Common.Models.Vm.Vm;
using IpModel = Common.Models.Ip.Ip;
using Common.Models.Rule;
using Common.Models.Ip;
using Common.Models.Backup;
using Common.Models.Vm;
using Common.Models.Shd;
using Common.Models.Handbook;
using Common.Models.Agreement;
using Common.Models.Hardware;
using Common.Models.Sys;
using Front.UniversalTables.Models;
using Front.UniversalTables.Services;
using Front.Models.Cmdb.Ip;
using Front.Models.Cmdb.ItSystem;
using Front.Models.Cmdb.Rule;

namespace Front.Services;

public class TableLayoutStore(BackService back, EventHubService events) : ITableLayoutStore
{
    private sealed record UserLayout(ColumnLayout[] Columns);
    private sealed record SavedColumn(int Order, int Width = 100, bool IsHidden = false);
    private sealed record LegacyColumn(string Field, int Width, int? CatalogIndex = null);

    // Исходные порядок и ширина WebModelTable на момент переноса. Новые общие настройки могут уже отличаться.
    private static readonly Dictionary<string, LegacyColumn[]> LegacyColumns = new(StringComparer.OrdinalIgnoreCase)
    {
        [RoleModel.OBJECT_TYPE] = [new("IsSystem", 90), new(nameof(RoleModel.Name), 300), new("RoleAccesses", 125),
            new(nameof(RoleModel.Description), 300), new("RoleServices", 125), new("RoleTeams", 115), new("RoleUsers", 220)],
        [RoleAccess.OBJECT_TYPE] = [new(nameof(RoleAccess.RoleId), 200)],
        [RoleUser.OBJECT_TYPE] = [new(nameof(RoleUser.RoleId), 170), new(nameof(RoleUser.UserId), 300)],
        [RoleService.OBJECT_TYPE] = [new(nameof(RoleService.RoleId), 170), new(nameof(RoleService.ServiceId), 300)],
        [RoleTeam.OBJECT_TYPE] = [new(nameof(RoleTeam.RoleId), 170), new(nameof(RoleTeam.TeamId), 300)],
        [TicketType.OBJECT_TYPE] = [new(nameof(TicketType.Name), 200), new(nameof(TicketType.Description), 300),
            new(nameof(TicketType.Type), 200), new(nameof(TicketType.Approvals), 300)],
        [TicketApproval.OBJECT_TYPE] = [new(nameof(TicketApproval.TypeId), 300), new(nameof(TicketApproval.Order), 80),
            new(nameof(TicketApproval.Always), 80), new(nameof(TicketApproval.RoleId), 300), new(nameof(TicketApproval.GroupKey), 150)],
        [FieldSetting.OBJECT_TYPE] = [new(nameof(FieldSetting.Type), 100), new(nameof(FieldSetting.Field), 100),
            new(nameof(FieldSetting.Description), 400), new(nameof(FieldSetting.Title), 200), new(nameof(FieldSetting.Order), 100),
            new(nameof(FieldSetting.Width), 100), new(nameof(FieldSetting.Visible), 100)],
        [TeamModel.OBJECT_TYPE] = [new(nameof(TeamModel.Name), 170), new(nameof(TeamModel.Description), 300), new(nameof(TeamModel.GroupId), 170),
            new(nameof(TeamModel.TeamUsers), 120), new(nameof(TeamModel.ItSystems), 120), new(nameof(TeamModel.Hardwares), 120), new(nameof(TeamModel.Agreements), 120)],
        [TeamUser.OBJECT_TYPE] = [new(nameof(TeamUser.TeamId), 170), new(nameof(TeamUser.UserId), 300)],
        [TeamGroup.OBJECT_TYPE] = [new(nameof(TeamGroup.Name), 170)],
        [DirectoryUser.OBJECT_TYPE] = [new(nameof(DirectoryUser.LastName), 150), new(nameof(DirectoryUser.FirstName), 150), new(nameof(DirectoryUser.MiddleName), 150),
            new(nameof(DirectoryUser.Login), 150), new(nameof(DirectoryUser.Mail), 150), new(nameof(DirectoryUser.Title), 300),
            new(nameof(DirectoryUser.DepartmentName), 300), new(nameof(DirectoryUser.Disable), 100), new(nameof(DirectoryUser.Deleted), 100)],
        [DirectoryGroup.OBJECT_TYPE] = [new(nameof(DirectoryGroup.Name), 350), new(nameof(DirectoryGroup.Description), 600), new(nameof(DirectoryGroup.Deleted), 100)],
        [ServiceModel.OBJECT_TYPE] = [new(nameof(ServiceModel.Name), 170), new(nameof(ServiceModel.Description), 300)],
        [VmOwner.OBJECT_TYPE] = [new(nameof(VmOwner.VmId), 310), new(nameof(VmOwner.UserId), 300)],
        [ItSystemModel.OBJECT_TYPE] = [
            new(nameof(ItSystemModel.Key), 120), new(nameof(ItSystemModel.Name), 370), new(nameof(ItSystemModel.ShortName), 200),
            new(nameof(ItSystemModel.Description), 240), new(nameof(ItSystemModel.Owners), 120), new(nameof(ItSystemModel.ExploitationPersons), 120),
            new(nameof(ItSystemModel.Administrators), 120), new(nameof(ItSystemModel.Architects), 120), new(nameof(ItSystemModel.Teams), 100),
            new(nameof(ItSystemModel.Vms), 120), new(nameof(ItSystemModel.Passport), 170), new(nameof(ItSystemModel.SmokeTest), 170),
            new(nameof(ItSystemModel.License), 170), new(nameof(ItSystemModel.RBP), 170), new(nameof(ItSystemModel.TargetStatus), 170),
            new(nameof(ItSystemModel.LifeCycle), 170), new(nameof(ItSystemModel.Team), 170), new(nameof(ItSystemModel.DevelopmentDirection), 170),
            new(nameof(ItSystemModel.ResourcePool), 170), new(nameof(ItSystemModel.TargetApplication), 170), new(nameof(ItSystemModel.CriticalityClass), 170),
            new(nameof(ItSystemModel.TechnologicalWindows), 170), new(nameof(ItSystemModel.BOS), 170), new(nameof(ItSystemModel.COD), 170),
            new(nameof(ItSystemModel.MarlinUrl), 170), new(nameof(ItSystemModel.Stack), 170), new(nameof(ItSystemModel.Certificate), 170),
            new(nameof(ItSystemModel.URL), 170), new(nameof(ItSystemModel.EndUsers), 170), new(nameof(ItSystemModel.Monitoring), 170),
            new(nameof(ItSystemModel.TypeService), 170)],
        [ItSystemOwner.OBJECT_TYPE] = [new(nameof(ItSystemOwner.ItSystemId), 310), new(nameof(ItSystemOwner.UserId), 300)],
        [ItSystemExploitationPerson.OBJECT_TYPE] = [new(nameof(ItSystemExploitationPerson.ItSystemId), 310), new(nameof(ItSystemExploitationPerson.UserId), 300)],
        [ItSystemArchitect.OBJECT_TYPE] = [new(nameof(ItSystemArchitect.ItSystemId), 310), new(nameof(ItSystemArchitect.UserId), 300)],
        [ItSystemAdministrator.OBJECT_TYPE] = [new(nameof(ItSystemAdministrator.ItSystemId), 310), new(nameof(ItSystemAdministrator.UserId), 300)],
        [ItSystemTeam.OBJECT_TYPE] = [new(nameof(ItSystemTeam.ItSystemId), 170), new(nameof(ItSystemTeam.TeamId), 300)],
        [SiteType.OBJECT_TYPE] = [new(nameof(SiteType.Name), 200), new(nameof(SiteType.Sites), 110)],
        [Site.OBJECT_TYPE] = [new(nameof(Site.Name), 150), new(nameof(Site.TypeId), 130), new(nameof(Site.Address), 450),
            new(nameof(Site.Description), 400), new(nameof(Site.Hardwares), 150)],
        [HardwareServer.OBJECT_TYPE] = HardwareProfileColumns([
            new(nameof(HardwareServer.CpuCores), 130), new(nameof(HardwareServer.RamMembers), 110), new(nameof(HardwareServer.SystemDisk), 130),
            new(nameof(HardwareServer.DataDisk), 130), new(nameof(HardwareServer.OsId), 120), new(nameof(HardwareServer.ClusterId), 150),
            new(nameof(HardwareServer.CpuTypeId), 290), new(nameof(HardwareServer.RamTypeId), 120), new(nameof(HardwareServer.Ips), 130)]),
        [HardwareBackup.OBJECT_TYPE] = HardwareProfileColumns([
            new(nameof(HardwareBackup.OsId), 130), new(nameof(HardwareBackup.CpuCores), 130), new(nameof(HardwareBackup.RamMembers), 130),
            new(nameof(HardwareBackup.SystemDisk), 130), new(nameof(HardwareBackup.DataDisk), 130), new(nameof(HardwareBackup.CpuTypeId), 130),
            new(nameof(HardwareBackup.RamTypeId), 130), new(nameof(HardwareBackup.DiskCount), 130), new(nameof(HardwareBackup.DiskCapacity), 130),
            new(nameof(HardwareBackup.RaidId), 130), new(nameof(HardwareBackup.Ips), 130)]),
        [HardwareOther.OBJECT_TYPE] = HardwareProfileColumns([
            new(nameof(HardwareOther.OsId), 130), new(nameof(HardwareOther.CpuCores), 130), new(nameof(HardwareOther.RamMembers), 130),
            new(nameof(HardwareOther.Disk), 130), new(nameof(HardwareOther.CpuTypeId), 130), new(nameof(HardwareOther.RamTypeId), 130),
            new(nameof(HardwareOther.Ips), 130)]),
        [HardwareShd.OBJECT_TYPE] = HardwareProfileColumns([
            new(nameof(HardwareShd.ManagerLink), 250), new(nameof(HardwareShd.RaidCapacity), 170), new(nameof(HardwareShd.AllowCapacity), 190),
            new(nameof(HardwareShd.DiskTypeId), 100), new(nameof(HardwareShd.DiskCount), 140), new(nameof(HardwareShd.RaidId), 100),
            new(nameof(HardwareShd.DiskSize), 130), new(nameof(HardwareShd.TierId), 70), new(nameof(HardwareShd.Luns), 110),
            new(nameof(HardwareShd.Ips), 130)]),
        [HardwareSan.OBJECT_TYPE] = HardwareProfileColumns([
            new(nameof(HardwareSan.PortCount), 200), new(nameof(HardwareSan.Ips), 130)]),
        [HardwareMain.OBJECT_TYPE] = [new(nameof(HardwareMain.Name), 160), new(nameof(HardwareMain.UsageTypeId), 140), new(nameof(HardwareMain.SiteId), 100),
            new(nameof(HardwareMain.Rack), 80), new(nameof(HardwareMain.RackUnit), 80), new(nameof(HardwareMain.RackDetail), 100),
            new(nameof(HardwareMain.Model.Type), 150), new(nameof(HardwareMain.Model.Vendor), 150), new(nameof(HardwareMain.ModelId), 150),
            new(nameof(HardwareMain.SerialNumber), 150), new(nameof(HardwareMain.InventoryNumber), 150), new(nameof(HardwareMain.StartUsageDate), 110),
            new(nameof(HardwareMain.PurchaseId), 150), new(nameof(HardwareMain.SupportId), 150), new(nameof(HardwareMain.SupportTypeId), 170),
            new(nameof(HardwareMain.EndSupportDate), 100), new(nameof(HardwareMain.Description), 300), new(nameof(HardwareMain.TeamId), 100)],
        [Usage.OBJECT_TYPE] = [new(nameof(Usage.Name), 150), new(nameof(Usage.Description), 350), new(nameof(Usage.Vms), 110)],
        [Agreement.OBJECT_TYPE] = [new(nameof(Agreement.Name), 200), new(nameof(Agreement.Active), 120), new(nameof(Agreement.TypeId), 200), new(nameof(Agreement.TeamId), 150), new(nameof(Agreement.ContragentId), 300), new(nameof(Agreement.PurchaseHardwares), 140), new(nameof(Agreement.SupportHardwares), 140)],
        [Contragent.OBJECT_TYPE] = [new(nameof(Contragent.Name), 220), new(nameof(Contragent.Description), 400), new(nameof(Contragent.Agreements), 120)],
        [AgreementType.OBJECT_TYPE] = [new(nameof(AgreementType.Name), 220), new(nameof(AgreementType.Description), 500), new(nameof(AgreementType.Agreements), 110)],
        [SupportType.OBJECT_TYPE] = [new(nameof(SupportType.Name), 240), new(nameof(SupportType.Description), 500), new(nameof(SupportType.Hardwares), 150)],
        [HardwareVendor.OBJECT_TYPE] = [new(nameof(HardwareVendor.Name), 170), new(nameof(HardwareVendor.Description), 300), new(nameof(HardwareVendor.Models), 110)],
        [HardwareType.OBJECT_TYPE] = [new(nameof(HardwareType.Id), 100), new(nameof(HardwareType.Name), 180), new(nameof(HardwareType.Description), 400), new(nameof(HardwareType.Models), 110)],
        [HardwareModel.OBJECT_TYPE] = [new(nameof(HardwareModel.Name), 310), new(nameof(HardwareModel.TypeId), 160), new(nameof(HardwareModel.VendorId), 110), new(nameof(HardwareModel.Hardwares), 140)],
        [HardwareUsageType.OBJECT_TYPE] = [new(nameof(HardwareUsageType.Name), 250), new(nameof(HardwareUsageType.Description), 400), new(nameof(HardwareUsageType.Hardwares), 140)],
        [ShdDiskType.OBJECT_TYPE] = [new(nameof(ShdDiskType.Name), 150), new(nameof(ShdDiskType.Description), 350), new(nameof(ShdDiskType.Shds), 110)],
        [ShdTier.OBJECT_TYPE] = [new(nameof(ShdTier.Name), 150), new(nameof(ShdTier.Description), 400), new(nameof(ShdTier.Shds), 110)],
        [ShdLun.OBJECT_TYPE] = [new(nameof(ShdLun.Name), 210), new(nameof(ShdLun.ShdId), 150), new(nameof(ShdLun.Capacity), 190),
            new(nameof(ShdLun.StorageDrs), 150), new(nameof(ShdLun.Policy), 170), new(nameof(ShdLun.Disks), 170), new(nameof(ShdLun.Clusters), 170)],
        [ShdLunCluster.OBJECT_TYPE] = [new(nameof(ShdLunCluster.LunId), 210), new(nameof(ShdLunCluster.ClusterId), 150)],
        [CpuType.OBJECT_TYPE] = [new(nameof(CpuType.Name), 300), new(nameof(CpuType.Frequency), 160), new(nameof(CpuType.Cores), 140),
            new(nameof(CpuType.Servers), 140), new(nameof(CpuType.Backups), 140), new(nameof(CpuType.Others), 140)],
        [RamType.OBJECT_TYPE] = [new(nameof(RamType.Name), 150), new(nameof(RamType.Servers), 110),
            new(nameof(RamType.Backups), 110), new(nameof(RamType.Others), 110)],
        [RaidType.OBJECT_TYPE] = [new(nameof(RaidType.Name), 180), new(nameof(RaidType.Description), 350),
            new(nameof(RaidType.Shds), 110), new(nameof(RaidType.Backups), 110)],
        [VmType.OBJECT_TYPE] = [new(nameof(VmType.Id), 100), new(nameof(VmType.Name), 120), new(nameof(VmType.Description), 400), new(nameof(VmType.Vms), 110)],
        [VmVirtualizationCluster.OBJECT_TYPE] = [new(nameof(VmVirtualizationCluster.Name), 220), new(nameof(VmVirtualizationCluster.Description), 330),
            new(nameof(HardwareMain.Site), 90), new(nameof(VmVirtualizationCluster.Servers), 110), new(nameof(VmVirtualizationCluster.Vms), 110), new(nameof(VmVirtualizationCluster.Luns), 110)],
        [VmFunction.OBJECT_TYPE] = [new(nameof(VmFunction.Name), 250), new(nameof(VmFunction.Description), 400), new(nameof(VmFunction.Vms), 110)],
        [BackupType.OBJECT_TYPE] = [new(nameof(BackupType.Name), 220), new(nameof(BackupType.Description), 330), new(nameof(BackupType.Vms), 110)],
        [BackupPolicy.OBJECT_TYPE] = [new(nameof(BackupPolicy.Name), 220), new(nameof(BackupPolicy.Type), 330), new(nameof(BackupPolicy.Vms), 110)],
        [Os.OBJECT_TYPE] = [new(nameof(Os.Name), 280), new(nameof(Os.Support), 110), new(nameof(Os.Type), 110),
            new(nameof(Os.Description), 270), new(nameof(Os.Servers), 110), new(nameof(Os.Vms), 110),
            new(nameof(Os.Backups), 110), new(nameof(Os.Others), 110)],
        [ClusterMethod.OBJECT_TYPE] = [new(nameof(ClusterMethod.Name), 280), new(nameof(ClusterMethod.Description), 280),
            new(nameof(ClusterMethod.Notes), 280), new(nameof(ClusterMethod.Clusters), 110)],
        [IpType.OBJECT_TYPE] = [new(nameof(IpType.Name), 170), new(nameof(IpType.Description), 200), new(nameof(IpType.Ips), 130)],
        [Subnet.OBJECT_TYPE] = [new(nameof(Subnet.Mask), 200), new(nameof(Subnet.Start), 200), new(nameof(Subnet.End), 200),
            new(nameof(Subnet.VrfId), 200), new(nameof(Subnet.Status), 200), new(nameof(Subnet.Description), 200),
            new(IpTableConfiguration.UsageColumn, 200), new(nameof(Subnet.NetObjects), 120)],
        [Vrf.OBJECT_TYPE] = [new(nameof(Vrf.Name), 170), new(nameof(Vrf.Description), 200), new(nameof(Vrf.Subnets), 200)],
        [RuleNetObject.OBJECT_TYPE] = [new(nameof(RuleNetObject.Name), 200), new(nameof(RuleNetObject.Description), 200),
            new(nameof(RuleNetObject.Subnets), 120), new(nameof(RuleNetObject.ServerNetSources), 170), new(nameof(RuleNetObject.ServerNetTargets), 150)],
        [RuleNetObjectSubnet.OBJECT_TYPE] = [new(nameof(RuleNetObjectSubnet.SubnetId), 200), new(nameof(RuleNetObjectSubnet.ObjectId), 200)],
        [RuleServerNet.OBJECT_TYPE] = [new(nameof(RuleServerNet.SourceId), 170), new(nameof(RuleServerNet.ObjectSourceId), 170),
            new(nameof(RuleServerNet.TargetId), 170), new(nameof(RuleServerNet.ObjectTargetId), 170), new(nameof(RuleServerNet.PortType), 135),
            new(nameof(RuleServerNet.StartPort), 140), new(nameof(RuleServerNet.EndPort), 140), new(nameof(RuleServerNet.Description), 400),
            new(nameof(RuleServerNet.AccessPermission), 140)],
        [RuleExternalNet.OBJECT_TYPE] = [new(nameof(RuleExternalNet.Name), 170), new(nameof(RuleExternalNet.Ips), 130),
            new(nameof(RuleExternalNet.PortType), 170), new(nameof(RuleExternalNet.StartPort), 170), new(nameof(RuleExternalNet.EndPort), 170),
            new(nameof(RuleExternalNet.IpId), 170), new(nameof(RuleExternalNet.Port), 170)],
        [RuleExternalIp.OBJECT_TYPE] = [new(nameof(RuleExternalIp.RuleId), 170), new(nameof(RuleExternalIp.Ip), 170), new(nameof(RuleExternalIp.EndIp), 170)],
        [RuleUserNet.OBJECT_TYPE] = [new(nameof(RuleUserNet.ItSystemId), 170), new(nameof(RuleUserNet.GroupId), 170)],
        [RuleUserNetAccess.OBJECT_TYPE] = [new(nameof(RuleUserNetAccess.IpId), 170), new(nameof(RuleUserNetAccess.UserNetId), 170)],
        [IpModel.OBJECT_TYPE] = [new(nameof(IpModel.Address), 170), new(nameof(IpModel.TypeId), 200),
            new(IpTableConfiguration.EquipmentColumn, 200), new(IpTableConfiguration.HostColumn, 200), new(IpTableConfiguration.SubnetColumn, 200),
            new(nameof(IpModel.ServerNetSources), 170), new(nameof(IpModel.ServerNetTargets), 150), new(nameof(IpModel.ExternalNets), 150)],
        [VmModel.OBJECT_TYPE] = [new(nameof(VmModel.Name), 130), new(nameof(VmModel.DnsName), 120, 16), new(nameof(VmModel.On), 80, 1),
            new(nameof(VmModel.UsageId), 150, 2), new(nameof(VmModel.Ips), 130, 18), new(nameof(VmModel.TypeId), 110, 3),
            new(nameof(VmModel.VirtualizationClusterId), 130, 4), new(nameof(VmModel.ServerId), 130, 5), new(nameof(HardwareServer.Hardware.Site), 90, 6),
            new(nameof(VmModel.ItSystemId), 180, 7), new(nameof(VmModel.OsId), 140, 8), new(nameof(VmModel.CpuCores), 100, 9),
            new(nameof(VmModel.RamMembers), 70, 10), new(nameof(VmModel.Disks), 120, 17), new(nameof(VmModel.CreateUtc), 150, 22),
            new(nameof(VmModel.UpdateUtc), 150, 23), new(nameof(VmModel.Reservation), 80, 11), new(nameof(VmModel.FunctionId), 80, 13),
            new(nameof(VmModel.BackupTypeId), 80, 14), new(nameof(VmModel.Description), 250, 12), new(nameof(VmModel.Aliases), 140, 19),
            new(nameof(VmModel.Softwares), 140, 20), new(nameof(VmModel.Admins), 140, 21), new(nameof(VmModel.ClusterId), 140, 15)],
        [Cluster.OBJECT_TYPE] = [new(nameof(Cluster.Name), 280), new(nameof(Cluster.MethodId), 280),
            new(nameof(Cluster.ItSystemId), 280), new(nameof(Cluster.Description), 280), new(nameof(Cluster.Aliases), 140, 5),
            new(nameof(Cluster.DnsNames), 140, 6), new(nameof(Cluster.Vms), 140, 7), new(nameof(Cluster.Ips), 130, 4)],
        [VmAlias.OBJECT_TYPE] = [new(nameof(VmAlias.Name), 130), new(nameof(VmAlias.VmId), 130), new(nameof(VmAlias.ClusterId), 130)],
        [VmSoftware.OBJECT_TYPE] = [new(nameof(VmSoftware.Name), 130), new(nameof(VmSoftware.VmId), 130)],
        [VmDisk.OBJECT_TYPE] = [new(nameof(VmDisk.VmId), 170), new(nameof(VmDisk.LunId), 200), new(nameof(VmDisk.Number), 125),
            new(nameof(VmDisk.Capacity), 100), new(nameof(VmDisk.Mount), 150), new(nameof(VmDisk.Limit), 90)],
        [VmAdmin.OBJECT_TYPE] = [new(nameof(VmAdmin.UserId), 130, 1), new(nameof(VmAdmin.Logins), 130, 2), new(nameof(VmAdmin.VmId), 130, 0)],
        [VmDnsName.OBJECT_TYPE] = [new(nameof(VmDnsName.Name), 280), new(nameof(VmDnsName.ClusterId), 280)]
    };

    private static LegacyColumn[] HardwareProfileColumns(LegacyColumn[] profile) =>
        [new(nameof(HardwareMain.Name), 160), new(nameof(HardwareMain.UsageTypeId), 140), new(nameof(HardwareMain.SiteId), 100),
         new(nameof(HardwareMain.Rack), 80), new(nameof(HardwareMain.RackUnit), 80), new(nameof(HardwareMain.RackDetail), 100),
         new(nameof(HardwareMain.Model.Type), 150), new(nameof(HardwareMain.Model.Vendor), 150), new(nameof(HardwareMain.ModelId), 150),
         .. profile, new(nameof(HardwareMain.TeamId), 100)];

    private static string? LegacyType(string settingsType)
    {
        const string prefix = "Catalog";
        if (!settingsType.StartsWith(prefix, StringComparison.Ordinal)) return null;
        var type = settingsType[prefix.Length..];
        return LegacyColumns.ContainsKey(type) ? type : null;
    }

    private static ColumnLayout[] ImportColumns(string type, string json)
    {
        var saved = json.JsonDeserialize(new Dictionary<string, SavedColumn?>());
        var defaults = LegacyColumns[type];
        var ordered = defaults.Select((column, index) => new { column.Field, column.Width, Index = index,
                CatalogIndex = column.CatalogIndex ?? index, Saved = saved.GetValueOrDefault(column.Field) })
            .OrderBy(c => c.Saved?.Order ?? c.Index + 1).ToArray();
        // Старая таблица нумеровала с единицы и при равенстве сохраняла порядок объявления.
        var reordered = ordered.Where((c, index) => c.Index != index).Any();
        List<ColumnLayout> overrides = [];
        for (var index = 0; index < ordered.Length; index++)
        {
            var column = ordered[index];
            if (column.Saved is not { } value) continue;
            var customOrder = reordered && (index != column.Index || index != column.CatalogIndex);
            var customWidth = value.Width > 0 && value.Width != column.Width;
            if (customOrder || customWidth || value.IsHidden)
                overrides.Add(new(column.Field, customOrder ? index : null, customWidth ? value.Width : null, value.IsHidden ? false : null));
        }
        return [.. overrides];
    }

    public event Action<TableLayoutKey?>? Invalidated
    {
        add => events.LayoutInvalidated += value;
        remove => events.LayoutInvalidated -= value;
    }

    // Первые раскладки зоны сохранены с ключом VRF.
    private static string StoredType(string type) => type is "CatalogVrf" or "PassportVrf" or "TicketVrf"
        ? type[..^3] + "VRF" : type;

    public Task ResetUserAsync(string type, Guid userId, CancellationToken ct) =>
        LegacyType(type) is null ? back.DeleteUserSetting(new { userId, type = StoredType(type) }.JsonSerialize(), ct)
            : SaveUserAsync(type, userId, [], ct);

    public async Task<LayoutSettings> LoadAsync(string type, Guid userId, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        type = StoredType(type);
        var userSetting = await back.GetUserSetting(userId, type, ct);
        if (string.IsNullOrEmpty(userSetting) && LegacyType(type) is { } legacy)
        {
            var saved = await back.GetUserSetting(userId, legacy, ct);
            var imported = ImportColumns(legacy, saved);
            // Даже пустая раскладка отмечает завершённый перенос. Back возвращает победившую запись.
            userSetting = await back.AddOrUpdateUserSetting(UserSetting(type, userId, imported), ct, onlyIfMissing: true);
        }
        ColumnLayout[] columns = userSetting?.TrimStart().StartsWith('[') == true
            ? [.. userSetting.JsonDeserialize(Array.Empty<ColumnLayout>()).Select(c => c with { Title = null, LegacySnapshot = true })]
            : userSetting.JsonDeserialize<UserLayout>()?.Columns ?? [];
        // Во вложенных таблицах имя оборудования раньше отображалось колонкой Id профиля.
        if (LegacyType(type) is HardwareServer.OBJECT_TYPE or HardwareBackup.OBJECT_TYPE or HardwareOther.OBJECT_TYPE or HardwareShd.OBJECT_TYPE &&
            !columns.Any(column => column.ColumnId == nameof(HardwareMain.Name)))
        {
            var index = Array.FindIndex(columns, column => column.ColumnId == nameof(HardwareMain.Id));
            if (index >= 0) columns[index] = columns[index] with { ColumnId = nameof(HardwareMain.Name) };
        }
        return new([], columns);
    }

    public Task SaveUserAsync(string type, Guid userId, IReadOnlyList<ColumnLayout> columns, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        return back.AddOrUpdateUserSetting(UserSetting(StoredType(type), userId, columns), ct);
    }

    private static string UserSetting(string type, Guid userId, IReadOnlyList<ColumnLayout> columns) =>
        new
        {
            userId, type,
            value = new UserLayout([.. columns.Select(c => c with { Title = null })]).JsonSerializeIgnore()
        }.JsonSerialize();
}
