using RoleModel = Common.Models.Role.Role;
using TeamModel = Common.Models.Team.Team;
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
using Front.Models.Cmdb.Ip;
using Front.Models.Cmdb.ItSystem;
using Front.Models.Cmdb.Rule;
using Front.Services;
using MudBlazor;

namespace Front.Models;

public class TypeMenu
{
    public static List<TypeMenuItem> GetMenuItems(MetaDataService meta, CurrentUserService currentUser)
    {
        List<TypeMenuItem> items = [];

        // Для администратора
        if (currentUser.IsAdmin())
        {
            var item = new TypeMenuItem()
            {
                Icon = Icons.Material.Filled.AdminPanelSettings,
                Name = "Администратор",
            };
            item.Childs.Add(new TypeMenuItem
            {
                Icon = Icons.Material.Filled.Settings,
                Name = "Настройки по умолчанию",
                Href = $"/administrator/defaults"
            });
            item.Childs.Add(new TypeMenuItem
            {
                Icon = Icons.Material.Filled.Workspaces,
                Name = "Воркеры",
                Href = $"/administrator/workers"
            });
            item.Childs.Add(new TypeMenuItem
            {
                Icon = Icons.Material.Filled.BugReport,
                Name = "Логирование",
                Href = $"/administrator/logs"
            });
            AddCatalogItem(item, FieldSetting.OBJECT_TYPE, FieldSetting.TITLE, Icons.Material.Filled.Storage);
            items.Add(item);
        }

        // Роли
        {
            var item = new TypeMenuItem()
            {
                Icon = Images.ROLE,
                Name = "Роли",
            };
            if (currentUser.IsAccess(meta.MetaData[RoleModel.OBJECT_TYPE], EnumLevelAccess.Read) || meta.MetaData[RoleModel.OBJECT_TYPE].Fields.Any(x => currentUser.IsAccess(x, EnumLevelAccess.Read)))
                item.Childs.Add(new TypeMenuItem
                {
                    Icon = Icons.Material.Filled.Storage,
                    Name = RoleModel.TITLE,
                    Href = $"/types/{RoleModel.OBJECT_TYPE}".ToLower()
                });
            if (item.Childs.Count > 0) items.Add(item);
        }

        // Команды
        {
            var item = new TypeMenuItem()
            {
                Icon = Icons.Material.Filled.SupervisedUserCircle,
                Name = "Команды",
            };
            AddCatalogItem(item, TeamModel.OBJECT_TYPE, TeamModel.TITLE, Icons.Material.Filled.Storage);
            if (item.Childs.Count > 0) items.Add(item);
        }

        // Информационные системы
        {
            var item = new TypeMenuItem()
            {
                Icon = Icons.Material.Filled.ViewInAr,
                Name = "Информационные системы",
            };
            AddCatalogItem(item, ItSystemModel.OBJECT_TYPE, ItSystemModel.TITLE, Icons.Material.Filled.PermIdentity);
            if (item.Childs.Count > 0) items.Add(item);
        }

        // Серверы
        {
            var item = new TypeMenuItem()
            {
                Icon = Icons.Material.Filled.Computer,
                Name = "Серверы",
            };
            AddCatalogItem(item, VmModel.OBJECT_TYPE, VmModel.TITLE, Icons.Material.Filled.Dvr);
            AddCatalogItem(item, VmSoftware.OBJECT_TYPE, VmSoftware.TITLE, Icons.Material.Filled.Storage);
            AddCatalogItem(item, VmAdmin.OBJECT_TYPE, VmAdmin.TITLE, Icons.Material.Filled.Storage);
            AddCatalogItem(item, VmAlias.OBJECT_TYPE, VmAlias.TITLE, Icons.Material.Filled.Storage);
            AddCatalogItem(item, RuleServerNet.OBJECT_TYPE, RuleServerNet.TITLE, Icons.Material.Filled.Storage);
            AddCatalogItem(item, RuleUserNet.OBJECT_TYPE, RuleUserNet.TITLE, Icons.Material.Filled.Storage);
            AddCatalogItem(item, RuleUserNetAccess.OBJECT_TYPE, RuleUserNetAccess.TITLE, Icons.Material.Filled.Storage);
            AddCatalogItem(item, RuleExternalNet.OBJECT_TYPE, RuleExternalNet.TITLE, Icons.Material.Filled.Storage);
            AddCatalogItem(item, Cluster.OBJECT_TYPE, Cluster.TITLE, Icons.Material.Filled.Storage);
            AddCatalogItem(item, VmDnsName.OBJECT_TYPE, VmDnsName.TITLE, Icons.Material.Filled.Storage);
            if (item.Childs.Count > 0) items.Add(item);
        }

        // Оборудование
        {
            var item = new TypeMenuItem()
            {
                Icon = Icons.Material.Filled.Devices,
                Name = "Оборудование",
            };
            AddCatalogItem(item, HardwareMain.OBJECT_TYPE, HardwareMain.TITLE, Icons.Material.Filled.BuildCircle);
            AddCatalogItem(item, HardwareServer.OBJECT_TYPE, HardwareServer.TITLE, Icons.Material.Filled.Dns);
            AddCatalogItem(item, HardwareSan.OBJECT_TYPE, HardwareSan.TITLE, Icons.Material.Filled.DeviceHub);
            AddCatalogItem(item, HardwareShd.OBJECT_TYPE, HardwareShd.TITLE, Images.DATA);
            AddCatalogItem(item, HardwareBackup.OBJECT_TYPE, HardwareBackup.TITLE, Icons.Material.Filled.DynamicFeed);
            AddCatalogItem(item, HardwareOther.OBJECT_TYPE, HardwareOther.TITLE, Icons.Material.Filled.DevicesOther);
            if (item.Childs.Count > 0) items.Add(item);
        }

        // Виртуализация
        {
            var item = new TypeMenuItem()
            {
                Icon = Icons.Material.Filled.AllInclusive,
                Name = "Виртуализация",
            };
            AddCatalogItem(item, VmVirtualizationCluster.OBJECT_TYPE, VmVirtualizationCluster.TITLE, Icons.Material.Filled.Token);
            AddCatalogItem(item, VmDisk.OBJECT_TYPE, VmDisk.TITLE, Icons.Material.Filled.Storage);
            AddCatalogItem(item, ShdLun.OBJECT_TYPE, ShdLun.TITLE, Icons.Material.Filled.Storage);
            if (item.Childs.Count > 0) items.Add(item);
        }

        // Сеть
        {
            var item = new TypeMenuItem()
            {
                Icon = Icons.Material.Filled.Lan,
                Name = "Сеть",
            };
            AddCatalogItem(item, Vrf.OBJECT_TYPE, Vrf.TITLE, Icons.Material.Filled.CellTower);
            AddCatalogItem(item, Subnet.OBJECT_TYPE, Subnet.TITLE, Icons.Material.Filled.Podcasts);
            AddCatalogItem(item, IpModel.OBJECT_TYPE, IpModel.TITLE, Images.IP);
            AddCatalogItem(item, IpType.OBJECT_TYPE, IpType.TITLE, Images.IP_TYPE);
            AddCatalogItem(item, RuleNetObject.OBJECT_TYPE, RuleNetObject.TITLE, Icons.Material.Filled.Storage);
            if (item.Childs.Count > 0) items.Add(item);
        }

        // Договоры
        {
            var item = new TypeMenuItem()
            {
                Icon = Icons.Material.Filled.Folder,
                Name = "Договоры",
            };
            AddCatalogItem(item, Agreement.OBJECT_TYPE, Agreement.TITLE, Icons.Material.Filled.Description);
            AddCatalogItem(item, Contragent.OBJECT_TYPE, Contragent.TITLE, Icons.Material.Filled.Handshake);
            AddCatalogItem(item, AgreementType.OBJECT_TYPE, AgreementType.TITLE, Icons.Material.Filled.Task);
            AddCatalogItem(item, SupportType.OBJECT_TYPE, SupportType.TITLE, Icons.Material.Filled.HelpOutline);
            if (item.Childs.Count > 0) items.Add(item);
        }

        // Резервное копирование
        {
            var item = new TypeMenuItem()
            {
                Icon = Icons.Material.Filled.Backup,
                Name = "Резервное копирование",
            };
            AddCatalogItem(item, BackupPolicy.OBJECT_TYPE, BackupPolicy.TITLE, Icons.Material.Filled.InsertPageBreak, disabled: true);
            AddCatalogItem(item, BackupType.OBJECT_TYPE, BackupType.TITLE, Icons.Material.Filled.Flip);
            if (item.Childs.Count > 0) items.Add(item);
        }

        // Общие справочники
        {
            var item = new TypeMenuItem()
            {
                Icon = Icons.Material.Filled.LibraryBooks,
                Name = "Общие справочники",
            };
            AddCatalogItem(item, Usage.OBJECT_TYPE, Usage.TITLE, Icons.Material.Filled.Emergency);
            AddCatalogItem(item, Os.OBJECT_TYPE, Os.TITLE, Icons.Material.Filled.DisplaySettings);
            AddCatalogItem(item, Site.OBJECT_TYPE, Site.TITLE, Images.SITE);
            AddCatalogItem(item, SiteType.OBJECT_TYPE, SiteType.TITLE, Icons.Material.Filled.GridView);
            AddCatalogItem(item, CpuType.OBJECT_TYPE, CpuType.TITLE, Images.CPU);
            AddCatalogItem(item, RaidType.OBJECT_TYPE, RaidType.TITLE, Icons.Material.Filled.Layers);
            AddCatalogItem(item, RamType.OBJECT_TYPE, RamType.TITLE, Icons.Material.Filled.Memory);
            AddCatalogItem(item, ClusterMethod.OBJECT_TYPE, ClusterMethod.TITLE, Icons.Material.Filled.Storage);
            AddCatalogItem(item, VmFunction.OBJECT_TYPE, VmFunction.TITLE, Images.VM_FUNCTION);
            AddCatalogItem(item, VmType.OBJECT_TYPE, VmType.TITLE, Images.VM_TYPE);
            AddCatalogItem(item, HardwareType.OBJECT_TYPE, HardwareType.TITLE, Images.HARDWARE_TYPE);
            AddCatalogItem(item, HardwareVendor.OBJECT_TYPE, HardwareVendor.TITLE, Images.VENDOR);
            AddCatalogItem(item, HardwareModel.OBJECT_TYPE, HardwareModel.TITLE, Icons.Material.Filled.LocalLibrary);
            AddCatalogItem(item, HardwareUsageType.OBJECT_TYPE, HardwareUsageType.TITLE, Icons.Material.Filled.MiscellaneousServices);
            AddCatalogItem(item, ShdDiskType.OBJECT_TYPE, ShdDiskType.TITLE, Icons.Material.Filled.Storage);
            AddCatalogItem(item, ShdTier.OBJECT_TYPE, ShdTier.TITLE, Icons.Material.Filled.Storage);
            if (item.Childs.Count > 0) items.Add(item);
        }

        // Документация
        {
            var item = new TypeMenuItem()
            {
                Icon = Icons.Material.Filled.Description,
                Name = "Документация",
            };
            item.Childs.Add(new TypeMenuItem
            {
                Icon = Icons.Material.Filled.Description,
                Name = "Работа с HexBox",
                Href = "/documents/guide"
            });
            item.Childs.Add(new TypeMenuItem
            {
                Icon = Icons.Material.Filled.StickyNote2,
                Name = "Работа с заявкой",
                Href = "/documents/tickets"
            });
            item.Childs.Add(new TypeMenuItem
            {
                Icon = Icons.Material.Filled.Key,
                Name = "Права доступа",
                Href = "/documents/access"
            });
            item.Childs.Add(new TypeMenuItem
            {
                Icon = Icons.Material.Filled.Key,
                Name = "[API] Auth",
                Href = $"/documents/Auth".ToLower()
            });
            item.Childs.Add(new TypeMenuItem
            {
                Icon = Icons.Material.Filled.ReadMore,
                Name = "[API] Get",
                Href = $"/documents/Get".ToLower()
            });
            item.Childs.Add(new TypeMenuItem
            {
                Icon = Icons.Material.Filled.Hub,
                Name = "[API] GraphQL",
                Href = $"/documents/GraphQL".ToLower()
            });
            item.Childs.Add(new TypeMenuItem
            {
                Icon = Icons.Material.Filled.Bolt,
                Name = "[API] Action",
                Href = $"/documents/Action".ToLower()
            });
            item.Childs.Add(new TypeMenuItem
            {
                Icon = Icons.Material.Filled.Layers,
                Name = "[API] Bulk",
                Href = $"/documents/Bulk".ToLower()
            });
            if (item.Childs.Count > 0) items.Add(item);
        }

        return items;


        void AddCatalogItem(TypeMenuItem item, string type, string name, string icon, bool disabled = false)
        {
            if (currentUser.IsAccess(meta.MetaData[type], EnumLevelAccess.Read) || meta.MetaData[type].Fields.Any(x => currentUser.IsAccess(x, EnumLevelAccess.Read)))
                item.Childs.Add(new TypeMenuItem
                {
                    Icon = icon,
                    Name = name,
                    Href = $"/types/{type}".ToLower(),
                    Disabled = disabled
                });
        }
    }

    public class TypeMenuItem
    {
        public string Icon { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Href { get; set; } = string.Empty;
        public bool Disabled { get; set; }
        public List<TypeMenuItem> Childs { get; set; } = [];
        public bool Open { get; set; }
    }
}
