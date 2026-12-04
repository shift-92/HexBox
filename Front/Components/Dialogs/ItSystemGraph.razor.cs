using Common.Models.ItSystem;
using Front.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using MudBlazor;

namespace Front.Components.Dialogs;

public partial class ItSystemGraph : IAsyncDisposable
{
    [Inject] private CurrentUserService User { get; set; } = default!;
    [Inject] private WebDataService WebData { get; set; } = default!;
    [Inject] private IJSRuntime JS { get; set; } = default!;
    [CascadingParameter] private IMudDialogInstance Dialog { get; set; } = default!;
    [Parameter] public Func<ItSystem, bool>? StartFilter { get; set; }

    private enum Direction { All, Outgoing, Incoming }
    private sealed record SystemOption(Guid Id, string Name);
    private sealed record Neighbor(Guid Id, string Name, bool Incoming);
    private sealed record Visit(Guid SystemId, Direction Direction, long Frame);

    private Dictionary<Guid, ItSystem> _systems = [];
    private SystemOption[] _starts = [];
    private SystemOption? _focus;
    private Neighbor[] _neighbors = [];
    private Direction _direction;
    private readonly Stack<Visit> _history = new();
    private long _frame, _nextFrame;
    private string _height = "clamp(240px, 58dvh, 680px)";
    private ElementReference _canvas;
    private ElementReference _announcement;
    private IJSObjectReference? _graph;
    private DotNetObjectReference<ItSystemGraph>? _receiver;
    private bool _changed, _disposed;

    internal static bool CanRead(WebDataService data, CurrentUserService user)
    {
        var meta = data.Meta.MetaData;
        bool Field(string type, string field) => user.IsAccess(meta.GetValueOrDefault(type)?.Fields.FirstOrDefault(f => f.Name == field), EnumLevelAccess.Read);
        return Field(ItSystem.OBJECT_TYPE, nameof(ItSystem.Name)) &&
            Field(ItSystemDependency.OBJECT_TYPE, nameof(ItSystemDependency.ParentId)) &&
            Field(ItSystemDependency.OBJECT_TYPE, nameof(ItSystemDependency.ChildId));
    }

    protected override void OnInitialized()
    {
        WebData.WebDataEvent += DataChanged;
        Refresh();
    }

    private void Refresh()
    {
        if (!CanRead(WebData, User))
        {
            Dialog.Cancel();
            return;
        }
        _systems = WebData.GetList<ItSystem>(User).ToDictionary(s => s.Id);
        _starts = _systems.Values.Where(s => StartFilter?.Invoke(s) != false)
            .OrderBy(s => s.Name, StringComparer.CurrentCultureIgnoreCase).ThenBy(s => s.Id)
            .Select(s => new SystemOption(s.Id, s.Name)).ToArray();
        if (_focus is null || !_systems.TryGetValue(_focus.Id, out var current))
        {
            _history.Clear();
            _frame = ++_nextFrame;
            _direction = Direction.All;
            _focus = _starts.FirstOrDefault(s => VisibleNeighbors(_systems[s.Id]).Any()) ?? _starts.FirstOrDefault();
        }
        else _focus = new(current.Id, current.Name);
        RefreshNeighbors();
    }

    private IEnumerable<Neighbor> VisibleNeighbors(ItSystem system)
    {
        var cache = WebData.GetCache(typeof(ItSystemDependency));
        IEnumerable<Neighbor> From(IEnumerable<ItSystemDependency> links, bool incoming)
        {
            foreach (var link in links)
                if (cache.CanReadRow(link, User) && _systems.TryGetValue(incoming ? link.ParentId : link.ChildId, out var other))
                    yield return new(other.Id, other.Name, incoming);
        }
        IEnumerable<Neighbor> outgoing = _direction == Direction.Incoming ? [] : From(system.ServerDependencies, false);
        IEnumerable<Neighbor> incoming = _direction == Direction.Outgoing ? [] : From(system.ParentDependencies, true);
        return outgoing.Concat(incoming);
    }

    private void RefreshNeighbors()
    {
        _neighbors = _focus is null ? [] : VisibleNeighbors(_systems[_focus.Id]).OrderBy(n => n.Incoming)
            .ThenBy(n => n.Name, StringComparer.CurrentCultureIgnoreCase).ThenBy(n => n.Id).ToArray();
        _changed = true;
    }

    private Task<IEnumerable<SystemOption>> Search(string? text, CancellationToken ct) =>
        Task.FromResult(_starts.Where(s => string.IsNullOrWhiteSpace(text) || s.Name.Contains(text.Trim(), StringComparison.CurrentCultureIgnoreCase)));

    private void SelectSystem(SystemOption? system)
    {
        if (system is not null && _starts.Any(s => s.Id == system.Id)) Navigate(system.Id);
    }

    [JSInvokable]
    public Task OpenNeighbor(Guid id, long frame) => InvokeAsync(() =>
    {
        if (_disposed || frame != _frame || !_neighbors.Any(n => n.Id == id)) return;
        Navigate(id);
        StateHasChanged();
    });

    private void Navigate(Guid id)
    {
        if (!CanRead(WebData, User) || !_systems.TryGetValue(id, out var system) || _focus?.Id == id) return;
        if (_focus is not null) _history.Push(new(_focus.Id, _direction, _frame));
        _focus = new(id, system.Name);
        _frame = ++_nextFrame;
        RefreshNeighbors();
    }

    private void ChangeDirection(Direction direction)
    {
        _direction = direction;
        RefreshNeighbors();
    }

    private void Back()
    {
        while (_history.TryPop(out var previous))
        {
            if (!_systems.TryGetValue(previous.SystemId, out var system)) continue;
            _focus = new(system.Id, system.Name);
            _direction = previous.Direction;
            _frame = previous.Frame;
            RefreshNeighbors();
            break;
        }
    }

    private Task DataChanged(string type, Guid session, Guid user, EventHubService.Operation operation, string? message)
    {
        if (type is not (ItSystem.OBJECT_TYPE or ItSystemDependency.OBJECT_TYPE or ItSystemOwner.OBJECT_TYPE or
            ItSystemExploitationPerson.OBJECT_TYPE or ItSystemAdministrator.OBJECT_TYPE or ItSystemTeam.OBJECT_TYPE or Common.Models.Team.Team.OBJECT_TYPE)
            && !RoleAccessPolicy.Events.Contains(type)) return Task.CompletedTask;
        return InvokeAsync(() => { if (!_disposed) { Refresh(); StateHasChanged(); } });
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        try
        {
            if (firstRender)
            {
                await using var module = await JS.InvokeAsync<IJSObjectReference>("import", "./js/it-system-graph.js");
                if (_disposed) return;
                _receiver = DotNetObjectReference.Create(this);
                var graph = await module.InvokeAsync<IJSObjectReference>("create", _canvas, _receiver, _announcement);
                if (_disposed) { await Release(graph); return; }
                _graph = graph;
            }
            if (_graph is null || !_changed || _disposed) return;
            _changed = false;
            await _graph.InvokeVoidAsync("show", _frame, _focus, _neighbors, (int)_direction, _history.Count);
        }
        catch (JSDisconnectedException) { }
    }

    private async Task Viewport(string action)
    {
        try { if (_graph is not null) await _graph.InvokeVoidAsync("viewport", action); }
        catch (JSDisconnectedException) { }
    }

    private static async ValueTask Release(IJSObjectReference graph)
    {
        try { await graph.InvokeVoidAsync("destroy"); }
        catch (JSDisconnectedException) { }
        finally { await graph.DisposeAsync(); }
    }

    public async ValueTask DisposeAsync()
    {
        _disposed = true;
        WebData.WebDataEvent -= DataChanged;
        try { if (_graph is not null) await Release(_graph); }
        catch (JSDisconnectedException) { }
        finally { _receiver?.Dispose(); }
    }
}
