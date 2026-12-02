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
using Front.UniversalTables.Models;
using Front.UniversalTables.Services;
using Common.Models.Ip;
using Common.Models.Backup;
using Common.Models.Vm;
using Common.Models.Shd;
using Common.Models.Handbook;
using Common.Models.Agreement;
using Common.Models.Hardware;
using Common.Interfaces;
using Common.Models.Sys;

namespace Front.Services;

public partial class WebDataService
{
    private readonly Dictionary<string, CatalogCache> _data = new(StringComparer.OrdinalIgnoreCase);

    private Dictionary<Type, CatalogCache> _dataByType = [];

    private CatalogRelations _relations = null!;

    internal IEnumerable<T> RelatedRows<T>(Type parent, string collection, Guid id) where T : class, Common.Interfaces.Models.IModel =>
        _relations.Children<T>(parent, collection, id);

    internal DirectoryGroup? RuleGroup(Guid id) => (DirectoryGroup?)_relations.Parent(typeof(DirectoryGroup), nameof(DirectoryGroup.RuleUserNets), id);

    private bool CanReadHardware(HardwareMain hardware, CurrentUserService user) =>
        user.IsAdmin() || hardware.Team?.TeamUsers.Any(member => member.UserId == user.UserId) == true;

    private bool CanReadProfile(IHardwareProfile profile, CurrentUserService user) =>
        profile.Hardware is { } hardware && CanReadHardware(hardware, user);

    internal bool IsServerAvailable(HardwareServer server, Guid? currentVmId, ITableDataSource? data = null)
    {
        if (server.Hardware?.Model?.TypeId != EnumHardwareType.ServerBlade.ToGuid()) return false;
        var occupants = RelatedRows<VmModel>(typeof(HardwareServer), nameof(HardwareServer.Vm), server.Id);
        if (data?.Context.Mode != TableMode.Ticket || !data.CanReadField(typeof(VmModel), nameof(VmModel.ServerId)))
            return occupants.All(vm => vm.Id == currentVmId);

        var snapshot = data.Rows(typeof(VmModel)).Cast<VmModel>();
        bool Assigned(VmModel vm) => vm.Id != currentVmId && vm.ServerId == server.Id &&
            !data.GetRowState(new(VmModel.OBJECT_TYPE, vm.Id)).IsDeleted;
        if (snapshot.Any(Assigned)) return false;
        foreach (var owner in occupants.Where(vm => vm.Id != currentVmId))
        {
            var key = new TableKey(VmModel.OBJECT_TYPE, owner.Id);
            if (data.GetOriginalRow(key) is not VmModel original || original.ServerId != server.Id) return false;
        }
        return true;
    }

    internal CatalogCache GetCache(Type type) => _dataByType[type];

    private void InitializationData()
    {
        var i = 0;
        RegisterCommon<DirectoryUser>(disabledExport: true);
        RegisterCommon<DirectoryGroup>(disabledExport: true);
        RegisterCommon<ServiceModel>(disabledExport: true);
        RegisterCommon<TeamGroup>(disabledExport: true);
        RegisterCommon<TeamModel>(disabledExport: true);
        RegisterCommon<TeamUser>(disabledExport: true);

        RegisterCommon<RoleModel>(disabledExport: true);
        RegisterCommon<RoleAccess>(disabledExport: true);
        RegisterCommon<RoleUser>(disabledExport: true);
        RegisterCommon<RoleService>(disabledExport: true);
        RegisterCommon<RoleTeam>(disabledExport: true);

        RegisterCommon<CpuType>();
        RegisterCommon<Os>();
        RegisterCommon<RaidType>();
        RegisterCommon<RamType>();
        RegisterCommon<SiteType>();
        RegisterCommon<Site>();
        RegisterCommon<Usage>();
        RegisterCommon<ClusterMethod>();
        RegisterCommon<ShdDiskType>();
        RegisterCommon<ShdTier>();
        RegisterCommon<VmType>(disabledExport: true);
        RegisterCommon<VmFunction>();
        RegisterCommon<HardwareUsageType>();
        RegisterCommon<HardwareVendor>();
        RegisterCommon<HardwareType>(disabledExport: true);
        RegisterCommon<HardwareModel>();
        RegisterCommon<SupportType>();
        RegisterCommon<AgreementType>();
        RegisterCommon<Contragent>();
        RegisterCommon<Agreement>(canReadRow: (agreement, user) => user.IsAdmin() ||
            agreement.Team?.TeamUsers.Any(member => member.UserId == user.UserId) == true);
        RegisterCommon<HardwareMain>(canReadRow: CanReadHardware, historyTypes: [HardwareMain.OBJECT_TYPE,
            HardwareServer.OBJECT_TYPE, HardwareShd.OBJECT_TYPE, HardwareSan.OBJECT_TYPE, HardwareBackup.OBJECT_TYPE, HardwareOther.OBJECT_TYPE]);
        RegisterCommon<HardwareSan>(canReadRow: CanReadProfile);
        RegisterCommon<HardwareBackup>(canReadRow: CanReadProfile);
        RegisterCommon<BackupType>();
        RegisterCommon<BackupPolicy>();
        RegisterCommon<VmVirtualizationCluster>();
        RegisterCommon<HardwareServer>(canReadRow: CanReadProfile);
        RegisterCommon<HardwareShd>(canReadRow: CanReadProfile);
        RegisterCommon<HardwareOther>(canReadRow: CanReadProfile);
        RegisterCommon<ShdLun>();
        RegisterCommon<ShdLunCluster>();
        RegisterCommon<ItSystemModel>(disabledExport: true); // из jira
        RegisterCommon<ItSystemTeam>();
        RegisterCommon<ItSystemOwner>(disabledExport: true); // из jira
        RegisterCommon<ItSystemExploitationPerson>(disabledExport: true); // из jira
        RegisterCommon<ItSystemAdministrator>(disabledExport: true); // из jira
        RegisterCommon<ItSystemArchitect>(disabledExport: true); // из jira
        RegisterCommon<RuleUserNet>();
        RegisterCommon<Cluster>();
        RegisterCommon<VmDnsName>();
        RegisterCommon<VmModel>();
        RegisterCommon<VmOwner>(disabledExport: true);
        RegisterCommon<VmDisk>();
        RegisterCommon<VmAdmin>();
        RegisterCommon<VmAlias>();
        RegisterCommon<VmSoftware>();
        RegisterCommon<RuleUserNetAccess>();

        RegisterCommon<Vrf>(disabledExport: true); // из netBox
        RegisterCommon<Subnet>(disabledExport: true); // из netBox
        RegisterCommon<RuleNetObject>();
        RegisterCommon<RuleNetObjectSubnet>();
        RegisterCommon<IpType>();
        RegisterCommon<IpModel>(disabledExport: true, canReadRow: (ip, _) => ip.TicketId is null); // из netBox
        RegisterCommon<RuleServerNet>();
        RegisterCommon<RuleExternalNet>();
        RegisterCommon<RuleExternalIp>();

        RegisterCommon<TicketType>(disabledExport: true);
        RegisterCommon<TicketApproval>(disabledExport: true);
        RegisterCommon<FieldSetting>(disabledExport: true);
        _dataByType = _data.Values.ToDictionary(cache => cache.Type);
        _relations = new CatalogRelations(_data);

        void RegisterCommon<T>(bool disabledExport = false, Func<T, CurrentUserService, bool>? canReadRow = null, string[]? historyTypes = null) where T : class, Common.Interfaces.Models.IModel, new()
        {
            var cache = new CommonModelCache<T>(this, ++i, disabledExport, canReadRow, historyTypes);
            _data.Add(cache.Name, cache);
        }
    }

    internal IReadOnlyList<DirectoryUser> Users => ((CatalogCache<DirectoryUser>)GetCache(typeof(DirectoryUser))).Rows;
    internal IReadOnlyList<TeamModel> Teams => ((CatalogCache<TeamModel>)GetCache(typeof(TeamModel))).Rows;

    internal IReadOnlyList<RoleModel> Roles => ((CatalogCache<RoleModel>)GetCache(typeof(RoleModel))).Rows;

    internal IReadOnlyList<IpModel> Ips => (IReadOnlyList<IpModel>)GetCache(typeof(IpModel)).Rows;
    internal IReadOnlyList<Subnet> IpSubnets => (IReadOnlyList<Subnet>)GetCache(typeof(Subnet)).Rows;
    internal IReadOnlyList<Vrf> IpVrfs => (IReadOnlyList<Vrf>)GetCache(typeof(Vrf)).Rows;
    public IReadOnlyList<FieldSetting> FieldSettings => _dataByType.TryGetValue(typeof(FieldSetting), out var cache)
        ? ((CatalogCache<FieldSetting>)cache).Rows : [];
}
