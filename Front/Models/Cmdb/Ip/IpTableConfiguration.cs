using Common.Models.Vm;
using VmModel = Common.Models.Vm.Vm;
using IpModel = Common.Models.Ip.Ip;
using Common.Models.Rule;
using Common.Models.Ip;
using Common.Models.Hardware;
using Common.Interfaces.Models;
using Front.Models.Cmdb.Rule;
using Front.Services;
using Front.UniversalTables.Configuration;
using static Front.UniversalTables.Configuration.ColumnReadRequirement;
using Front.UniversalTables.Services;

namespace Front.Models.Cmdb.Ip;

internal static class IpTableConfiguration
{
    internal const string EquipmentColumn = "Hardware";
    internal const string HostColumn = "Host";
    internal const string SubnetColumn = "Subnet";
    internal const string UserAccessColumn = "RuleUserNetAccesses";
    internal const string UsageColumn = "Ips";

    internal static string AddressLabel(this IpModel ip, WebDataService cache, CurrentUserService user)
    {
        bool Read(string type, string field) => user.IsAccess(cache.Meta.MetaData.GetValueOrDefault(type)?.Fields.FirstOrDefault(f => f.Name == field), EnumLevelAccess.Read);
        if (!Read(IpModel.OBJECT_TYPE, nameof(ip.Address))) return string.Empty;
        return ip.Type is not null && Read(IpModel.OBJECT_TYPE, nameof(ip.TypeId)) && Read(IpType.OBJECT_TYPE, nameof(IpType.Name))
            ? $"{ip.Address} ({ip.Type.Name})" : ip.Address;
    }

    internal static void ConfigureSubnet(IServiceProvider services, Columns<Subnet> columns)
    {
        columns.Add(x => x.Key).Editable(false, inCatalog: true).Title("Ключ").Width(100);
        columns.Add(x => x.Mask).Editable(false, inCatalog: true).Title("Подсеть").Width(200);
        var start = columns.Add(x => x.Start).Title("Начало диапазона").Width(200)
            .Display(x => x.Start.ConvertFromLongToIpAddress().ToString()).FilterValue(x => x.Start.ConvertFromLongToIpAddress().ToString());
        var end = columns.Add(x => x.End).Title("Конец диапазона").Width(200)
            .Display(x => x.End.ConvertFromLongToIpAddress().ToString()).FilterValue(x => x.End.ConvertFromLongToIpAddress().ToString());
        start.Definition.ExportValue = start.Definition.DisplayText;
        end.Definition.ExportValue = end.Definition.DisplayText;
        columns.Add(x => x.VrfId).Editable(false, inCatalog: true).Title(Vrf.OBJECT_NAME).Width(200).CatalogLabel(nameof(Vrf.Name));
        columns.Add(x => x.Status).Editable(false, inCatalog: true).Title("Статус").Width(200);
        columns.Add(x => x.Description).Editable(false, inCatalog: true).Title("Описание").Width(200);
        if (columns.IsCatalog && columns.Data is ICatalogTableData data)
        {
            var cache = services.GetRequiredService<WebDataService>();
            long version = -1;
            long[] addresses = [];
            int Usage(Subnet subnet)
            {
                if (version != data.Version)
                {
                    addresses = cache.Ips.Where(ip => data.CanReadCollectionItem(ip)).Select(ip => ip.Value).Order().ToArray();
                    version = data.Version;
                }
                // Значение IPv4 уникально в CMDB. Обе границы входят в диапазон.
                var first = Array.BinarySearch(addresses, subnet.Start);
                var last = Array.BinarySearch(addresses, subnet.End);
                return Math.Max(0, (last < 0 ? ~last : last + 1) - (first < 0 ? ~first : first));
            }
            columns.AddComputed(UsageColumn, Usage, readPaths: [new(null,
                Field(typeof(Subnet), nameof(Subnet.Start)), Field(typeof(Subnet), nameof(Subnet.End)),
                Field(typeof(IpModel), nameof(IpModel.Value)))]).Title("Использование").Width(200);
        }
        columns.AddCollection(x => x.NetObjects, RuleNetObject.TITLE, itemLabel: link =>
            columns.Data is { } source && source.CanReadField(typeof(RuleNetObjectSubnet), nameof(RuleNetObjectSubnet.ObjectId)) &&
            source.CanReadField(typeof(RuleNetObject), nameof(RuleNetObject.Name)) && link.Object is { } obj && source.CanReadCollectionItem(obj)
                ? obj.Name : link.Id.ToString()).Width(120);
    }

    private sealed record OwnerLink(string Field, Type Type, Func<IpModel, IModel?> Owner, Func<IpModel, HardwareMain?>? Hardware = null)
    {
        internal ColumnReadPath OwnerPath { get; } = new(Type.Name, ColumnReadRequirement.Field(typeof(IpModel), Field), Model(Type));
        internal ColumnReadPath NamePath()
        {
            ColumnReadRequirement[] nameFields = Hardware is null ? [ColumnReadRequirement.Field(Type, nameof(VmModel.Name))] :
                [ColumnReadRequirement.Field(Type, nameof(HardwareMain.Id)), ColumnReadRequirement.Field(typeof(HardwareMain), nameof(HardwareMain.Name))];
            return new(Type.Name, [.. OwnerPath.Requirements, .. nameFields]);
        }
    }

    private static readonly OwnerLink[] Owners =
    [
        new(nameof(IpModel.ServerId), typeof(HardwareServer), ip => ip.Server, ip => ip.Server?.Hardware),
        new(nameof(IpModel.BackupId), typeof(HardwareBackup), ip => ip.Backup, ip => ip.Backup?.Hardware),
        new(nameof(IpModel.ShdId), typeof(HardwareShd), ip => ip.Shd, ip => ip.Shd?.Hardware),
        new(nameof(IpModel.SanId), typeof(HardwareSan), ip => ip.San, ip => ip.San?.Hardware),
        new(nameof(IpModel.VmId), typeof(VmModel), ip => ip.Vm),
        new(nameof(IpModel.ClusterId), typeof(Cluster), ip => ip.Cluster),
        new(nameof(IpModel.OtherId), typeof(HardwareOther), ip => ip.Other, ip => ip.Other?.Hardware)
    ];

    internal static string ReadOwner(IpModel ip, WebDataService cache, CurrentUserService user, bool name)
    {
        var fields = cache.Meta.MetaData.GetValueOrDefault(IpModel.OBJECT_TYPE)?.Fields;
        foreach (var link in Owners)
            if (user.IsAccess(fields?.FirstOrDefault(f => f.Name == link.Field), EnumLevelAccess.Read) &&
                link.Owner(ip) is { } owner && cache.ReadableRowLabel(owner, user) is { } label)
                return name ? label : owner.GetObjectName();
        return string.Empty;
    }

    internal static readonly string[] OwnerFields = Owners.Select(owner => owner.Field).ToArray();

    internal static void Configure(IServiceProvider services, Columns<IpModel> columns)
    {
        var address = columns.Add(x => x.Address).Title("Ip").Editable();
        var type = columns.Add(x => x.TypeId).Title("Тип").Editable(inCatalog: true).CatalogLabel(nameof(IpType.Name));
        if (columns.IsCatalog)
        {
            address.Width(170);
            type.Width(200);
            if (columns.Data is { } data) AddCatalogColumns(services.GetRequiredService<WebDataService>(), columns, data);
        }
        else AddOwnerFields(columns);
        var sources = columns.AddCollection(x => x.ServerNetSources, "Исходящие правила");
        var targets = columns.AddCollection(x => x.ServerNetTargets, "Входящие правила");
        var external = columns.AddCollection(x => x.ExternalNets, "Внешние правила");
        columns.AddCollection(x => x.UserNetAccesses, "Пользовательские доступы", id: UserAccessColumn).Definition.SettingsObjectType = IpModel.OBJECT_TYPE;
        if (columns.IsCatalog)
        {
            sources.Width(170);
            targets.Width(150);
            external.Width(150);
            AddOwnerFields(columns);
        }
    }

    private static void AddOwnerFields(Columns<IpModel> columns)
    {
        var vm = columns.Add(x => x.VmId).Title("ВМ").Editable(inCatalog: true).CatalogLabel(nameof(VmModel.Name));
        var cluster = columns.Add(x => x.ClusterId).Title("Кластер").Editable(inCatalog: true).CatalogLabel(nameof(Cluster.Name));
        if (!columns.IsCatalog) return;

        void Owner(ColumnBuilder<IpModel, Guid?> column)
        {
            var field = column.Definition.SettingsField;
            column.ValuesChanged(values =>
            {
                if (values[field] is Guid)
                    foreach (var other in OwnerFields.Where(other => other != field)) values.Clear(other);
            });
        }
        Owner(vm);
        Owner(cluster);
        const string hardwareName = nameof(HardwareServer.Hardware) + "." + nameof(HardwareMain.Name);
        void HardwareOwner(ColumnBuilder<IpModel, Guid?> column)
        {
            Owner(column.Editable(false, inCatalog: true).CatalogLabel(hardwareName));
            column.Definition.Visible = false;
        }
        HardwareOwner(columns.Add(x => x.ServerId).Title(HardwareServer.OBJECT_NAME));
        HardwareOwner(columns.Add(x => x.BackupId).Title(HardwareBackup.OBJECT_NAME));
        HardwareOwner(columns.Add(x => x.ShdId).Title(HardwareShd.OBJECT_NAME));
        HardwareOwner(columns.Add(x => x.SanId).Title(HardwareSan.OBJECT_NAME));
        HardwareOwner(columns.Add(x => x.OtherId).Title(HardwareOther.OBJECT_NAME));
    }

    private static void AddCatalogColumns(WebDataService cache, Columns<IpModel> columns, ITableDataSource data)
    {
        var readableOwners = Owners.Where(link => link.OwnerPath.Allows(data)).ToArray();
        var namedOwners = readableOwners.Where(link => link.NamePath().Allows(data)).ToArray();

        string OwnerText(IpModel ip, bool name)
        {
            foreach (var link in name ? namedOwners : readableOwners)
            {
                if (link.Owner(ip) is not { } owner || !data.CanReadCollectionItem(owner)) continue;
                if (!name) return owner.GetObjectName();
                if (link.Hardware is null) return owner.ToString() ?? string.Empty;
                var hardware = link.Hardware(ip);
                return hardware is not null && data.CanReadCollectionItem(hardware) ? hardware.Name : string.Empty;
            }
            return string.Empty;
        }

        columns.AddComputed(EquipmentColumn, ip => OwnerText(ip, name: false), readPaths: [.. Owners.Select(link => link.OwnerPath)])
            .Title("Тип оборудования").Width(200);
        columns.AddComputed(HostColumn, ip => OwnerText(ip, name: true), readPaths: [.. Owners.Select(link => link.NamePath())])
            .Title("Хост").Width(200);

        columns.AddComputed(SubnetColumn, ip => cache.IpSubnets
            .Where(s => s.Start < ip.Value && ip.Value < s.End && data.CanReadCollectionItem(s))
            .MinBy(s => s.End - s.Start)?.Mask ?? "нет",
            readPaths: [new(null, Field(typeof(IpModel), nameof(IpModel.Value)),
                Field(typeof(Subnet), nameof(Subnet.Start)), Field(typeof(Subnet), nameof(Subnet.End)), Field(typeof(Subnet), nameof(Subnet.Mask)))])
            .Title("Подсеть").Width(200);
    }
}
