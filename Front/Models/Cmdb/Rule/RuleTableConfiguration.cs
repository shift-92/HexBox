using DirectoryGroup = Common.Models.Group.Group;
using Common.Models.Vm;
using ItSystemModel = Common.Models.ItSystem.ItSystem;
using VmModel = Common.Models.Vm.Vm;
using Front.Services;
using IpModel = Common.Models.Ip.Ip;
using Common.Models.Ip;
using Common.Interfaces.Models;
using Common.Models.Rule;
using Front.Models.Cmdb.Ip;
using Front.Models.Cmdb.ItSystem;
using Front.UniversalTables.Configuration;
using static Front.UniversalTables.Configuration.ColumnReadRequirement;
using Front.UniversalTables.Drafts;
using Front.UniversalTables.Models;
using Front.UniversalTables.Services;

namespace Front.Models.Cmdb.Rule;

internal sealed record TicketRuleHost(Guid OptionId, EntityKey Key, IModel Owner);

internal static class RuleTableConfiguration
{
    internal static void Register(TableModelRegistry registry)
    {
        registry.Add<RuleNetObject>(RuleNetObject.OBJECT_TYPE, RuleNetObject.OBJECT_NAME, (_, columns) =>
        {
            columns.Add(x => x.Name).Title("Наименование").Width(200).Editable(false, inCatalog: true);
            columns.Add(x => x.Description).Title("Описание").Width(200).Editable(false, inCatalog: true);
            columns.AddCollection(x => x.Subnets, Subnet.TITLE).Width(120);
            columns.AddCollection(x => x.ServerNetSources, "Исходящие правила").Width(170);
            columns.AddCollection(x => x.ServerNetTargets, "Входящие правила").Width(150);
        }, catalogDefault: true, catalogCreate: true, editCatalogFieldSettings: true, catalogMinWidth: 32,
            catalogDelete: new(nameof(RuleNetObject.Name))
            { ConfirmationMessage = "Перед удалением объекта отдельно удалите входящие и исходящие правила и связи с подсетями." });
        registry.Add<RuleNetObjectSubnet>(RuleNetObjectSubnet.OBJECT_TYPE, RuleNetObjectSubnet.OBJECT_NAME, (_, columns) =>
        {
            columns.Add(x => x.SubnetId).Title("Подсеть").Width(200).Editable(false, inCatalog: true).CatalogLabel(nameof(Subnet.Mask));
            columns.Add(x => x.ObjectId).Title("Сетевой объект").Width(200).Editable(false, inCatalog: true).CatalogLabel(nameof(RuleNetObject.Name));
        }, catalogDefault: true, catalogCreate: true, editCatalogFieldSettings: true, catalogMinWidth: 32,
            catalogDelete: new(nameof(RuleNetObjectSubnet.SubnetId), nameof(RuleNetObjectSubnet.ObjectId), nameof(RuleNetObjectSubnet.SubnetId)));
        registry.Add<RuleServerNet>(RuleServerNet.OBJECT_TYPE, RuleServerNet.OBJECT_NAME, (_, columns) =>
        {
            ServerEndpoints(columns.Add(x => x.SourceId).Title("Источник"), columns.Add(x => x.ObjectSourceId).Title("Источник-подсеть"),
                nameof(RuleServerNet.TargetId), nameof(RuleServerNet.ObjectTargetId), columns.Data);
            ServerEndpoints(columns.Add(x => x.TargetId).Title("Назначение"), columns.Add(x => x.ObjectTargetId).Title("Назначение-подсеть"),
                nameof(RuleServerNet.SourceId), nameof(RuleServerNet.ObjectSourceId), columns.Data);
            Ports(columns.Add(x => x.PortType).Width(135), columns.Add(x => x.StartPort).Width(140), columns.Add(x => x.EndPort).Width(140));
            columns.Add(x => x.Description).Title("Описание").Width(400).Editable(inCatalog: true);
            columns.Add(x => x.AccessPermission).Title("Срок доступа").Width(140).Editable(inCatalog: true);
            Front.Components.Shared.RuleTicketHistoryLoader.Configure(columns, RuleServerNet.OBJECT_TYPE);
        }, catalogDefault: true, catalogCreate: true, catalogBulkEdit: true, editCatalogFieldSettings: true, catalogMinWidth: 32,
            catalogDelete: new(nameof(RuleServerNet.Id), nameof(RuleServerNet.SourceId), nameof(RuleServerNet.ObjectSourceId), nameof(RuleServerNet.TargetId), nameof(RuleServerNet.ObjectTargetId))
            { ConfirmationMessage = "Перед удалением записи снимите сетевое правило на оборудовании." });
        registry.Add<RuleExternalNet>(RuleExternalNet.OBJECT_TYPE, RuleExternalNet.OBJECT_NAME, (_, columns) =>
        {
            columns.Add(x => x.Name).Title("Приемник").Width(170).Editable(inCatalog: true);
            if (columns.IsCatalog)
            {
                var showEnd = columns.Data?.CanReadField(typeof(RuleExternalIp), nameof(RuleExternalIp.EndIp)) == true;
                columns.AddCollection(x => x.Ips, "IP адреса приемника", format: ips => string.Join(", ", ips.Select(ip =>
                    showEnd && !string.IsNullOrEmpty(ip.EndIp) ? $"{ip.Ip}-{ip.EndIp}" : ip.Ip)),
                    canRead: [Field(typeof(RuleExternalIp), nameof(RuleExternalIp.Ip))]).Width(130);
            }
            else columns.Add(x => x.Ips).Title("IP адреса приемника");
            Ports(columns.Add(x => x.PortType).Width(170), columns.Add(x => x.StartPort).Width(170), columns.Add(x => x.EndPort).Width(170));
            var source = columns.Add(x => x.IpId).Title("Источник").Editable(inCatalog: true).Width(170).CatalogLabel(nameof(IpModel.Address));
            if (columns.Data?.Context.Mode == TableMode.Ticket)
                source.Predict<object>((_, candidate) => CanChooseEndpoint(columns.Data, candidate, RuleExternalNet.OBJECT_TYPE));
            columns.Add(x => x.Port).Title("Порт источника").Width(170).Editable(inCatalog: true);
            Front.Components.Shared.RuleTicketHistoryLoader.Configure(columns, RuleExternalNet.OBJECT_TYPE);
        }, catalogDefault: true, catalogCreate: true, catalogBulkEdit: true, editCatalogFieldSettings: true, catalogMinWidth: 32,
            catalogDelete: new(nameof(RuleExternalNet.Name), nameof(RuleExternalNet.IpId))
            { ConfirmationMessage = "Перед удалением записи снимите правило на оборудовании и отдельно удалите адреса получателя из CMDB." });
        registry.Add<RuleExternalIp>(RuleExternalIp.OBJECT_TYPE, RuleExternalIp.OBJECT_NAME, (_, columns) =>
        {
            columns.Add(x => x.RuleId).Title("Правило").Width(170).Editable(inCatalog: true).CatalogLabel(nameof(RuleExternalNet.Name));
            columns.Add(x => x.Ip).Title("IP").Width(170).Editable(inCatalog: true).ValuesChanged(OrderAddresses);
            columns.Add(x => x.EndIp).Title("Конец диапазона").Width(170).Editable(inCatalog: true).ValuesChanged(OrderAddresses);
        }, catalogDefault: true, catalogCreate: true, catalogBulkEdit: true, editCatalogFieldSettings: true, catalogMinWidth: 32,
            catalogDelete: new(nameof(RuleExternalIp.Ip), nameof(RuleExternalIp.RuleId))
            { ConfirmationMessage = "Перед удалением записи снимите доступ для этого адреса или диапазона на оборудовании." });
        registry.Add<RuleUserNet>(RuleUserNet.OBJECT_TYPE, RuleUserNet.OBJECT_NAME, (services, columns) =>
        {
            columns.Add(x => x.ItSystemId).Title("ИТ-система").Width(170).Editable(false, onCatalogCreate: true).CatalogLabel(nameof(ItSystemModel.Name));
            var group = columns.Add(x => x.GroupId).Title("Группа").Width(170).Editable(false, onCatalogCreate: true).Reference<DirectoryGroup>(row => columns.IsCatalog ? row.Group :
                    columns.Data?.ResolveReference(typeof(DirectoryGroup), row.GroupId)?.Item as DirectoryGroup).CatalogLabel(nameof(DirectoryGroup.Name));
            group.Definition.FormEditable = true;
            if (columns.IsCatalog) columns.AddCollection(x => x.UserNetAccesses, "Доступы");
            else columns.Add(x => x.UserNetAccesses).Title("Доступы").Definition.FormVisible = false;
        }, catalogDefault: true, catalogCreate: true, editCatalogFieldSettings: true, catalogMinWidth: 32,
            catalogDelete: new(nameof(RuleUserNet.GroupId), nameof(RuleUserNet.ItSystemId), nameof(RuleUserNet.GroupId))
            { ConfirmationMessage = "Перед удалением записи снимите доступы на оборудовании и отдельно удалите пользовательские доступы из CMDB." });
        registry.Add<RuleUserNetAccess>(RuleUserNetAccess.OBJECT_TYPE, RuleUserNetAccess.OBJECT_NAME, (services, columns) =>
        {
            const string ipField = nameof(RuleUserNetAccess.IpId);
            const string ruleField = nameof(RuleUserNetAccess.UserNetId);
            var data = columns.Data;
            var editingInCatalog = data is { Context.IsCatalog: true, IsCatalogCreation: false };
            columns.Add(x => x.IpId).Title("IP адрес").Width(170).Editable(inCatalog: true).CatalogLabel(nameof(IpModel.Address))
                .Predict<object>((draft, candidate) => CanChooseEndpoint(data, candidate, RuleUserNetAccess.OBJECT_TYPE) &&
                    ((!editingInCatalog && !draft.IsFixed(ruleField)) || draft.GetValue(ruleField) is Guid ruleId &&
                    data?.FindReadableItem(typeof(RuleUserNet), ruleId) is RuleUserNet rule && MatchesSystem(data, candidate, rule)))
                .ValuesChanged(values =>
                {
                    if (editingInCatalog || values.IsFixed(ruleField)) return;
                    if (data?.Context.Mode == TableMode.Ticket && values[ipField] is Guid id && id != Guid.Empty) return;
                    values.Clear(ruleField);
                });
            columns.Add(x => x.UserNetId).Title("Правило").Width(170).Editable(inCatalog: true)
                .CatalogLabel<RuleUserNet>((rule, canRead) => canRead(nameof(rule.GroupId)) &&
                    data?.CanReadField(typeof(DirectoryGroup), nameof(DirectoryGroup.Name)) == true && services.GetRequiredService<WebDataService>().RuleGroup(rule.GroupId) is { } group &&
                    data.CanReadCollectionItem(group) ? group.Name : null)
                .Disabled(draft => draft.GetValue(ipField) is not Guid ipId || ipId == Guid.Empty)
                .Predict<RuleUserNet>((draft, rule) => draft.GetValue(ipField) is Guid ipId &&
                    data is not null && (data.Context.Mode == TableMode.Ticket ? data.ResolveReference(typeof(IpModel), ipId)?.Item :
                        data.FindReadableItem(typeof(IpModel), ipId)) is { } candidate && MatchesSystem(data, candidate, rule));
            Ports(columns.Add(x => x.PortType), columns.Add(x => x.StartPort), columns.Add(x => x.EndPort));
            columns.Add(x => x.Description).Title("Описание").Editable(inCatalog: true);
            columns.Add(x => x.AccessPermission).Title("Срок доступа").Editable(inCatalog: true);
            Front.Components.Shared.RuleTicketHistoryLoader.Configure(columns, RuleUserNetAccess.OBJECT_TYPE);
        }, catalogDefault: true, catalogCreate: true, catalogBulkEdit: true, editCatalogFieldSettings: true, catalogMinWidth: 32,
            catalogDelete: new(nameof(RuleUserNetAccess.Id), nameof(RuleUserNetAccess.UserNetId), nameof(RuleUserNetAccess.IpId))
            { ConfirmationMessage = "Перед удалением записи снимите пользовательский доступ на оборудовании." });
    }

    private static bool MatchesSystem(ITableDataSource data, object candidate, RuleUserNet rule)
    {
        if (rule.ItSystemId == Guid.Empty || !data.CanReadField(typeof(RuleUserNet), nameof(RuleUserNet.ItSystemId))) return false;
        if (candidate is TicketRuleHost host) return host.Owner switch
        {
            VmModel server => data.CanReadField(typeof(VmModel), nameof(server.ItSystemId)) && server.ItSystemId == rule.ItSystemId,
            Cluster owner => data.CanReadField(typeof(Cluster), nameof(owner.ItSystemId)) && owner.ItSystemId == rule.ItSystemId,
            _ => false
        };
        if (candidate is not IpModel ip) return false;
        if (ip.VmId is Guid vmId && data.CanReadField(typeof(IpModel), nameof(IpModel.VmId)) &&
            data.CanReadField(typeof(VmModel), nameof(VmModel.ItSystemId)) && data.FindReadableItem(typeof(VmModel), vmId) is VmModel vm)
            return rule.ItSystemId == vm.ItSystemId;
        return ip.ClusterId is Guid clusterId && data.CanReadField(typeof(IpModel), nameof(IpModel.ClusterId)) &&
            data.CanReadField(typeof(Cluster), nameof(Cluster.ItSystemId)) &&
            data.FindReadableItem(typeof(Cluster), clusterId) is Cluster cluster && rule.ItSystemId == cluster.ItSystemId;
    }

    private static bool CanChooseEndpoint(ITableDataSource? data, object candidate, string ruleType)
    {
        if (candidate is TicketRuleHost pending)
        {
            var host = new TableKey(pending.Key.Type, pending.Key.Id);
            return data is CompositeTableDataSource { Context.Mode: TableMode.Ticket } session && session.IsActiveTicketRow(host) &&
                DeferredRuleIp.AllowsHost(ruleType, session.GetRowState(host).IsAdded);
        }
        return candidate is IpModel ip && (ruleType == RuleServerNet.OBJECT_TYPE || data?.Context.Mode != TableMode.Ticket ||
            data is CompositeTableDataSource ticket && ticket.IsActiveTicketRow(new(IpModel.OBJECT_TYPE, ip.Id)));
    }

    private static bool IsLocalEndpoint(CompositeTableDataSource ticket, Guid id) =>
        ticket.AdditionalReference(typeof(IpModel), id)?.Item is TicketRuleHost host
            ? ticket.IsActiveTicketRow(new(host.Key.Type, host.Key.Id))
            : ticket.IsActiveTicketRow(new(IpModel.OBJECT_TYPE, id));

    private static void ServerEndpoints(ColumnBuilder<RuleServerNet, Guid?> ip, ColumnBuilder<RuleServerNet, Guid?> subnet,
        string oppositeIp, string oppositeSubnet, ITableDataSource? data)
    {
        var ipField = ip.Definition.Id;
        var subnetField = subnet.Definition.Id;
        ip.Width(170).Editable(inCatalog: true).CatalogLabel(nameof(IpModel.Address))
            .Disabled(draft => draft.IsFixed(subnetField))
            .ValuesChanged(values => { if (values[ipField] is Guid) values.Clear(subnetField); });
        subnet.Width(170).Editable(inCatalog: true).CatalogLabel(nameof(RuleNetObject.Name))
            .Disabled(draft => draft.IsFixed(ipField))
            .ValuesChanged(values => { if (values[subnetField] is Guid) values.Clear(ipField); });

        bool AllowsSide(FormDraft draft, Guid? candidateIp)
        {
            if (data is not CompositeTableDataSource { Context.Mode: TableMode.Ticket } ticket) return true;
            if (candidateIp is Guid id && IsLocalEndpoint(ticket, id)) return true;
            return draft.GetValue(oppositeIp) is Guid other ? IsLocalEndpoint(ticket, other) : draft.GetValue(oppositeSubnet) is null;
        }

        ip.Predict<object>((draft, candidate) =>
        {
            if (!CanChooseEndpoint(data, candidate, RuleServerNet.OBJECT_TYPE)) return false;
            var id = candidate is TicketRuleHost host ? host.OptionId : ((IpModel)candidate).Id;
            return !Equals(draft.GetValue(oppositeIp), id) && AllowsSide(draft, id);
        });
        subnet.Predict<RuleNetObject>((draft, candidate) => !Equals(draft.GetValue(oppositeSubnet), candidate.Id) && AllowsSide(draft, null));
    }

    private static void Ports<T>(ColumnBuilder<T, EnumPortType> protocol, ColumnBuilder<T, int?> start, ColumnBuilder<T, int?> end) where T : class, IModel
    {
        var startId = start.Definition.Id;
        var endId = end.Definition.Id;
        bool Icmp(FormDraft draft) => Equals(draft.DependencyValue(protocol.Definition.Id), EnumPortType.ICMP);
        void Order(FieldChanges values)
        {
            var first = (int?)values.DependencyValue(startId);
            var last = (int?)values.DependencyValue(endId);
            if (values.DependencyValue(protocol.Definition.Id) is not EnumPortType portType) return;
            var range = RuleRanges.Ports(portType, first, last);
            if (range.Start != first) values[startId] = range.Start;
            if (range.End != last) values[endId] = range.End;
        }
        protocol.Title("Тип порта").Editable(inCatalog: true).ValuesChanged(values =>
        {
            if (Equals(values[protocol.Definition.Id], EnumPortType.ICMP))
            {
                values.Clear(startId);
                values.Clear(endId);
            }
            else Order(values);
        });
        start.Title("Начало диапазона").Editable(inCatalog: true).Disabled(Icmp).ValuesChanged(Order);
        end.Title("Конец диапазона").Editable(inCatalog: true).Disabled(draft => Icmp(draft) || draft.DependencyValue(startId) is null).ValuesChanged(Order);
    }

    private static void OrderAddresses(FieldChanges values)
    {
        const string first = nameof(RuleExternalIp.Ip);
        const string last = nameof(RuleExternalIp.EndIp);
        if (values.DependencyValue(first) is string start && values.DependencyValue(last) is string end && RuleRanges.AddressesReversed(start, end))
            (values[first], values[last]) = (end, start);
    }
}
