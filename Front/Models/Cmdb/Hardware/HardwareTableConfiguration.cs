using TeamModel = Common.Models.Team.Team;
using IpModel = Common.Models.Ip.Ip;
using Front.Services;
using Common.Models.Ip;
using Common.Models.Vm;
using Common.Models.Agreement;
using Common.Models.Shd;
using Common.Models.Handbook;
using AgreementModel = Common.Models.Agreement.Agreement;
using Common.Models.Hardware;
using Common.Interfaces.Models;
using Front.Models.Cmdb.Ip;
using Front.UniversalTables.Configuration;
using static Front.UniversalTables.Configuration.ColumnReadRequirement;
using Front.UniversalTables.Models;
using Front.UniversalTables.Services;
using System.Linq.Expressions;

namespace Front.Models.Cmdb.Hardware;

internal static class HardwareTableConfiguration
{
    public static void Register(TableModelRegistry registry)
    {
        registry.Add<HardwareMain>(HardwareMain.OBJECT_TYPE, HardwareMain.OBJECT_NAME, (services, columns) =>
        {
            AddHardwareColumns(columns, x => x);
            columns.Add(x => x.SerialNumber).Editable(false, inCatalog: true).Title("Серийный номер").Width(150);
            columns.Add(x => x.InventoryNumber).Editable(false, inCatalog: true).Title("Инвентарный номер").Width(150);
            columns.Add(x => x.StartUsageDate).Editable(false, inCatalog: true).Title("Начало эксплуатации").Width(110);
            columns.Add(x => x.PurchaseId).Editable(false, inCatalog: true).Title("Договор закупки").Width(150).CatalogLabel(nameof(AgreementModel.Name));
            columns.Add(x => x.SupportId).Editable(false, inCatalog: true).Title("Договор поддержки").Width(150).CatalogLabel(nameof(AgreementModel.Name));
            columns.Add(x => x.SupportTypeId).Editable(false, inCatalog: true).Title("Тип поддержки").Width(170).CatalogLabel(nameof(SupportType.Name));
            columns.Add(x => x.EndSupportDate).Editable(false, inCatalog: true).Title("Окончание поддержки").Width(100);
            columns.Add(x => x.Description).Editable(false, inCatalog: true).Title("Описание").Width(300);
            columns.Add(x => x.TeamId).Editable(false, inCatalog: true).Title("Команда").Width(100)
                .CatalogLabel(nameof(TeamModel.Name));
        }, catalogDefault: true, catalogCreate: true,
            catalogDelete: new(nameof(HardwareMain.Name), nameof(HardwareMain.ModelId), nameof(HardwareMain.TeamId))
            { ConfirmationMessage = "Перед удалением карточки отдельно удалите её профили оборудования." },
            editCatalogFieldSettings: true, catalogMinWidth: 32);
        AddProfile<HardwareServer>(registry, columns =>
        {
            columns.Add(x => x.CpuCores).Editable(false, inCatalog: true).Title("Количество ядер").CatalogLayout(9, 130);
            columns.Add(x => x.RamMembers).Editable(false, inCatalog: true).Title("Объём памяти, Гб").CatalogLayout(10, 110);
            columns.Add(x => x.SystemDisk).Editable(false, inCatalog: true).Title("Объём дисков системы, Тб").CatalogLayout(11, 130);
            columns.Add(x => x.DataDisk).Editable(false, inCatalog: true).Title("Объём дисков данных, Тб").CatalogLayout(12, 130);
            columns.Add(x => x.OsId).Editable(false, inCatalog: true).Title("Операционная система").CatalogLayout(13, 120).CatalogLabel(nameof(Os.Name));
            columns.Add(x => x.ClusterId).Editable(false, inCatalog: true).Title("Кластер").CatalogLayout(14, 150).CatalogLabel(nameof(VmVirtualizationCluster.Name));
            columns.Add(x => x.CpuTypeId).Editable(false, inCatalog: true).Title("Тип CPU").CatalogLayout(15, 290).CatalogLabel(nameof(CpuType.Name));
            columns.Add(x => x.RamTypeId).Editable(false, inCatalog: true).Title("Тип RAM").CatalogLayout(16, 120).CatalogLabel(nameof(RamType.Name));
        }, "Сначала удалите или отвяжите IP-адреса и отвяжите ВМ от сервера.");
        AddProfile<HardwareBackup>(registry, columns =>
        {
            columns.Add(x => x.OsId).Editable(false, inCatalog: true).Title("Операционная система").CatalogLayout(9, 130).CatalogLabel(nameof(Os.Name));
            columns.Add(x => x.CpuTypeId).Editable(false, inCatalog: true).Title("Тип CPU").CatalogLayout(14, 130).CatalogLabel(nameof(CpuType.Name));
            columns.Add(x => x.CpuCores).Editable(false, inCatalog: true).Title("Количество ядер").CatalogLayout(10, 130);
            columns.Add(x => x.RamTypeId).Editable(false, inCatalog: true).Title("Тип RAM").CatalogLayout(15, 130).CatalogLabel(nameof(RamType.Name));
            columns.Add(x => x.RamMembers).Editable(false, inCatalog: true).Title("Объём памяти, Гб").CatalogLayout(11, 130);
            columns.Add(x => x.SystemDisk).Editable(false, inCatalog: true).Title("Объём дисков системы, Гб").CatalogLayout(12, 130);
            columns.Add(x => x.DataDisk).Editable(false, inCatalog: true).Title("Объём дисков данных, Гб").CatalogLayout(13, 130);
            columns.Add(x => x.DiskCount).Editable(false, inCatalog: true).Title("Количество дисков хранилища").CatalogLayout(16, 130);
            columns.Add(x => x.DiskCapacity).Editable(false, inCatalog: true).Title("Объём одного диска, Гб").CatalogLayout(17, 130);
            columns.Add(x => x.RaidId).Editable(false, inCatalog: true).Title("RAID").CatalogLayout(18, 130).CatalogLabel(nameof(RaidType.Name));
        });
        AddProfile<HardwareOther>(registry, columns =>
        {
            columns.Add(x => x.OsId).Editable(false, inCatalog: true).Title("Операционная система").CatalogLayout(9, 130).CatalogLabel(nameof(Os.Name));
            columns.Add(x => x.CpuTypeId).Editable(false, inCatalog: true).Title("Тип CPU").CatalogLayout(13, 130).CatalogLabel(nameof(CpuType.Name));
            columns.Add(x => x.CpuCores).Editable(false, inCatalog: true).Title("Количество ядер").CatalogLayout(10, 130);
            columns.Add(x => x.RamTypeId).Editable(false, inCatalog: true).Title("Тип RAM").CatalogLayout(14, 130).CatalogLabel(nameof(RamType.Name));
            columns.Add(x => x.RamMembers).Editable(false, inCatalog: true).Title("Объём памяти, Гб").CatalogLayout(11, 130);
            columns.Add(x => x.Disk).Editable(false, inCatalog: true).Title("Объём дисков, Тб").CatalogLayout(12, 130);
        });
        AddProfile<HardwareShd>(registry, columns =>
        {
            columns.Add(x => x.RaidId).Editable(false, inCatalog: true).Title("Тип RAID").CatalogLayout(14, 100).CatalogLabel(nameof(RaidType.Name));
            columns.Add(x => x.DiskTypeId).Editable(false, inCatalog: true).Title("Тип дисков").CatalogLayout(12, 100).CatalogLabel(nameof(ShdDiskType.Name));
            columns.Add(x => x.DiskCount).Editable(false, inCatalog: true).Title("Количество дисков").CatalogLayout(13, 140);
            columns.Add(x => x.DiskSize).Editable(false, inCatalog: true).Title("Ёмкость одного диска, Тб").CatalogLayout(15, 130);
            columns.Add(x => x.RaidCapacity).Editable(false, inCatalog: true).Title("Полезный объём, Тб").CatalogLayout(10, 170);
            columns.Add(x => x.AllowCapacity).Editable(false, inCatalog: true).Title("Разрешённый объём, Тб").CatalogLayout(11, 190);
            columns.Add(x => x.TierId).Editable(false, inCatalog: true).Title("Тир").CatalogLayout(16, 70).CatalogLabel(nameof(ShdTier.Name));
            columns.Add(x => x.ManagerLink).Editable(false, inCatalog: true).Title("Ссылка на интерфейс").CatalogLayout(9, 250);
            if (columns.IsCatalog)
                columns.AddCollection(x => x.Luns, ShdLun.TITLE, itemLabel: lun =>
                    columns.Data?.CanReadField(typeof(ShdLun), nameof(ShdLun.Name)) == true ? lun.Name : lun.Id.ToString()).Width(110);
        }, "Сначала удалите или отвяжите IP-адреса и LUN системы хранения.");
        AddProfile<HardwareSan>(registry, columns =>
        {
            columns.Add(x => x.PortCount).Editable(false, inCatalog: true).Title("Количество портов").CatalogLayout(9, 200);
        });
    }

    private static readonly Dictionary<Type, HashSet<Guid>> ModelTypes = new()
    {
        [typeof(HardwareServer)] = [EnumHardwareType.ServerBlade.ToGuid(), EnumHardwareType.ServerRack.ToGuid()],
        [typeof(HardwareBackup)] = [EnumHardwareType.ServerBackup.ToGuid()],
        [typeof(HardwareShd)] = [EnumHardwareType.Shd.ToGuid()],
        [typeof(HardwareSan)] = [EnumHardwareType.San.ToGuid()],
        [typeof(HardwareOther)] = [EnumHardwareType.Chassis.ToGuid(), EnumHardwareType.Crypt.ToGuid(), EnumHardwareType.TapeLibrary.ToGuid()]
    };

    internal static IReadOnlySet<Guid>? ProfileModelTypes(Type type) => ModelTypes.GetValueOrDefault(type);

    internal static Type CatalogForModelType(Guid typeId) =>
        ModelTypes.FirstOrDefault(profile => profile.Value.Contains(typeId)).Key ?? typeof(HardwareMain);

    private static void AddProfile<T>(TableModelRegistry registry, Action<Columns<T>> configure,
        string deletionMessage = "Сначала удалите или отвяжите IP-адреса профиля.")
        where T : class, IHardwareProfile, new()
    {
        var model = new T();
        registry.Add<T>(model.GetObjectType(), model.GetObjectName(), (services, columns) =>
        {
            if (columns.IsCatalog) AddHardwareColumns(columns, x => x.Hardware);
            else if (typeof(T) != typeof(HardwareServer)) columns.Add(x => x.Id).Title(typeof(T) == typeof(HardwareShd) ? "СХД" : "Оборудование").Width(160);
            configure(columns);
            if (columns.IsCatalog || typeof(T) == typeof(HardwareServer))
            {
                string FormatIps(List<IpModel> ips)
                {
                    var showType = columns.Data is not { } data || (data.CanReadCollectionField(typeof(IpModel), nameof(IpModel.TypeId)) &&
                        data.CanReadCollectionField(typeof(IpType), nameof(IpType.Name)));
                    return string.Join(", ", ips.Select(ip => showType && !string.IsNullOrWhiteSpace(ip.Type?.Name) ? $"{ip.Address} ({ip.Type.Name})" : ip.Address));
                }
                var addresses = CatalogCollectionColumns.AddRelatedChildren<T, IpModel>(services, columns, nameof(HardwareServer.Ips), format: FormatIps,
                    canRead: [CollectionField(typeof(IpModel), nameof(IpModel.Address))],
                    catalogSort: ips => ips.Min(ip => (long?)ip.Value));
                if (columns.IsCatalog) addresses.Width(130);
            }
            if (columns.IsCatalog)
            {
                columns.Add(x => x.Hardware.TeamId, nameof(HardwareMain.TeamId)).Title("Команда").Width(100)
                    .CatalogReference(row => row.Hardware?.Team).CatalogLabel(nameof(TeamModel.Name));
                foreach (var column in columns.Items.Where(c => c.PropertyPath.StartsWith(nameof(IHardwareProfile.Hardware) + ".", StringComparison.Ordinal)))
                    column.SettingsObjectType = HardwareMain.OBJECT_TYPE;
            }
        }, catalogDefault: true, catalogDelete: new(nameof(IModel.Id))
            { ConfirmationMessage = deletionMessage },
            editCatalogFieldSettings: true, catalogMinWidth: 32);
    }

    private static void AddHardwareColumns<T>(Columns<T> columns, Expression<Func<T, HardwareMain>> owner) where T : class, IModel
    {
        ColumnBuilder<T, TValue> Add<TValue>(Expression<Func<HardwareMain, TValue>> field)
        {
            var member = ((MemberExpression)field.Body).Member;
            var path = Expression.Lambda<Func<T, TValue>>(Expression.MakeMemberAccess(owner.Body, member), owner.Parameters);
            return columns.Add(path, member.Name).Editable(false, inCatalog: typeof(T) == typeof(HardwareMain));
        }
        Add(x => x.Name).Title("Наименование").Width(160);
        Add(x => x.UsageTypeId).Title("Режим эксплуатации").Width(140).CatalogLabel(nameof(HardwareUsageType.Name));
        Add(x => x.SiteId).Title("Площадка").Width(100).CatalogLabel(nameof(Site.Name));
        Add(x => x.Rack).Title("Стойка").Width(80);
        Add(x => x.RackUnit).Title("Юнит").Width(80);
        Add(x => x.RackDetail).Title("Размещение в стойке").Width(100);
        var hardware = owner.Compile();
        void AddModelColumn<TItem>(string id, string title, string foreignKey, Func<HardwareModel, TItem?> related,
            Func<TItem, string> name, Func<TItem, string?> description) where TItem : class, IModel
        {
            TItem? Read(T row) => hardware(row)?.Model is { } model && columns.Data?.CanReadCollectionItem(model) == true &&
                related(model) is { } item && columns.Data.CanReadCollectionItem(item) ? item : null;

            List<ColumnReadRequirement> requirements = [];
            if (typeof(T) != typeof(HardwareMain)) requirements.Add(Field(typeof(T), nameof(IModel.Id)));
            requirements.Add(Field(typeof(HardwareMain), nameof(HardwareMain.ModelId)));
            requirements.Add(Field(typeof(HardwareModel), foreignKey));
            requirements.Add(Field(typeof(TItem), nameof(HardwareType.Name)));
            columns.AddComputed(id, row => Read(row) is { } item ? name(item) : string.Empty,
                readPaths: [new(null, [.. requirements])])
                .Title(title).Width(150).Tooltip(row =>
                {
                    if (Read(row) is not { } item) return _ => { };
                    var detail = columns.Data?.CanReadField(typeof(TItem), nameof(HardwareType.Description)) == true ? description(item) : null;
                    return (string.IsNullOrWhiteSpace(detail) ? name(item) : $"{name(item)} / {detail}").DescriptionToRender();
                });
        }
        AddModelColumn(nameof(HardwareMain.Model.Type), "Тип", nameof(HardwareModel.TypeId), model => model.Type, type => type.Name, type => type.Description);
        AddModelColumn(nameof(HardwareMain.Model.Vendor), "Вендор", nameof(HardwareModel.VendorId), model => model.Vendor, vendor => vendor.Name, vendor => vendor.Description);
        var modelColumn = Add(x => x.ModelId).Title("Модель").Width(150).CatalogLabel(nameof(HardwareModel.Name));
        if (typeof(T) == typeof(HardwareMain) && columns.IsCatalog)
            modelColumn.Predict<HardwareModel>((draft, model) => draft.Kind != ChangeKind.Edit ||
                draft.Source is HardwareMain source && source.Model?.TypeId == model.TypeId);
    }
}
