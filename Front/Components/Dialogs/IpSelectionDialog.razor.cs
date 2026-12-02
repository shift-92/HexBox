using IpModel = Common.Models.Ip.Ip;
using Common.Models.Ip;
using System.Text.Json;
using Front.Models.Cmdb.Ip;
using Front.Services;
using Front.UniversalTables.Models;
using Front.UniversalTables.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using MudBlazor;

namespace Front.Components.Dialogs;

public partial class IpSelectionDialog : IDisposable
{
    [Parameter, EditorRequired] public WorkspaceController Workspace { get; set; } = default!;
    [Parameter, EditorRequired] public Guid WindowId { get; set; }
    [Parameter, EditorRequired] public TableKey Parent { get; set; }
    [Parameter, EditorRequired] public string ParentField { get; set; } = default!;
    [Parameter] public ITableDataSource? OwnerData { get; set; }
    [Parameter] public bool ReadOnly { get; set; }
    [Inject] private WebDataService Cache { get; set; } = default!;
    [Inject] private CurrentUserService User { get; set; } = default!;
    [Inject] private CommandDispatcher Dispatcher { get; set; } = default!;
    [Inject] private BackService Back { get; set; } = default!;
    [Inject] private TableModelRegistry Registry { get; set; } = default!;
    [Inject] private IServiceProvider Services { get; set; } = default!;
    [Inject] private IDialogService Dialogs { get; set; } = default!;
    [Inject] private ISnackbar Snack { get; set; } = default!;
    [Inject] private IJSRuntime Js { get; set; } = default!;

    private ITableDataSource Data => OwnerData ?? Workspace.Data;
    private bool IsTicket => Data.Context.Mode == TableMode.Ticket;
    private IpCollectionAccess Access => new(Data, User, Cache.Meta.MetaData.GetValueOrDefault(IpModel.OBJECT_TYPE), ParentField);
    private bool CanRead(string field) => Access.CanRead(field);
    private bool Writable => !ReadOnly &&
        (Data.Context.IsCatalog ? Data.Rows(Registry.Get(Parent.ObjectType).Type).OfType<Common.Interfaces.Models.IModel>().Any(p => p.Id == Parent.Id) : Data.CanEdit(Parent));
    private bool CanAdd => Writable && Access.CanAdd;
    private bool CanReplace => Writable && Access.CanReplace;
    private bool CanRemove => Writable && Access.CanRemove;
    private bool CanRestore => IsTicket && CanRemove;
    private bool Pending => IsTicket ? Dispatcher.IsBlocked(Data.Context.OperationScope(Parent)) : Data.Context.IsCatalog &&
        Dispatcher.Pending.Any(p => p.Command.Context == Data.Context && p.Command.Request.Deserialize<EditRequest>(TableJson.Options) is { } edit &&
            edit.Root.ObjectType == IpModel.OBJECT_TYPE && (edit.ExpectedParents?.GetValueOrDefault(ParentField) == Parent.Id ||
            (edit.Kind == ChangeKind.Add && edit.FixedValues.TryGetValue(ParentField, out var owner) && owner.GetGuid() == Parent.Id)));
    private bool ReplacingInCatalog => Data.Context.IsCatalog && _replacement is not null;
    private bool CanChoose => !_busy && !Pending && (ReplacingInCatalog || _typeId != Guid.Empty) && (_replacement == null ? CanAdd : CanReplace);

    private Vrf? _vrf;
    private Subnet? _subnet;
    private Guid _typeId;
    private int _limit = 100;
    private string? _search, _assignedSearch, _error, _dragAddress;
    private IpModel? _replacement, _dragIp;
    private string? _originalAddress;
    private bool _busy;
    private bool ShowVrf => !Data.Context.IsCatalog || (Data.CanReadField(typeof(Vrf), nameof(Vrf.Name)) && Data.CanReadField(typeof(Subnet), nameof(Subnet.VrfId)));
    private IEnumerable<ReferenceOption> IpTypes
    {
        get
        {
            if (!Data.CanReadCollectionField(typeof(IpType), nameof(IpType.Name))) return [];
            return Data.Context.IsCatalog
                ? Cache.GetList<IpType>(User).Select(type => new ReferenceOption(type.Id, type.Name))
                : Data.ReferenceOptions(typeof(IpType));
        }
    }
    private IEnumerable<Subnet> Subnets => Cache.IpSubnets.Where(s => s.Status == EnumSubnetStatus.Active && (_vrf == null || s.VrfId == _vrf.Id) &&
        (!Data.Context.IsCatalog || Data.CanReadCollectionItem(s)));

    protected override void OnInitialized()
    {
        _typeId = IpTypes.FirstOrDefault()?.Id ?? Guid.Empty;
        Data.Invalidated += Invalidated;
        Cache.WebDataEvent += CacheChanged;
    }

    private ReferenceOption VrfOption(Vrf vrf) => new(vrf.Id, vrf.Name) { Description = !Data.Context.IsCatalog && Cache.CanReadField(vrf, nameof(vrf.Description), User) ? vrf.ToDescription() : null };
    private ReferenceOption SubnetOption(Subnet subnet) => new(subnet.Id, subnet.Mask) { Description = !Data.Context.IsCatalog && Cache.CanReadField(subnet, nameof(subnet.Description), User) ? subnet.ToDescription() : null };
    private IEnumerable<ReferenceOption> VrfOptions() => Cache.IpVrfs.Where(v => (!Data.Context.IsCatalog || Data.CanReadCollectionItem(v)) &&
        v.Subnets.Any(s => s.Status == EnumSubnetStatus.Active && (!Data.Context.IsCatalog || Data.CanReadCollectionItem(s)))).Select(VrfOption);
    private IEnumerable<ReferenceOption> SubnetOptions() => Subnets.Select(SubnetOption);

    private void ChangeVrf(ReferenceOption? option)
    {
        _vrf = Cache.IpVrfs.FirstOrDefault(v => v.Id == option?.Id);
        _subnet = Subnets.FirstOrDefault();
        _limit = 100;
    }

    private void ChangeSubnet(ReferenceOption? option)
    {
        _subnet = Subnets.FirstOrDefault(s => s.Id == option?.Id);
        if (_subnet != null && ShowVrf) _vrf = _subnet.Vrf;
        _limit = 100;
    }

    private List<string> Available(Subnet subnet)
    {
        var selected = IsTicket ? Data.Rows(typeof(IpModel)).Cast<IpModel>().Select(ip => ip.Address).ToHashSet() : [];
        return subnet.GetFreeIpAddresses(Cache).Where(ip => !selected.Contains(ip) && ip.Contains(_search ?? "")).Take(_limit + 1).ToList();
    }

    private IEnumerable<IpModel> Assigned()
    {
        if (!CanRead(ParentField) || !CanRead(nameof(IpModel.Address))) return [];
        var rows = Data.Context.IsCatalog ? Cache.GetList<IpModel>(User) : Data.Rows(typeof(IpModel)).Cast<IpModel>();
        var assigned = rows.Where<IpModel>(CollectionRelations.FixedFilter(typeof(IpModel), ParentField, Parent.Id));
        return Data.Context.IsCatalog ? assigned
            : assigned.Where(ip => ip.Address.Contains(_assignedSearch ?? "")).OrderBy(ip => ip.Address, StringComparer.Ordinal);
    }

    private bool IsDeleted(IpModel ip) => IsTicket && Data.GetRowState(new(IpModel.OBJECT_TYPE, ip.Id)).IsDeleted;
    private string? TypeName(IpModel ip) => IpTypes.FirstOrDefault(type => type.Id == ip.TypeId)?.Label;
    private Task Copy(IpModel ip) => Helper.ClipboardCopy(Snack, Js, ip.Address);
    private void ShowMore() => _limit += 100;
    private void SelectReplacement(IpModel ip)
    {
        _replacement = ip;
        _originalAddress = ip.Address;
        if (!Data.Context.IsCatalog) _typeId = ip.TypeId;
        _error = null;
    }
    private void CancelReplacement() { _replacement = null; _originalAddress = null; }
    private void Close() => Workspace.Close(WindowId);
    private void ClearDrag() { _dragIp = null; _dragAddress = null; }
    private Task DropAdd() => _dragAddress is string address ? Choose(address) : Task.CompletedTask;
    private void DropRemove()
    {
        if (_dragIp is IpModel ip && CanRemove) SelectDeletion(ip, false);
    }

    private void SelectDeletion(IpModel ip, bool restore)
    {
        if (_busy || Pending || (restore ? !CanRestore : !CanRemove)) return;
        ClearDrag();
        CancelReplacement();
        if (Data.Context.IsCatalog)
        {
            if (!Assigned().Contains(ip)) return;
            var filter = CollectionRelations.FixedFilter(typeof(IpModel), ParentField, Parent.Id);
            var source = new CatalogTableData<IpModel>(Cache, User, Registry, Services, row => row.Id == ip.Id && filter(row));
            if (source.DeletionTarget(ip) is { } target) Workspace.OpenDeletion(target.Row, target: target, source: source);
            return;
        }
        Workspace.OpenDeletion(new(IpModel.OBJECT_TYPE, ip.Id), restore);
    }

    private async Task Choose(string address)
    {
        if (!CanChoose) return;
        if (!ReplacingInCatalog && !IpTypes.Any(t => t.Id == _typeId)) return;
        if (Data.Context.IsCatalog && (_subnet is null || !Subnets.Contains(_subnet))) return;
        ClearDrag();
        var source = _replacement;
        if (source != null)
        {
            var original = _originalAddress!;
            var message = $"Заменить {original} на {address}?";
            if (Data.Context.IsCatalog)
            {
                if (source.ServerNetTargets.Count > 0 || source.ServerNetSources.Count > 0 || source.ExternalNets.Count > 0 || source.UserNetAccesses.Count > 0)
                    message += " У этого IP есть связанные правила. Они сохранят связь с записью IP после замены адреса.";
            }
            else message += $" Входящих правил — {source.ServerNetTargets.Count}, исходящих — {source.ServerNetSources.Count}, внешних — {source.ExternalNets.Count}, пользовательских — {source.UserNetAccesses.Count}.";
            var title = Data.Context.IsCatalog ? Workspace.Windows.FirstOrDefault(w => w.Id == WindowId)?.Title : null;
            if (await Dialogs.ShowMessageBoxAsync(title ?? "Замена IP", message, yesText: "Заменить", cancelText: "Отмена") != true) return;
            if (!CanChoose || _replacement != source) return;
            if (!Assigned().Any(ip => ip.Id == source.Id && ip.Address == original && !IsDeleted(ip)))
            {
                CancelReplacement();
                SetError("Адрес или его владелец изменился. Выберите запись заново.");
                return;
            }
            if (Data.Context.IsCatalog)
            {
                await Save(ChangeKind.Edit, source.Id, [Field(nameof(IpModel.Address), address) with { OriginalValue = JsonSerializer.SerializeToElement(original) }]);
                return;
            }
        }
        await Save(source == null ? ChangeKind.Add : ChangeKind.Edit, source?.Id ?? Guid.NewGuid(),
            [Field(nameof(IpModel.Address), address), Field(nameof(IpModel.TypeId), _typeId)]);
    }

    private static FieldChange Field<T>(string property, T value) => new(property, [new(property)], JsonSerializer.SerializeToElement(value));

    private async Task Save(ChangeKind kind, Guid id, List<FieldChange> fields)
    {
        _busy = true;
        Workspace.SetBusy(WindowId, true);
        _error = null;
        try
        {
            if (IsTicket || Data.Context.IsCatalog)
            {
                Dictionary<string, JsonElement> fixedValues = [];
                if (kind == ChangeKind.Add) fixedValues.Add(ParentField, JsonSerializer.SerializeToElement(Parent.Id));
                var request = new EditRequest(kind, new(IpModel.OBJECT_TYPE, id), null, fields, [], fixedValues)
                {
                    ExpectedParents = Data.Context.IsCatalog && kind == ChangeKind.Edit ? new Dictionary<string, Guid?> { [ParentField] = Parent.Id } : null
                };
                var command = CommandEnvelope.Create(Data.Context, request);
                var result = await Dispatcher.SendAsync(command, TimeSpan.FromSeconds(30));
                if (result.Status is DispatchStatus.Unknown or DispatchStatus.Rejected)
                {
                    SetError(result.Message ?? "Не удалось подтвердить изменение IP.", result.ActionId);
                    return;
                }
            }
            else
            {
                if (kind == ChangeKind.Add) fields.Add(Field(ParentField, Parent.Id));
                var patch = JsonSerializer.Serialize(fields.Select(f => new { op = kind == ChangeKind.Add ? "add" : "replace", path = "/" + f.ColumnId, value = f.Value }));
                await Back.Action(IpModel.OBJECT_TYPE, patch, kind == ChangeKind.Add ? null : id);
            }
            CancelReplacement();
        }
        catch (Exception ex) { SetError(ex.Message); }
        finally
        {
            _busy = false;
            Workspace.SetBusy(WindowId, false);
        }
    }

    private void SetError(string message, Guid? actionId = null)
    {
        _error = message;
        Data.EventLog?.AddError(message, actionId);
    }

    private void Invalidated(DataInvalidation change) => _ = InvokeAsync(StateHasChanged);
    private Task CacheChanged(string type, Guid sessionId, Guid userId, EventHubService.Operation operation, string? message)
        => type is IpModel.OBJECT_TYPE or Subnet.OBJECT_TYPE or Vrf.OBJECT_TYPE or IpType.OBJECT_TYPE
            ? InvokeAsync(StateHasChanged) : Task.CompletedTask;

    public void Dispose()
    {
        Cache.WebDataEvent -= CacheChanged;
        Data.Invalidated -= Invalidated;
    }
}
