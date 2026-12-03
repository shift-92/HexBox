using Front.Models;
using Front.UniversalTables.Models;
using MudBlazor;

namespace Front.Services;

internal sealed class ApiTablePager<T>
{
    public static async Task<List<PagedValueCount>> LoadChoicesAsync(BackService back, string type, QueryParameters query, CancellationToken ct)
    {
        List<PagedValueCount> choices = [];
        query.GroupValues = true;
        query.Size = 5000;
        for (var page = 0; ; page++)
        {
            query.Page = page;
            var json = await back.Get(type, query, ct);
            var data = json.JsonDeserialize<Result<PagedValueCount>>() ?? throw new InvalidOperationException("Не удалось прочитать значения фильтра.");
            choices.AddRange(data.Content);
            if (!data.HasMore) return choices;
        }
    }

    private readonly Dictionary<int, string> _cursors = [];
    private (string Type, string? Where, string Values, string? Order, int Size) _scope;
    private int? _lastPage;
    private long _total;
    private int _request;

    public async Task<GridData<T>> LoadAsync(BackService back, string type, QueryParameters query, GridState<T> grid, CancellationToken ct)
    {
        var request = ++_request;
        var scope = (type, query.Where, System.Text.Json.JsonSerializer.Serialize(new { query.WhereValues, query.SelectedValues }), query.Order, grid.PageSize);
        if (_scope != scope || grid.Page == _lastPage || grid.Page == 0) _cursors.Clear();
        _scope = scope;
        query.Size = grid.PageSize;
        if (_cursors.TryGetValue(grid.Page, out var cursor)) query.Cursor = cursor;
        else query.Page = grid.Page;

        var json = await back.Get(type, query, ct);
        ct.ThrowIfCancellationRequested();
        if (request != _request) throw new OperationCanceledException();
        var data = json.JsonDeserialize<Result<T>>() ?? throw new InvalidOperationException("Не удалось прочитать страницу таблицы.");
        if (grid.Page < _lastPage)
        {
            foreach (var later in _cursors.Keys.Where(page => page > grid.Page + 1).ToArray()) _cursors.Remove(later);
        }
        _lastPage = grid.Page;
        if (data.NextCursor != null) _cursors[grid.Page + 1] = data.NextCursor;
        else _cursors.Remove(grid.Page + 1);
        var end = (long)grid.Page * grid.PageSize + data.Content.Count;
        _total = data.Total ?? (data.HasMore ? Math.Max(_total, end + 1) : end);
        return new() { Items = data.Content, TotalItems = (int)Math.Min(int.MaxValue, _total) };
    }
}
