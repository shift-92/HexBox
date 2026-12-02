using Common.Models.Role;
using RoleModel = Common.Models.Role.Role;
using Front.Services;
using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace Front.Components.Dialogs;

public partial class RoleAccesses : ComponentBase, IDisposable
{
    [CascadingParameter] IMudDialogInstance? MudDialog { get; set; }

    [Parameter] public Guid RoleId { get; set; }
    [Parameter] public bool ReadOnly { get; set; }

    private string _height = "400px";

    [Inject] private WebDataService WebData { get; set; } = default!;

    [Inject] private RoleAccessCommands Commands { get; set; } = default!;

    [Inject] private CurrentUserService CurrentUser { get; set; } = default!;

    [Inject] private ISnackbar Snack { get; set; } = default!;

    private string? _selectedAccess;

    private bool _isRender, _isLoad, _copyDialog;

    private string? _search;
    private string SearchText => _search?.Trim() ?? string.Empty;

    private RoleModel _role = new();

    private RoleModel? _copyRole;
    private readonly CancellationTokenSource _lifetime = new();

    private bool _isAccess;

    private int _activeTab;
    private EnumLevelAccess ActiveLevels => _activeTab == 0 ? _default : _ticket;
    private IEnumerable<EnumLevelAccess> Columns => Enum.GetValues<EnumLevelAccess>()
        .Where(level => (level & ActiveLevels) != EnumLevelAccess.None);

    private readonly EnumLevelAccess _default = EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.Add | EnumLevelAccess.Remove | EnumLevelAccess.History;

    private readonly EnumLevelAccess _ticket = EnumLevelAccess.TicketRead | EnumLevelAccess.TicketWrite | EnumLevelAccess.TicketRequired | EnumLevelAccess.TicketWriteCoordination | EnumLevelAccess.TicketAddCoordination | EnumLevelAccess.TicketRemoveCoordination;

    protected override void OnAfterRender(bool firstRender)
    {
        if (firstRender)
        {
            if (!RoleAccessPolicy.CanRead(WebData, CurrentUser) || WebData.Roles.FirstOrDefault(x => x.Id == RoleId) is not { } role) { MudDialog?.Close(); return; }
            _role = role;
            _selectedAccess = VisibleRows().FirstOrDefault()?.Object.Access;
            WebData.WebDataEvent += Event;
            _isRender = true;
            StateHasChanged();
        }
    }

    private sealed record AccessRow(MetaDataService.Meta Object, MetaDataService.MetaField[] Fields, bool HasGrants);

    private IEnumerable<AccessRow> VisibleRows()
    {
        var query = SearchText;
        var activeLevels = ActiveLevels;
        var grants = _role.Accesses.Where(grant => (grant.Level & activeLevels) != 0)
            .ToLookup(grant => grant.Access, grant => grant.Level & activeLevels);
        bool HasGrant(string access, EnumLevelAccess supported) => grants[access].Any(level => (level & supported) != 0);

        foreach (var obj in WebData.Meta.MetaData.Values.OrderBy(obj => obj.DisplayName))
        {
            if (string.IsNullOrEmpty(obj.Access) || (_activeTab != 0 && !obj.AccessLevels.HasFlag(EnumLevelAccess.TicketRead))) continue;

            var objectMatches = obj.DisplayName.Contains(query, StringComparison.OrdinalIgnoreCase);
            var objectGranted = HasGrant(obj.Access, obj.AccessLevels);
            var fields = obj.Fields.Where(field => !string.IsNullOrEmpty(field.Access) && (field.AccessLevels & activeLevels) != 0
                    && (!_isAccess || HasGrant(field.Access, field.AccessLevels))
                    && (objectMatches || field.DisplayName.Contains(query, StringComparison.OrdinalIgnoreCase)))
                .OrderBy(field => field.DisplayName).ToArray();
            if (fields.Length == 0 && !(objectMatches && (!_isAccess || objectGranted))) continue;

            var hasGrants = objectGranted || obj.Fields.Any(field => !string.IsNullOrEmpty(field.Access) && HasGrant(field.Access, field.AccessLevels));
            yield return new AccessRow(obj, fields, hasGrants);
        }
    }

    private AccessRow? SelectedRow(AccessRow[] rows) =>
        rows.FirstOrDefault(row => row.Object.Access == _selectedAccess) ?? rows.FirstOrDefault();

    private Task ChangeAccess(EnumLevelAccess level, string access) =>
        RunAsync(ct => Commands.ToggleAsync(RoleId, access, level, ct));

    private bool CanCopy => !ReadOnly && RoleAccessPolicy.CanChange(WebData, CurrentUser, RoleId, EnumLevelAccess.Add) &&
        RoleAccessPolicy.CanChange(WebData, CurrentUser, RoleId, EnumLevelAccess.Remove);
    private bool CanReadRoleField(string field) => CurrentUser.IsAccess(WebData.Meta.MetaData.GetValueOrDefault(RoleModel.OBJECT_TYPE)?
        .Fields.FirstOrDefault(f => f.Name == field), EnumLevelAccess.Read);
    private string RoleLabel(RoleModel? role) => role is null ? "" : CanReadRoleField(nameof(RoleModel.Name)) ? role.Name : role.Id.ToString();
    private Task<IEnumerable<RoleModel>> SearchCopyRoles(string? search, CancellationToken ct) =>
        Task.FromResult(WebData.GetList<RoleModel>(CurrentUser).Where(role => role.Id != RoleId && RoleLabel(role).Contains(search ?? "", StringComparison.OrdinalIgnoreCase)));

    private Task Event(string type, Guid sessionId, Guid userId, EventHubService.Operation operation, string? message) =>
        RoleAccessPolicy.Events.Contains(type) ? InvokeAsync(() =>
        {
            if (!RoleAccessPolicy.CanRead(WebData, CurrentUser) || WebData.Roles.FirstOrDefault(row => row.Id == RoleId) is not { } role)
                MudDialog?.Close();
            else
            {
                _role = role;
                StateHasChanged();
            }
        }) : Task.CompletedTask;

    private Task CopyRoleAccesses() => _copyRole is { } source && CanCopy
        ? RunAsync(async ct =>
        {
            await Commands.CopyAsync(RoleId, source.Id, ct);
            _copyDialog = false;
        })
        : Task.CompletedTask;

    private async Task RunAsync(Func<CancellationToken, Task> action)
    {
        if (_isLoad || ReadOnly) return;
        _isLoad = true;
        try { await action(_lifetime.Token); }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested) { }
        catch (Exception ex) { Snack.AddError(ex); }
        finally { _isLoad = false; }
    }

    public void Dispose()
    {
        WebData.WebDataEvent -= Event;
        _lifetime.Cancel();
        _lifetime.Dispose();
        GC.SuppressFinalize(this);
    }
}
