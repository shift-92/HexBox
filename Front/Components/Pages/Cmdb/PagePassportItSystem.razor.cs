using Common.Models.Team;
using Common.Models.ItSystem;
using TeamModel = Common.Models.Team.Team;
using DirectoryUser = Common.Models.User.User;
using Common.Models.Vm;
using ItSystemModel = Common.Models.ItSystem.ItSystem;
using VmModel = Common.Models.Vm.Vm;
using Common.Models.Ip;
using Common.Models.Rule;
using IpModel = Common.Models.Ip.Ip;
using Front.Components.Dialogs;
using Front.Models;
using Front.Models.Cmdb.Ip;
using Front.Models.Cmdb.ItSystem;
using Front.Services;
using Front.Services.Ticket;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using MudBlazor;
using Front.UniversalTables.Configuration;
using Front.UniversalTables.Models;
using Front.UniversalTables.Services;

namespace Front.Components.Pages.Cmdb;

[Authorize]
[Route("types/ItSystem/{ItSystemId:guid}")]
public partial class PagePassportItSystem : ComponentBase, IAsyncDisposable
{
    [Inject] WebDataService WebData { get; set; } = default!;

    [Inject] BackService Back { get; set; } = default!;

    [Inject] IConfiguration Configuration { get; set; } = default!;

    [Inject] IDialogService DialogService { get; set; } = default!;

    [Inject] ISnackbar Snack { get; set; } = default!;

    [Inject] IJSRuntime Js { get; set; } = default!;

    [Inject] CurrentUserService CurrentUser { get; set; } = default!;

    [Inject] UserService UserService { get; set; } = default!;

    [Inject] NavigationManager Navigate { get; set; } = default!;

    [Inject] TicketEditor Editor { get; set; } = default!;

    [Inject] TableModelRegistry Registry { get; set; } = default!;

    [Inject] DraftFactory Drafts { get; set; } = default!;

    [Inject] ITableLayoutStore LayoutStore { get; set; } = default!;

    [Inject] TableQueryUrl QueryUrl { get; set; } = default!;


    [Parameter] public Guid ItSystemId { get; set; }

    [Parameter][SupplyParameterFromQuery(Name = "ticket")] public Guid? TicketId { get; set; }

    [Parameter][SupplyParameterFromQuery(Name = "tab")] public string? Tab { get; set; }

    [SupplyParameterFromQuery(Name = "list")] public string? ListQuery { get; set; }
    private string SystemListUrl => string.IsNullOrEmpty(ListQuery) ? "/types/ItSystem" : "/types/ItSystem?" + ListQuery;

    // Паспорт, серверы, сетевые взаимодействия, внешние взаимодействия, доступ, кластеры, журнал.
    private static readonly int[] InnerTabCounts = [7, 6, 0, 2, 2, 4, 2];
    private readonly int[] _innerTabs = new int[InnerTabCounts.Length];
    private int _activeTab;

    private CompositeTableDataSource? _liveData;
    private string PassportTitle
    {
        get
        {
            var data = _ticket?.Data ?? _liveData;
            var row = data?.Rows(typeof(ItSystemModel)).OfType<ItSystemModel>().FirstOrDefault(system => system.Id == ItSystemId);
            var name = row is not null && WebData.CanReadField(row, nameof(ItSystemModel.Name), CurrentUser) ? row.Name : null;
            return string.IsNullOrWhiteSpace(name) ? "Паспорт ИТ-системы" : $"Паспорт ИТ-системы · {name}";
        }
    }
    private PassportAssignmentTables? _assignments;
    private bool _changedOnly;

    private bool _lookupComplete;

    private bool _isRender;
    private string? _loadingMessage;

    private string? _jiraUrl;

    private ElementReference _buttonsContainer;

    private IJSObjectReference? _module;

    private TicketSession? _ticket;

    private WorkspaceController? _workspace;

    private CancellationTokenSource _request = new();

    private bool _changingStatus;
    private int _refreshCount;
    private bool ActionsDisabled => _changingStatus || _loadingMessage is not null || _refreshCount > 0;

    private WebDataService.TicketEventHandler? _ticketEvent;

    private readonly string _tableHeight = "calc(100vh - 208px)";

    private readonly string _tableParentHeight = "calc(100vh - 170px)";

    private Guid? _hasTicket;
    private long _activeLookup;
    private long _schemaCleanupRevision;
    private string? _accessVersion;

    private bool _readOnly => _ticket?.Status switch
    {
        EnumTicketStatus.Project => false,
        EnumTicketStatus.InWork => _ticket.Statuses.LastOrDefault()?.UserId != CurrentUser.UserId,
        _ => true
    };


    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (firstRender)
        {
            _jiraUrl = Configuration["Jira:Url"]?.TrimEnd('/');
            _isRender = true;
            StateHasChanged();

            try
            {
                _module = await Js.InvokeAsync<IJSObjectReference>("import", "./js/responsive-button.js");
                await _module.InvokeVoidAsync("observe", _buttonsContainer);
            }
            catch (JSDisconnectedException) { }
        }
    }

    private (Guid SystemId, Guid? TicketId)? _loadedRoute;
    private string? _lastTab;

    protected override Task OnParametersSetAsync()
    {
        var route = (ItSystemId, TicketId);
        if (_loadedRoute != route || _lastTab != Tab)
        {
            if (_loadedRoute != route) Array.Clear(_innerTabs);
            var tabCount = TicketId.HasValue ? InnerTabCounts.Length : InnerTabCounts.Length - 1;
            var path = Tab?.Split('.', 2);
            var validTab = TryReadTabIndex(path?[0], tabCount, out _activeTab);
            var inner = validTab && path is { Length: 2 } ? path[1] : null;
            TryReadTabIndex(inner, InnerTabCounts[_activeTab], out _innerTabs[_activeTab]);
            _lastTab = Tab;
        }
        if (_loadedRoute == route) return Task.CompletedTask;
        _loadedRoute = route;
        return LoadAsync();
    }

    private static bool TryReadTabIndex(string? value, int count, out int index)
    {
        if (int.TryParse(value, out index) && index >= 0 && index < count) return true;
        index = 0;
        return false;
    }

    private void WriteTab()
    {
        var inner = _innerTabs[_activeTab];
        var path = inner == 0 ? _activeTab.ToString() : $"{_activeTab}.{inner}";
        QueryUrl.WriteParameters(new Dictionary<string, object?> { ["tab"] = path });
    }

    protected override void OnInitialized() => WebData.WebDataEvent += LiveDataChanged;

    private Task LiveDataChanged(string type, Guid sessionId, Guid userId, EventHubService.Operation operation, string? message)
    {
        if (operation == EventHubService.Operation.NotChange) return Task.CompletedTask;
        var passportTypes = WebData.GetCache(typeof(ItSystemModel)).EventTypes;
        var passportChanged = passportTypes.Contains(type, StringComparer.OrdinalIgnoreCase);
        var externalChanged = WebData.GetData().TryGetValue(type, out var catalog) && LiveTableData.IsExternalReference(catalog.Type);
        var accessChanged = RoleAccessPolicy.Events.Contains(type);
        var assignmentsChanged = accessChanged || PassportAssignmentTables.AssignmentTypes.Contains(type) ||
            type == ItSystemModel.OBJECT_TYPE || type == DirectoryUser.OBJECT_TYPE || type == TeamModel.OBJECT_TYPE;
        if (!passportChanged && !assignmentsChanged && !externalChanged) return Task.CompletedTask;
        return InvokeAsync(async () =>
        {
            if (accessChanged && _ticket is not null) await RefreshTicketAsync(_request.Token);
            if (passportChanged || externalChanged || accessChanged) _liveData?.PublishInvalidation(new(passportTypes.Append(type).ToHashSet(), 0));
            if (_ticket is { } ticket && (externalChanged || passportChanged || accessChanged))
            {
                ticket.RefreshChangeLabels();
                if (externalChanged) ticket.Data.PublishInvalidation(new(new HashSet<string> { type }, ticket.Sequence));
                else StateHasChanged();
            }
            if (!assignmentsChanged || _workspace is null || _assignments is null) return;
            if (accessChanged) _assignments = new(Registry, CurrentUser.UserId, _ticket?.EventLog);
            RefreshAssignments();
            StateHasChanged();
        });
    }

    private async Task LoadAsync()
    {
        _request.Cancel();
        _request.Dispose();
        _request = new();
        var ct = _request.Token;
        _ticket?.Data.Invalidated -= SessionUpdated;
        DisposeTicketEvent();
        _ticket = null;
        _hasTicket = null;
        _liveData = null;
        _assignments = null;
        _changedOnly = false;
        _workspace = null;
        //_error = null;
        //_syncWarning = null;
        _changingStatus = false;
        _refreshCount = 0;
        _lookupComplete = false;
        _loadingMessage = TicketId.HasValue ? "Открывается заявка…" : "Загружается паспорт…";
        if (!RendererInfo.IsInteractive) return;
        try
        {
            if (ItSystemId == Guid.Empty) throw new InvalidOperationException("Не указана ИТ-система.");
            var ready = false;
            var refreshPending = false;
            _ticketEvent = (ticketId, objectId, status) => InvokeAsync(async () =>
            {
                if (ct.IsCancellationRequested || objectId != ItSystemId) return;
                if (TicketId.HasValue && TicketId != ticketId)
                {
                    if (status is EnumTicketStatus.Completed or EnumTicketStatus.NotCompleted &&
                        _ticket?.Status is EnumTicketStatus.Completed or EnumTicketStatus.NotCompleted)
                    {
                        _schemaCleanupRevision++;
                        StateHasChanged();
                    }
                    return;
                }
                if (ready) await TicketEvent(ticketId, status, ct);
                else refreshPending = true;
            });
            WebData.TicketEvent += _ticketEvent;
            if (TicketId is not Guid id)
            {
                var active = await Editor.CreateAsync(ItSystemId, false, ct);
                ct.ThrowIfCancellationRequested();
                _hasTicket = active;
                _liveData = LiveTableData.Create(WebData, CurrentUser, ItSystemId, Registry);
                _workspace = new(Registry, Drafts, _liveData);
                _lookupComplete = true;
            }
            else
            {
                var opened = await Editor.OpenAsync(ItSystemId, id, ct);
                ct.ThrowIfCancellationRequested();
                _ticket = opened;
                _accessVersion = opened.AccessVersion;
                _ticket.Data.Invalidated += SessionUpdated;
                _workspace = new(Registry, Drafts, _ticket.Data);
            }
            _assignments = new(Registry, CurrentUser.UserId, _ticket?.EventLog);
            RefreshAssignments();
            ready = true;
            if (refreshPending) await RefreshTicketAsync(ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { }
        catch (HttpRequestException e) when (e.StatusCode == System.Net.HttpStatusCode.Forbidden && !ct.IsCancellationRequested)
        {
            DisposeTicketEvent();
            Snack.Add("Нет доступа к паспорту этой ИТ-системы.", Severity.Error);
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            DisposeTicketEvent();
            ShowTicketError(ex);
        }
        finally
        {
            if (!ct.IsCancellationRequested) _loadingMessage = null;
        }
    }

    private async Task CreateProject()
    {
        if (_hasTicket.HasValue || ActionsDisabled) return;
        var ct = _request.Token;
        _loadingMessage = "Создаётся проект…";
        try
        {
            var ticketId = await Editor.CreateAsync(ItSystemId, true, ct) ?? throw new InvalidOperationException("Сервер не вернул номер созданного проекта.");
            if (ct.IsCancellationRequested) return;
            _hasTicket = ticketId;
            Navigate.NavigateTo(Navigate.GetUriWithQueryParameter("ticket", ticketId), replace: true);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            ShowTicketError(ex);
        }
        finally
        {
            if (!ct.IsCancellationRequested) _loadingMessage = null;
        }
    }

    private async Task ChangeStatus(EnumNextStatus nextStatus)
    {
        if (_ticket is not { } ticket || ActionsDisabled) return;
        var ct = _request.Token;
        _changingStatus = true;
        try
        {
            var sequence = ticket.Sequence;
            var statusSequence = ticket.Statuses.Last().SequenceId;
            var (name, color) = ButtonChangeStatus(ticket.Status, nextStatus);
            var parameters = new DialogParameters<DialogTicketComment> { { x => x.Comment, new DialogTicketComment.TicketComment() }, { x => x.Name, name }, { x => x.Color, color } };
            var dialog = await DialogService.ShowAsync<DialogTicketComment>(name, parameters, Helper.DialogOptions);
            var result = await dialog.Result;
            if (result is null || result.Canceled || ct.IsCancellationRequested) return;
            _loadingMessage = "Меняется статус заявки…";
            StateHasChanged();
            await Back.ChangeStatusTicket(ticket.Id, sequence, nextStatus, result.Data as string, ct, statusSequence);
            await Editor.RefreshAsync(ticket, ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { }
        catch (Exception ex)
        {
            if (!ct.IsCancellationRequested) ShowTicketError(ex);
        }
        finally
        {
            if (!ct.IsCancellationRequested)
            {
                _changingStatus = false;
                _loadingMessage = null;
            }
        }
    }

    private void ShowTicketError(Exception ex)
    {
        var message = ex is HttpRequestException ? ResultError.Parse(ex.Message).Message : ex.Message;
        _ticket?.EventLog.AddError(message);
        Snack.Add(message, Severity.Error);
    }

    private static (string Name, Color Color) ButtonChangeStatus(EnumTicketStatus status, EnumNextStatus nextStatus) => (status, nextStatus) switch
    {
        (EnumTicketStatus.Project, EnumNextStatus.Stop) => ("Удалить проект", Color.Error),
        (EnumTicketStatus.Project, EnumNextStatus.Next) => ("Отправить заявку", Color.Warning),
        (EnumTicketStatus.Open or EnumTicketStatus.InWork, EnumNextStatus.Stay) => ("Назначить на себя", Color.Warning),
        (EnumTicketStatus.InWork, EnumNextStatus.Next) => ("Согласовать", Color.Success),
        (EnumTicketStatus.InWork, EnumNextStatus.Stop) => ("Отказать", Color.Error),
        _ => (string.Empty, Color.Default)
    };

    private static string? ChangedTabStyle(bool changed) => changed ? "background-color:#e9b94920;box-shadow:inset 2px 0 #e9b949" : null;

    private static bool HasVmOwner(object row) => row is VmAlias { VmId: not null } or IpModel { VmId: not null };
    private static bool HasClusterOwner(object row) => row is VmAlias { ClusterId: not null } or IpModel { ClusterId: not null };

    private Func<object, bool>? TableFilter(Func<object, bool>? scope = null)
    {
        if (!_changedOnly || _ticket is not { } ticket) return scope;
        return scope is null ? ticket.IsChangedRow : row => scope(row) && ticket.IsChangedRow(row);
    }

    private void RefreshAssignments() => _assignments!.Refresh(WebData, CurrentUser, ItSystemId);

    private bool CanRemoveTeam => !_readOnly && _ticket is { } ticket &&
        ticket.Data.CanReadField(typeof(ItSystemTeam), nameof(ItSystemTeam.TeamId)) &&
        CurrentUser.IsAccess(WebData.Meta.MetaData.GetValueOrDefault(ItSystemTeam.OBJECT_TYPE), EnumLevelAccess.TicketWrite);

    private void RemoveTeam(object row)
    {
        if (CanRemoveTeam && row is ItSystemTeam link)
            _workspace?.OpenDeletion(new(ItSystemTeam.OBJECT_TYPE, link.Id));
    }

    private bool CanAddTeam => CanAddInTicket<ItSystemTeam>(nameof(ItSystemTeam.ItSystemId), nameof(ItSystemTeam.TeamId)) &&
        CurrentUser.IsAccess(WebData.Meta.MetaData.GetValueOrDefault(TeamModel.OBJECT_TYPE), EnumLevelAccess.Read);

    private void AddTeam()
    {
        if (!CanAddTeam) return;
        _workspace?.OpenForm(typeof(ItSystemTeam), ChangeKind.Add,
            fixedValues: new Dictionary<string, object?> { [nameof(ItSystemTeam.ItSystemId)] = ItSystemId });
    }

    private static void Operate(WorkspaceController workspace, RowOperationRequest request, IReadOnlyDictionary<string, object?>? fixedValues = null)
    {
        if (request.Operation == RowOperation.Delete) workspace.OpenDeletion(request.Entity);
        else if (request.Operation == RowOperation.Copy) workspace.OpenForm(request.Row.GetType(), ChangeKind.Copy, request.Row, fixedValues);
        else workspace.OpenForm(request.Row.GetType(), ChangeKind.Edit, request.Row);
    }

    private bool CanAddInTicket<T>(string parentField, string targetField)
    {
        if (_readOnly || _ticket is not { } ticket) return false;
        var meta = WebData.Meta.MetaData.GetValueOrDefault(Registry.Get(typeof(T)).ObjectType);
        bool CanFill(string field) => ticket.Data.CanReadField(typeof(T), field) &&
            CurrentUser.IsAccess(meta?.Fields.FirstOrDefault(f => f.Name == field), EnumLevelAccess.TicketWrite);
        return CurrentUser.IsAccess(meta, EnumLevelAccess.TicketWrite) &&
            CanFill(parentField) && CanFill(targetField);
    }

    private bool CanEditCollection(CellContext cell)
    {
        if (_readOnly || _ticket is not { } ticket || cell.Column.Collection is not { } relation ||
            !ticket.Data.CanEdit(cell.Entity)) return false;
        var type = relation.ElementType;
        var model = Registry.Get(type);
        var meta = WebData.Meta.MetaData.GetValueOrDefault(model.ObjectType);
        IEnumerable<object> Children() => ticket.Data.Rows(type).Where(CollectionRelations.FixedFilter(type, relation.ForeignKey, cell.Entity.Id));
        if (type == typeof(IpModel))
            return new IpCollectionAccess(ticket.Data, CurrentUser, meta, relation.ForeignKey).CanChange(Children().Cast<IpModel>());
        if (!TicketEditPolicy.ByType.TryGetValue(model.ObjectType, out var policy) || !CurrentUser.IsAccess(meta, EnumLevelAccess.TicketWrite))
            return false;
        if (policy.Parents.Contains(relation.ForeignKey) && ticket.Data.CanReadField(type, relation.ForeignKey) &&
            CurrentUser.IsAccess(meta?.Fields.FirstOrDefault(f => f.Name == relation.ForeignKey), EnumLevelAccess.TicketWrite)) return true;
        return Children().Any();
    }

    private static void OpenCollection(WorkspaceController workspace, CellContext cell)
    {
        if (Front.UniversalTables.Components.DirectorySelection.MemberType(cell.Column.Collection) is not null)
        {
            workspace.OpenCollectionEditor(cell.Entity, $"{cell.Column.Title} — {cell.Row}", cell.Column.Collection!.ForeignKey, column: cell.Column);
            return;
        }
        if (cell.Column.Collection?.ElementType == typeof(IpModel))
        {
            workspace.OpenCollectionEditor(cell.Entity, $"{cell.Column.Title} — {cell.Row}", cell.Column.Collection.ForeignKey);
            return;
        }
        if (cell.Column.Collection is { } relation)
            workspace.OpenTable(relation.ElementType, relation.ForeignKey, cell.Entity.Id, $"{cell.Column.Title}: {cell.Row}");
    }

    private Task TicketEvent(Guid ticketId, EnumTicketStatus status, CancellationToken ct)
    {
        if (TicketId is null && ticketId == _hasTicket && status is EnumTicketStatus.Project or EnumTicketStatus.Open or EnumTicketStatus.InWork)
            return Task.CompletedTask;
        return RefreshTicketAsync(ct);
    }

    private async Task RefreshTicketAsync(CancellationToken ct)
    {
        if (ct.IsCancellationRequested) return;
        var lookup = ++_activeLookup;
        _refreshCount++;
        StateHasChanged();
        try
        {
            if (_ticket is { } ticket) await Editor.RefreshAsync(ticket, ct);
            else if (TicketId is null)
            {
                var active = await Editor.CreateAsync(ItSystemId, false, ct);
                if (ct.IsCancellationRequested || lookup != _activeLookup) return;
                _hasTicket = active;
            }
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { }
        catch (HttpRequestException e) when (e.StatusCode == System.Net.HttpStatusCode.Forbidden && !ct.IsCancellationRequested)
        {
            if (TicketId is null && lookup != _activeLookup) return;
            DisposeTicketEvent();
            _workspace = null;
            _liveData = null;
            _hasTicket = null;
            _lookupComplete = false;
            Snack.Add("Доступ к паспорту закрыт.", Severity.Error);
        }
        catch (Exception ex) when (ex is HttpRequestException or InvalidOperationException)
        {
            if (!ct.IsCancellationRequested) ShowTicketError(ex);
        }
        finally
        {
            if (!ct.IsCancellationRequested)
            {
                _refreshCount--;
                StateHasChanged();
            }
        }
    }

    private void SessionUpdated(DataInvalidation change) => _ = InvokeAsync(() =>
    {
        if (_ticket is { AccessRevoked: true } revoked)
        {
            revoked.Data.Invalidated -= SessionUpdated;
            _workspace = null;
            _ticket = null;
            _hasTicket = null;
            DisposeTicketEvent();
        }
        else if (_ticket is { } ticket && _accessVersion != ticket.AccessVersion)
        {
            _accessVersion = ticket.AccessVersion;
            _workspace = new(Registry, Drafts, ticket.Data);
        }
        StateHasChanged();
    });

    private void DisposeTicketEvent()
    {
        if (_ticketEvent is not null)
        {
            WebData.TicketEvent -= _ticketEvent;
            _ticketEvent = null;
        }
    }

    public async ValueTask DisposeAsync()
    {
        WebData.WebDataEvent -= LiveDataChanged;
        DisposeTicketEvent();
        _ticket?.Data.Invalidated -= SessionUpdated;
        _request.Cancel();
        if (_module is not null)
        {
            try
            {
                await _module.InvokeVoidAsync("disconnect", _buttonsContainer);
                await _module.DisposeAsync();
            }
            catch (JSDisconnectedException)
            { }
        }
        _request.Dispose();
        GC.SuppressFinalize(this);
    }
}
