using System.Text.Json;
using Front.UniversalTables.Configuration;
using Front.UniversalTables.Models;
using Front.UniversalTables.Query;
using Front.UniversalTables.Services;

namespace Front.UniversalTables.Components;

public partial class UniversalTable
{
    private string Scope => QueryScope ?? (Data.Context.IsCatalog ? "" : _registration.ObjectType);
    private TableUrlParameters? _url;
    private string? _search;

    private string? SearchValue(object row, TableColumn column)
    {
        if (Data.Context.IsCatalog) return column.GetSearchText(row);
        return column.DisplayText is { } text ? text(row) : DisplayText(row, column);
    }

    private void UrlChanged() => _ = InvokeAsync(() =>
    {
        if (!_disposed && ReadUrl()) { Rebuild(); StateHasChanged(); }
    });

    private bool ReadUrl()
    {
        var next = QueryUrl.Read(Scope);
        if (_url == next) return false;
        if (_url?.Filter != next.Filter || _url?.Sort != next.Sort)
        {
            var state = new QueryState();
            try { state = Restore(QueryLinkCodec.DecodeFilter(next.Filter)); }
            catch (Exception ex) when (InvalidLink(ex)) { Warn("Фильтр из ссылки пропущен: " + ex.Message); }
            try
            {
                var sorts = QueryLinkCodec.DecodeSort(next.Sort);
                state.Sorts = Restore(new QueryState { Sorts = sorts }).Sorts;
            }
            catch (Exception ex) when (InvalidLink(ex)) { Warn("Сортировка из ссылки пропущена: " + ex.Message); }
            _query = state;
            _filter?.Close();
            _advancedFilters?.Close();
        }
        _search = Helper.Base64Decode(next.Search);
        _url = next;
        return true;
    }

    private void Warn(string message) => Log(message, false);
    private QueryState Restore(QueryState query)
    {
        var result = _engine!.Restore(query);
        foreach (var warning in result.Warnings) Warn(warning);
        return result.State;
    }
    private static bool InvalidLink(Exception ex) => ex is JsonException or FormatException or ArgumentException or InvalidOperationException or NotSupportedException;

    private bool CanResetSearchAndFilters => _field is null &&
        (!string.IsNullOrEmpty(_search) || _query.Filters.Count > 0 || _query.AdvancedFilter is not null);

    private void ResetSearchAndFilters()
    {
        if (!CanResetSearchAndFilters) return;
        _filter?.Close();
        _advancedFilters?.Close();
        QueryUrl.Write(Scope, QueryUrl.Read(Scope) with { Search = null, Filter = null });
    }

    private void ChangeSearch(string? value)
    {
        var next = QueryUrl.Read(Scope) with { Search = Helper.Base64Encode(value) };
        _search = next.Search is null ? null : value;
        _url = next;
        Rebuild();
        QueryUrl.Write(Scope, next);
    }

    private Task QueryChangedAsync(QueryState state)
    {
        var current = QueryUrl.Read(Scope);
        var next = current with { Filter = QueryLinkCodec.EncodeFilter(state), Sort = QueryLinkCodec.EncodeSort(state) };
        _query = state;
        _url = next;
        Rebuild();
        QueryUrl.Write(Scope, next);
        return Task.CompletedTask;
    }
}
