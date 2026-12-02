using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.AspNetCore.WebUtilities;
using Front.UniversalTables.Models;
using Microsoft.Extensions.Primitives;

namespace Front.UniversalTables.Services;

public sealed record TableUrlParameters(string? Search, string? Filter, string? Sort);

// Shared by all tables in one circuit, including writes awaiting acknowledgement from the browser.
public sealed class TableQueryUrl : IDisposable
{
    private readonly NavigationManager _navigation;
    private readonly List<string> _pending = [];
    private Dictionary<string, StringValues> _parameters;
    public event Action? Changed;

    public TableQueryUrl(NavigationManager navigation)
    {
        _navigation = navigation;
        _parameters = Parse(navigation.Uri);
        navigation.LocationChanged += LocationChanged;
    }

    private static Dictionary<string, StringValues> Parse(string uri) => QueryHelpers.ParseQuery(new Uri(uri).Query);
    private static string Key(string scope, string name) => scope.Length == 0 ? name : $"{scope}.{name}";
    public string CurrentUri => _pending.LastOrDefault() ?? _navigation.Uri;
    public TableUrlParameters Read(string scope)
    {
        string? Get(string name) => _parameters.GetValueOrDefault(Key(scope, name)).FirstOrDefault();
        return new(Get("search"), Get("filter"), Get("sort"));
    }

    public void Write(string scope, TableUrlParameters values)
    {
        if (Read(scope) == values) return;
        WriteParameters(new Dictionary<string, object?>
        {
            [Key(scope, "search")] = values.Search,
            [Key(scope, "filter")] = values.Filter,
            [Key(scope, "sort")] = values.Sort
        });
    }

    public void WriteParameters(IReadOnlyDictionary<string, object?> values)
    {
        var uri = _navigation.GetUriWithQueryParameters(CurrentUri, values);
        if (uri == CurrentUri) return;
        _pending.Add(uri);
        _parameters = Parse(uri);
        try { _navigation.NavigateTo(uri, replace: true); }
        catch
        {
            _pending.Clear();
            _parameters = Parse(_navigation.Uri);
            Changed?.Invoke();
            throw;
        }
        Changed?.Invoke();
    }

    private void LocationChanged(object? sender, LocationChangedEventArgs e)
    {
        var index = _pending.IndexOf(e.Location);
        if (index >= 0)
        {
            _pending.RemoveRange(0, index + 1);
            return;
        }
        _pending.Clear();
        _parameters = Parse(e.Location);
        Changed?.Invoke();
    }

    public void Dispose() => _navigation.LocationChanged -= LocationChanged;
}
