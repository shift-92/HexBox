namespace Common.Models;

public partial class Data
{
    public const string DOT = ".";

    public const string SYSTEM = "0" + DOT;

    public const string MODEL = SYSTEM + "1" + DOT;

    public const string HARDWARE = "Hardware", HARDWARE_NAME = "Оборудование", HARDWARE_ACCESS = MODEL + "1" + DOT;
    public const string HARDWARE_MODEL = "HardwareModel", HARDWARE_MODEL_NAME = "Модель оборудования", HARDWARE_MODEL_ACCESS = MODEL + "2" + DOT;
    public const string HARDWARE_TYPE = "HardwareType", HARDWARE_TYPE_NAME = "Тип оборудования", HARDWARE_TYPE_ACCESS = MODEL + "3" + DOT;
    public const string USAGE_TYPE = "UsageType", USAGE_TYPE_NAME = "Режим эксплуатации", USAGE_TYPE_ACCESS = MODEL + "4" + DOT;
    public const string VENDOR = "Vendor", VENDOR_NAME = "Вендор", VENDOR_ACCESS = MODEL + "5" + DOT;
    public const string AGREEMENT = "Agreement", AGREEMENT_NAME = "Договор", AGREEMENT_ACCESS = MODEL + "6" + DOT;
    public const string CONTRAGENT = "Contragent", CONTRAGENT_NAME = "Контрагент", CONTRAGENT_ACCESS = MODEL + "7" + DOT;
    public const string SUPPORT_TYPE = "SupportType", SUPPORT_TYPE_NAME = "Тип поддержки", SUPPORT_TYPE_ACCESS = MODEL + "8" + DOT;
    public const string AGREEMENT_TYPE = "AgreementType", AGREEMENT_TYPE_NAME = "Тип договора", AGREEMENT_TYPE_ACCESS = MODEL + "9" + DOT;
    public const string BACKUP_TYPE = "BackupType", BACKUP_TYPE_NAME = "Тип бэкапа", BACKUP_TYPE_ACCESS = MODEL + "11" + DOT;
    public const string CPU_TYPE = "CpuType", CPU_TYPE_NAME = "Тип CPU", CPU_TYPE_ACCESS = MODEL + "12" + DOT;
    public const string OS = "Os", OS_NAME = "Операционная система", OS_ACCESS = MODEL + "13" + DOT;
    public const string RAID_TYPE = "RaidType", RAID_TYPE_NAME = "Тип RAID", RAID_TYPE_ACCESS = MODEL + "14" + DOT;
    public const string RAM_TYPE = "RamType", RAM_TYPE_NAME = "Тип RAM", RAM_TYPE_ACCESS = MODEL + "15" + DOT;
    public const string SITE = "Site", SITE_NAME = "Площадка", SITE_ACCESS = MODEL + "16" + DOT;
    public const string SITE_TYPE = "SiteType", SITE_TYPE_NAME = "Тип площадки", SITE_TYPE_ACCESS = MODEL + "17" + DOT;
    public const string USAGE = "Usage", USAGE_NAME = "Тип эксплуатации", USAGE_ACCESS = MODEL + "18" + DOT;
    public const string IT_SYSTEM = "ItSystem", IT_SYSTEM_NAME = "ИТ система", IT_SYSTEM_ACCESS = MODEL + "19" + DOT;
    public const string TEAM = "Team", TEAM_NAME = "Команда", TEAM_ACCESS = MODEL + "20" + DOT;
    public const string DISK_TYPE = "DiskType", DISK_TYPE_NAME = "Тип диска", DISK_TYPE_ACCESS = MODEL + "21" + DOT;
    public const string LUN = "Lun", LUN_NAME = "Лун", LUN_ACCESS = MODEL + "22" + DOT;
    public const string TIER = "Tier", TIER_NAME = "Тир", TIER_ACCESS = MODEL + "23" + DOT;
    public const string VM = "Vm", VM_NAME = "Сервер", VM_ACCESS = MODEL + "24" + DOT;
    public const string VM_DISK = "VmDisk", VM_DISK_NAME = "Виртуальный диск", VM_DISK_ACCESS = MODEL + "25" + DOT;
    public const string VM_FUNCTION = "VmFunction", VM_FUNCTION_NAME = "Тип функционала сервера", VM_FUNCTION_ACCESS = MODEL + "26" + DOT;
    public const string SERVER = "Server", SERVER_NAME = "Серверное оборудование", SERVER_ACCESS = MODEL + "27" + DOT;
    public const string SHD = "Shd", SHD_NAME = "СХД", SHD_ACCESS = MODEL + "28" + DOT;
    public const string SAN = "San", SAN_NAME = "Сетевое оборудование", SAN_ACCESS = MODEL + "29" + DOT;
    public const string BACKUP = "Backup", BACKUP_NAME = "Сервер бэкапов", BACKUP_ACCESS = MODEL + "30" + DOT;
    public const string VIRTUALIZATION_CLUSTER = "VirtualizationCluster", VIRTUALIZATION_CLUSTER_NAME = "Кластер виртуализации", VIRTUALIZATION_CLUSTER_ACCESS = MODEL + "31" + DOT;
    public const string VM_TYPE = "VmType", VM_TYPE_NAME = "Тип сервера", VM_TYPE_ACCESS = MODEL + "32" + DOT;
    public const string TEAM_USER = "TeamUser", TEAM_USER_NAME = "Пользователь команды", TEAM_USER_ACCESS = MODEL + "33" + DOT;
    public const string IT_SYSTEM_OWNER = "ItSystemOwner", IT_SYSTEM_OWNER_NAME = "Владелец ИТ системы", IT_SYSTEM_OWNER_ACCESS = MODEL + "34" + DOT;
    public const string IT_SYSTEM_EXPLOITATION_PERSON = "ItSystemExploitationPerson", IT_SYSTEM_EXPLOITATION_PERSON_NAME = "Ответственный за ИТ систему", IT_SYSTEM_EXPLOITATION_PERSON_ACCESS = MODEL + "35" + DOT;
    public const string VRF = "Vrf", VRF_NAME = "Зона безопасности", VRF_ACCESS = MODEL + "37" + DOT;
    public const string SUBNET = "Subnet", SUBNET_NAME = "Подсеть", SUBNET_ACCESS = MODEL + "38" + DOT;
    public const string IT_SYSTEM_TEAM = "ItSystemTeam", IT_SYSTEM_TEAM_NAME = "Команда ИС", IT_SYSTEM_TEAM_ACCESS = MODEL + "39" + DOT;
    public const string IP = "Ip", IP_NAME = "IP адрес", IP_ACCESS = MODEL + "40" + DOT;
    public const string IP_TYPE = "IpType", IP_TYPE_NAME = "Тип IP адреса", IP_TYPE_ACCESS = MODEL + "41" + DOT;
    public const string HARDWARE_OTHER = "HardwareOther", HARDWARE_OTHER_NAME = "Другое оборудование", HARDWARE_OTHER_ACCESS = MODEL + "42" + DOT;
    public const string NET_OBJECT = "NetObject", NET_OBJECT_NAME = "Сетевой объект", NET_OBJECT_ACCESS = MODEL + "43" + DOT;
    public const string NET_OBJECT_SUBNET = "NetObjectSubnet", NET_OBJECT_SUBNET_NAME = "Подсеть сетевого объекта", NET_OBJECT_SUBNET_ACCESS = MODEL + "44" + DOT;
    // 45
    public const string RULE_SERVER_NET = "RuleServerNet", RULE_SERVER_NET_NAME = "Сетевой доступ", RULE_SERVER_NET_ACCESS = MODEL + "46" + DOT;
    public const string SHD_LUN_CLUSTER = "ShdLunCluster", SHD_LUN_CLUSTER_NAME = "Лун кластера", SHD_LUN_CLUSTER_ACCESS = MODEL + "47" + DOT;
    public const string VM_OWNER = "VmOwner", VM_OWNER_NAME = "Владелец ВМ", VM_OWNER_ACCESS = MODEL + "48" + DOT;
    public const string USER = "User", USER_NAME = "Пользователь", USER_ACCESS = MODEL + "49" + DOT;
    // 50
    public const string ALIAS = "VmAlias", ALIAS_NAME = "Алиас", ALIAS_ACCESS = MODEL + "51" + DOT;
    public const string VM_SOFTWARE = "VmSoftware", VM_SOFTWARE_NAME = "Дополнительное ПО", VM_SOFTWARE_ACCESS = MODEL + "52" + DOT;
    public const string VM_ADMIN = "VmAdmin", VM_ADMIN_NAME = "Администраторы ВМ", VM_ADMIN_ACCESS = MODEL + "53" + DOT;
    public const string TEAM_GROUP = "TeamGroup", TEAM_GROUP_NAME = "Группа команды", TEAM_GROUP_ACCESS = MODEL + "54" + DOT;
    public const string RULE_USER_NET = "RuleUserNet", RULE_USER_NET_NAME = "Группа доступов", RULE_USER_NET_ACCESS = MODEL + "55" + DOT;
    public const string RULE_USER_ACCESS = "RuleUserNetAccess", RULE_USER_ACCESS_NAME = "Пользовательский доступ", RULE_USER_ACCESS_ACCESS = MODEL + "56" + DOT;
    public const string GROUP = "Group", GROUP_NAME = "Группа", GROUP_ACCESS = MODEL + "57" + DOT;
    public const string RULE_EXTERNAL_NET = "RuleExternalNet", RULE_EXTERNAL_NET_NAME = "Внешний доступ", RULE_EXTERNAL_NET_ACCESS = MODEL + "58" + DOT;
    public const string RULE_EXTERNAL_IP = "RuleExternalIp", RULE_EXTERNAL_IP_NAME = "Ip внешнего доступа", RULE_EXTERNAL_IP_ACCESS = MODEL + "59" + DOT;
    public const string CLUSTER = "Cluster", CLUSTER_NAME = "Кластер", CLUSTER_ACCESS = MODEL + "60" + DOT;
    public const string CLUSTER_METHOD = "ClusterMethod", CLUSTER_METHOD_NAME = "Метод кластеризации", CLUSTER_METHOD_ACCESS = MODEL + "61" + DOT;
    public const string DNS_NAME = "DnsName", DNS_NAME_NAME = "DNS имя", DNS_NAME_ACCESS = MODEL + "62" + DOT;
    public const string IT_SYSTEM_ARCHITECT = "ItSystemArchitect", IT_SYSTEM_ARCHITECT_NAME = "Архитектор ИТ системы", IT_SYSTEM_ARCHITECT_ACCESS = MODEL + "63" + DOT;
    public const string IT_SYSTEM_DEPENDENCY = "ItSystemDependency", IT_SYSTEM_DEPENDENCY_NAME = "Серверная зависимость", IT_SYSTEM_DEPENDENCY_ACCESS = MODEL + "65" + DOT;
    public const string IT_SYSTEM_ADMINISTRATOR = "ItSystemAdministrator", IT_SYSTEM_ADMINISTRATOR_NAME = "Администратор ИТ системы", IT_SYSTEM_ADMINISTRATOR_ACCESS = MODEL + "64" + DOT;

    public const string TEAM_OWNER = "TeamOwner", TEAM_OWNER_NAME = "Владелец команды", TEAM_OWNER_ACCESS = MODEL + "66" + DOT;

    public const string SYSTEM_MODEL = SYSTEM + "2" + DOT;
    public const string ROLE = "Role", ROLE_NAME = "Роль", ROLE_ACCESS = SYSTEM_MODEL + "1" + DOT;
    public const string SERVICE = "Service", SERVICE_NAME = "Сервис", SERVICE_ACCESS = SYSTEM_MODEL + "2" + DOT;
    public const string ROLE_SERVICE = "RoleService", ROLE_SERVICE_NAME = "Роль сервиса", ROLE_SERVICE_ACCESS = SYSTEM_MODEL + "3" + DOT;
    public const string ROLE_TEAM = "RoleTeam", ROLE_TEAM_NAME = "Роль команды", ROLE_TEAM_ACCESS = SYSTEM_MODEL + "4" + DOT;
    public const string ROLE_USER = "RoleUser", ROLE_USER_NAME = "Роль пользователя", ROLE_USER_ACCESS = SYSTEM_MODEL + "5" + DOT;
    public const string ACCESS_ROLE = "AccessRole", ACCESS_ROLE_NAME = "Доступы роли", ACCESS_ROLE_ACCESS = SYSTEM_MODEL + "6" + DOT;
    public const string TICKET_TYPE = "TicketType", TICKET_TYPE_NAME = "Тип заявки", TICKET_TYPE_ACCESS = SYSTEM_MODEL + "7" + DOT;
    public const string TICKET_APPROVAL = "TicketApproval", TICKET_APPROVAL_NAME = "Согласование заявки", TICKET_APPROVAL_ACCESS = SYSTEM_MODEL + "8" + DOT;
    public const string TICKET = "Ticket", TICKET_NAME = "Заявка", TICKET_ACCESS = SYSTEM_MODEL + "9" + DOT;
    public const string TICKET_STATUS = "TicketStatus", TICKET_STATUS_NAME = "Статус заявки", TICKET_STATUS_ACCESS = SYSTEM_MODEL + "10" + DOT;
    public const string TICKET_ACTION = "TicketAction", TICKET_ACTION_NAME = "Действия заявки", TICKET_ACTION_ACCESS = SYSTEM_MODEL + "11" + DOT;
    // 12
    // 13
    public const string HISTORY = "History", HISTORY_NAME = "История изменений", HISTORY_ACCESS = SYSTEM_MODEL + "14" + DOT;
    public const string HISTORY_VALUE = "HistoryValue", HISTORY_VALUE_NAME = "Значение истории изменений", HISTORY_VALUE_ACCESS = SYSTEM_MODEL + "15" + DOT;
    public const string FEED_BACK = "Feedback", FEED_BACK_NAME = "Обратная связь", FEED_BACK_ACCESS = SYSTEM_MODEL + "16" + DOT;
    public const string FIELD_SETTING = "FieldSetting", FIELD_SETTING_NAME = "Настройка поля", FIELD_SETTING_ACCESS = SYSTEM_MODEL + "17" + DOT;
    public const string API_LOG = "ApiLog", API_LOG_NAME = "Запись журнала API", API_LOG_ACCESS = SYSTEM_MODEL + "18" + DOT;

    public static readonly Dictionary<string, TypeData> DataTypes = [with(StringComparer.OrdinalIgnoreCase)];
    public static readonly Dictionary<Type, string> DataNameTypes = [];
    public static readonly Dictionary<string, string> DataNameTypeNames = [with(StringComparer.OrdinalIgnoreCase)];

    static Data()
    {
        var i = 1;

        DataTypes.Add(User.User.OBJECT_TYPE, new TypeData(typeof(User.User), i++));
        DataTypes.Add(Group.Group.OBJECT_TYPE, new TypeData(typeof(Group.Group), i++));
        DataTypes.Add(Service.Service.OBJECT_TYPE, new TypeData(typeof(Service.Service), i++));
        DataTypes.Add(TeamGroup.OBJECT_TYPE, new TypeData(typeof(TeamGroup), i++));
        DataTypes.Add(Team.Team.OBJECT_TYPE, new TypeData(typeof(Team.Team), i++));
        DataTypes.Add(TeamUser.OBJECT_TYPE, new TypeData(typeof(TeamUser), i++));

        DataTypes.Add(Role.Role.OBJECT_TYPE, new TypeData(typeof(Role.Role), i++));
        DataTypes.Add(RoleAccess.OBJECT_TYPE, new TypeData(typeof(RoleAccess), i++));
        DataTypes.Add(RoleUser.OBJECT_TYPE, new TypeData(typeof(RoleUser), i++));
        DataTypes.Add(RoleService.OBJECT_TYPE, new TypeData(typeof(RoleService), i++));
        DataTypes.Add(RoleTeam.OBJECT_TYPE, new TypeData(typeof(RoleTeam), i++));

        DataTypes.Add(CpuType.OBJECT_TYPE, new TypeData(typeof(CpuType), i++));
        DataTypes.Add(Os.OBJECT_TYPE, new TypeData(typeof(Os), i++));
        DataTypes.Add(RaidType.OBJECT_TYPE, new TypeData(typeof(RaidType), i++));
        DataTypes.Add(RamType.OBJECT_TYPE, new TypeData(typeof(RamType), i++));
        DataTypes.Add(SiteType.OBJECT_TYPE, new TypeData(typeof(SiteType), i++));
        DataTypes.Add(Site.OBJECT_TYPE, new TypeData(typeof(Site), i++));
        DataTypes.Add(Usage.OBJECT_TYPE, new TypeData(typeof(Usage), i++));
        DataTypes.Add(ClusterMethod.OBJECT_TYPE, new TypeData(typeof(ClusterMethod), i++));

        DataTypes.Add(ShdDiskType.OBJECT_TYPE, new TypeData(typeof(ShdDiskType), i++));
        DataTypes.Add(ShdTier.OBJECT_TYPE, new TypeData(typeof(ShdTier), i++));
        DataTypes.Add(VmType.OBJECT_TYPE, new TypeData(typeof(VmType), i++));
        DataTypes.Add(VmFunction.OBJECT_TYPE, new TypeData(typeof(VmFunction), i++));
        DataTypes.Add(HardwareUsageType.OBJECT_TYPE, new TypeData(typeof(HardwareUsageType), i++));
        DataTypes.Add(HardwareVendor.OBJECT_TYPE, new TypeData(typeof(HardwareVendor), i++));
        DataTypes.Add(HardwareType.OBJECT_TYPE, new TypeData(typeof(HardwareType), i++));
        DataTypes.Add(HardwareModel.OBJECT_TYPE, new TypeData(typeof(HardwareModel), i++));
        DataTypes.Add(SupportType.OBJECT_TYPE, new TypeData(typeof(SupportType), i++));
        DataTypes.Add(AgreementType.OBJECT_TYPE, new TypeData(typeof(AgreementType), i++));
        DataTypes.Add(Contragent.OBJECT_TYPE, new TypeData(typeof(Contragent), i++));
        DataTypes.Add(Agreement.Agreement.OBJECT_TYPE, new TypeData(typeof(Agreement.Agreement), i++));
        DataTypes.Add(Hardware.HardwareMain.OBJECT_TYPE, new TypeData(typeof(Hardware.HardwareMain), i++));
        DataTypes.Add(HardwareSan.OBJECT_TYPE, new TypeData(typeof(HardwareSan), i++));
        DataTypes.Add(HardwareBackup.OBJECT_TYPE, new TypeData(typeof(HardwareBackup), i++));
        DataTypes.Add(BackupType.OBJECT_TYPE, new TypeData(typeof(BackupType), i++));
        DataTypes.Add(VmVirtualizationCluster.OBJECT_TYPE, new TypeData(typeof(VmVirtualizationCluster), i++));
        DataTypes.Add(HardwareServer.OBJECT_TYPE, new TypeData(typeof(HardwareServer), i++));
        DataTypes.Add(HardwareShd.OBJECT_TYPE, new TypeData(typeof(HardwareShd), i++));
        DataTypes.Add(HardwareOther.OBJECT_TYPE, new TypeData(typeof(HardwareOther), i++));
        DataTypes.Add(ShdLun.OBJECT_TYPE, new TypeData(typeof(ShdLun), i++));
        DataTypes.Add(ShdLunCluster.OBJECT_TYPE, new TypeData(typeof(ShdLunCluster), i++));
        DataTypes.Add(ItSystem.ItSystem.OBJECT_TYPE, new TypeData(typeof(ItSystem.ItSystem), i++));
        DataTypes.Add(ItSystemTeam.OBJECT_TYPE, new TypeData(typeof(ItSystemTeam), i++));
        DataTypes.Add(ItSystemOwner.OBJECT_TYPE, new TypeData(typeof(ItSystemOwner), i++));
        DataTypes.Add(ItSystemExploitationPerson.OBJECT_TYPE, new TypeData(typeof(ItSystemExploitationPerson), i++));
        DataTypes.Add(ItSystemArchitect.OBJECT_TYPE, new TypeData(typeof(ItSystemArchitect), i++));
        DataTypes.Add(ItSystemAdministrator.OBJECT_TYPE, new TypeData(typeof(ItSystemAdministrator), i++));
        DataTypes.Add(RuleUserNet.OBJECT_TYPE, new TypeData(typeof(RuleUserNet), i++));

        DataTypes.Add(Cluster.OBJECT_TYPE, new TypeData(typeof(Cluster), i++));
        DataTypes.Add(VmDnsName.OBJECT_TYPE, new TypeData(typeof(VmDnsName), i++));
        DataTypes.Add(Vm.Vm.OBJECT_TYPE, new TypeData(typeof(Vm.Vm), i++));
        DataTypes.Add(VmOwner.OBJECT_TYPE, new TypeData(typeof(VmOwner), i++));
        DataTypes.Add(VmDisk.OBJECT_TYPE, new TypeData(typeof(VmDisk), i++));
        DataTypes.Add(VmAdmin.OBJECT_TYPE, new TypeData(typeof(VmAdmin), i++));
        DataTypes.Add(VmAlias.OBJECT_TYPE, new TypeData(typeof(VmAlias), i++));
        DataTypes.Add(VmSoftware.OBJECT_TYPE, new TypeData(typeof(VmSoftware), i++));
        DataTypes.Add(RuleUserNetAccess.OBJECT_TYPE, new TypeData(typeof(RuleUserNetAccess), i++));

        DataTypes.Add(Vrf.OBJECT_TYPE, new TypeData(typeof(Vrf), i++));
        DataTypes.Add(Subnet.OBJECT_TYPE, new TypeData(typeof(Subnet), i++));
        DataTypes.Add(RuleNetObject.OBJECT_TYPE, new TypeData(typeof(RuleNetObject), i++));
        DataTypes.Add(RuleNetObjectSubnet.OBJECT_TYPE, new TypeData(typeof(RuleNetObjectSubnet), i++));
        DataTypes.Add(IpType.OBJECT_TYPE, new TypeData(typeof(IpType), i++));
        DataTypes.Add(Ip.Ip.OBJECT_TYPE, new TypeData(typeof(Ip.Ip), i++));
        DataTypes.Add(RuleServerNet.OBJECT_TYPE, new TypeData(typeof(RuleServerNet), i++));
        DataTypes.Add(RuleExternalNet.OBJECT_TYPE, new TypeData(typeof(RuleExternalNet), i++));
        DataTypes.Add(RuleExternalIp.OBJECT_TYPE, new TypeData(typeof(RuleExternalIp), i++));

        DataTypes.Add(TicketType.OBJECT_TYPE, new TypeData(typeof(TicketType), i++));
        DataTypes.Add(TicketApproval.OBJECT_TYPE, new TypeData(typeof(TicketApproval), i++));
        DataTypes.Add(Ticket.Ticket.OBJECT_TYPE, new TypeData(typeof(Ticket.Ticket), i++));
        DataTypes.Add(TicketStatus.OBJECT_TYPE, new TypeData(typeof(TicketStatus), i++));
        DataTypes.Add(TicketAction.OBJECT_TYPE, new TypeData(typeof(TicketAction), i++));
        DataTypes.Add(FeedBack.OBJECT_TYPE, new TypeData(typeof(FeedBack), i++));
        DataTypes.Add(FieldSetting.OBJECT_TYPE, new TypeData(typeof(FieldSetting), i++));
        DataTypes.Add(ApiLog.OBJECT_TYPE, new TypeData(typeof(ApiLog), i++) { ReadOnlyApi = true });

        DataTypes.Add(ItSystemDependency.OBJECT_TYPE, new TypeData(typeof(ItSystemDependency), i++));

        DataTypes.Add(TeamOwner.OBJECT_TYPE, new TypeData(typeof(TeamOwner), i++));

        DataNameTypes = DataTypes.ToDictionary(x => x.Value.Type, x => x.Key);
        DataNameTypeNames = DataTypes.ToDictionary(x => x.Value.Type.Name, x => x.Key, StringComparer.OrdinalIgnoreCase);
    }

    public class TypeData(Type type, int order)
    {
        public bool ReadOnlyApi { get; init; }
        /// <summary>
        /// Тип
        /// </summary>
        public Type Type { get; set; } = type;
        /// <summary>
        /// Порядок внесения изменений
        /// </summary>
        public int Order { get; set; } = order;
    }

    public class UpdateData
    {
        public string Type { get; set; } = string.Empty;
        public string Id { get; set; } = string.Empty;
        public string Field { get; set; } = string.Empty;
        public string? Value { get; set; }
        public string? Comment { get; set; }
    }

    public class Meta
    {
        public string DisplayName { get; set; } = string.Empty;
        public bool IsTemporal { get; set; }
        public string Access { get; set; } = string.Empty;
        public EnumLevelAccess AccessLevels { get; set; }
        public string AccessLevelsString { get; set; } = string.Empty;
        public EnumLevelAccess MyAccess { get; set; }
        public string MyAccessString { get; set; } = string.Empty;
        public List<Dictionary<string, object?>> Fields { get; set; } = [];
    }
}
