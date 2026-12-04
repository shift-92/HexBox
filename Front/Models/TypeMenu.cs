using TicketModel = Common.Models.Ticket.Ticket;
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
            AddCatalogItem(item, FieldSetting.OBJECT_TYPE, FieldSetting.CATALOG_TITLE);
            item.Childs.Add(new TypeMenuItem
            {
                Icon = Icons.Material.Filled.People,
                Name = "Текущие пользователи",
                Href = "/administrator/currentusers"
            });
            item.Childs.Add(new TypeMenuItem
            {
                Icon = Icons.Material.Filled.ImportExport,
                Name = "Импорт и экспорт",
                Href = "/administrator/import"
            });
            items.Add(item);
        }

        // Роли
        {
            var item = new TypeMenuItem()
            {
                Icon = Images.ForObjectType(RoleModel.OBJECT_TYPE),
                Name = "Роли",
            };
            AddCatalogItem(item, RoleModel.OBJECT_TYPE, RoleModel.TITLE);
            if (Common.Models.History.AccessHistorySection.All.Any(section => RoleAccessPolicy.CanReadHistory(meta, currentUser, section)))
                item.Childs.Add(new TypeMenuItem { Name = "История доступов", Icon = Icons.Material.Filled.History, Href = "/roles/history" });
            if (item.Childs.Count > 0) items.Add(item);
        }

        // Команды
        {
            var item = new TypeMenuItem()
            {
                Icon = Images.ForObjectType(TeamModel.OBJECT_TYPE),
                Name = "Команды",
            };
            AddCatalogItem(item, TeamModel.OBJECT_TYPE, TeamModel.TITLE);
            if (item.Childs.Count > 0) items.Add(item);
        }

        // Информационные системы
        {
            var item = new TypeMenuItem()
            {
                Icon = Icons.Material.Filled.ViewInAr,
                Name = "Информационные системы",
            };
            AddCatalogItem(item, ItSystemModel.OBJECT_TYPE, ItSystemModel.TITLE);
            if (CatalogFieldAccess.CanReadModel(currentUser, meta.MetaData.GetValueOrDefault(TicketModel.OBJECT_TYPE)))
                item.Childs.Add(new TypeMenuItem { Name = "Реестр заявок", ObjectType = TicketModel.OBJECT_TYPE, Href = "/type/ticket" });
            if (item.Childs.Count > 0) items.Add(item);
        }

        // Серверы
        {
            var item = new TypeMenuItem()
            {
                Icon = Icons.Material.Filled.Computer,
                Name = "Серверы",
            };
            AddCatalogItem(item, VmModel.OBJECT_TYPE, VmModel.TITLE);
            AddCatalogItem(item, RuleServerNet.OBJECT_TYPE, RuleServerNet.TITLE);
            AddCatalogItem(item, RuleUserNet.OBJECT_TYPE, RuleUserNet.TITLE);
            AddCatalogItem(item, RuleUserNetAccess.OBJECT_TYPE, RuleUserNetAccess.TITLE);
            AddCatalogItem(item, RuleExternalNet.OBJECT_TYPE, RuleExternalNet.TITLE);
            AddCatalogItem(item, Cluster.OBJECT_TYPE, Cluster.TITLE);
            if (item.Childs.Count > 0) items.Add(item);
        }

        // Оборудование
        {
            var item = new TypeMenuItem()
            {
                Icon = Icons.Material.Filled.Devices,
                Name = "Оборудование",
            };
            AddCatalogItem(item, HardwareMain.OBJECT_TYPE, HardwareMain.TITLE);
            AddCatalogItem(item, HardwareServer.OBJECT_TYPE, HardwareServer.TITLE);
            AddCatalogItem(item, HardwareSan.OBJECT_TYPE, HardwareSan.TITLE);
            AddCatalogItem(item, HardwareShd.OBJECT_TYPE, HardwareShd.TITLE);
            AddCatalogItem(item, HardwareBackup.OBJECT_TYPE, HardwareBackup.TITLE);
            AddCatalogItem(item, HardwareOther.OBJECT_TYPE, HardwareOther.TITLE);
            if (item.Childs.Count > 0) items.Add(item);
        }

        // Виртуализация
        {
            var item = new TypeMenuItem()
            {
                Icon = Icons.Material.Filled.AllInclusive,
                Name = "Виртуализация",
            };
            AddCatalogItem(item, VmVirtualizationCluster.OBJECT_TYPE, VmVirtualizationCluster.TITLE);
            AddCatalogItem(item, VmDisk.OBJECT_TYPE, VmDisk.TITLE);
            AddCatalogItem(item, ShdLun.OBJECT_TYPE, ShdLun.TITLE);
            if (item.Childs.Count > 0) items.Add(item);
        }

        // Сеть
        {
            var item = new TypeMenuItem()
            {
                Icon = Icons.Material.Filled.Lan,
                Name = "Сеть",
            };
            AddCatalogItem(item, Vrf.OBJECT_TYPE, Vrf.TITLE);
            AddCatalogItem(item, Subnet.OBJECT_TYPE, Subnet.TITLE);
            AddCatalogItem(item, IpModel.OBJECT_TYPE, IpModel.TITLE);
            AddCatalogItem(item, IpType.OBJECT_TYPE, IpType.TITLE);
            AddCatalogItem(item, RuleNetObject.OBJECT_TYPE, RuleNetObject.TITLE);
            if (item.Childs.Count > 0) items.Add(item);
        }

        // Договоры
        {
            var item = new TypeMenuItem()
            {
                Icon = Icons.Material.Filled.Folder,
                Name = "Договоры",
            };
            AddCatalogItem(item, Agreement.OBJECT_TYPE, Agreement.TITLE);
            AddCatalogItem(item, Contragent.OBJECT_TYPE, Contragent.TITLE);
            AddCatalogItem(item, AgreementType.OBJECT_TYPE, AgreementType.TITLE);
            AddCatalogItem(item, SupportType.OBJECT_TYPE, SupportType.TITLE);
            if (item.Childs.Count > 0) items.Add(item);
        }

        // Резервное копирование
        {
            var item = new TypeMenuItem()
            {
                Icon = Icons.Material.Filled.Backup,
                Name = "Резервное копирование",
            };
            AddCatalogItem(item, BackupType.OBJECT_TYPE, BackupType.TITLE);
            if (item.Childs.Count > 0) items.Add(item);
        }

        // Общие справочники
        {
            var item = new TypeMenuItem()
            {
                Icon = Icons.Material.Filled.LibraryBooks,
                Name = "Общие справочники",
            };
            AddCatalogItem(item, Usage.OBJECT_TYPE, Usage.TITLE);
            AddCatalogItem(item, Os.OBJECT_TYPE, Os.TITLE);
            AddCatalogItem(item, Site.OBJECT_TYPE, Site.TITLE);
            AddCatalogItem(item, SiteType.OBJECT_TYPE, SiteType.TITLE);
            AddCatalogItem(item, CpuType.OBJECT_TYPE, CpuType.TITLE);
            AddCatalogItem(item, RaidType.OBJECT_TYPE, RaidType.TITLE);
            AddCatalogItem(item, RamType.OBJECT_TYPE, RamType.TITLE);
            AddCatalogItem(item, ClusterMethod.OBJECT_TYPE, ClusterMethod.TITLE);
            AddCatalogItem(item, VmFunction.OBJECT_TYPE, VmFunction.TITLE);
            AddCatalogItem(item, VmType.OBJECT_TYPE, VmType.TITLE);
            AddCatalogItem(item, HardwareType.OBJECT_TYPE, HardwareType.TITLE);
            AddCatalogItem(item, HardwareVendor.OBJECT_TYPE, HardwareVendor.TITLE);
            AddCatalogItem(item, HardwareModel.OBJECT_TYPE, HardwareModel.TITLE);
            AddCatalogItem(item, HardwareUsageType.OBJECT_TYPE, HardwareUsageType.TITLE);
            AddCatalogItem(item, ShdDiskType.OBJECT_TYPE, ShdDiskType.TITLE);
            AddCatalogItem(item, ShdTier.OBJECT_TYPE, ShdTier.TITLE);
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
                Name = "Работа с приложением",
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
                Icon = Icons.Material.Filled.AdminPanelSettings,
                Name = "Выдача и отзыв доступов",
                Href = "/documents/access-admin"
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


        void AddCatalogItem(TypeMenuItem item, string type, string name)
        {
            if (type == TeamModel.OBJECT_TYPE && currentUser.OwnedTeams().Any() || currentUser.IsAccess(meta.MetaData[type], EnumLevelAccess.Read) || meta.MetaData[type].Fields.Any(x => currentUser.IsAccess(x, EnumLevelAccess.Read)))
                item.Childs.Add(new TypeMenuItem
                {
                    ObjectType = type,
                    Name = name,
                    Href = $"/types/{type}".ToLower()
                });
        }
    }

    public class TypeMenuItem
    {
        public Guid? FavoriteId { get; init; }
        public string? ObjectType { get; init; }
        public string Icon
        {
            get => ObjectType is null ? field : Images.ForObjectType(ObjectType);
            init;
        } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Href { get; set; } = string.Empty;
        public bool Disabled { get; set; }
        public List<TypeMenuItem> Childs { get; set; } = [];
        public bool Open { get; set; }
    }
}
