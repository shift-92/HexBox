using Common.Models.User;
using Microsoft.AspNetCore.WebUtilities;
using MudBlazor;

namespace Front.Models;

public sealed class FavoriteNavigation
{
    private const string Parameter = "favoriteId";

    public FavoriteNavigation(string address, IReadOnlyList<FavoritePage> pages, List<TypeMenu.TypeMenuItem> regularMenu)
    {
        var uri = new Uri(address);
        var parameters = QueryHelpers.ParseQuery(uri.Query);
        var hasMarker = parameters.Remove(Parameter, out var marker);
        var query = uri.Query;
        if (hasMarker)
        {
            // Сохраняем исходное кодирование, повторяющиеся ключи и порядок остальных параметров.
            var parts = query[1..].Split('&').Where(part => !string.Equals(
                System.Net.WebUtility.UrlDecode(part.Split('=', 2)[0]), Parameter, StringComparison.OrdinalIgnoreCase));
            query = string.Join('&', parts);
            if (query.Length > 0) query = "?" + query;
        }
        Url = uri.AbsolutePath + query + uri.Fragment;
        SavedPage = pages.FirstOrDefault(page => page.Url == Url || Matches(page.Url));
        if (Guid.TryParse(marker.ToString(), out var id) && SavedPage?.Id == id)
            ActivePage = SavedPage;

        RegularItem = regularMenu.SelectMany(group => group.Childs)
            .FirstOrDefault(item => item.Href.Equals(uri.LocalPath, StringComparison.OrdinalIgnoreCase));
        if (pages.Count == 0)
        {
            Menu = regularMenu;
            return;
        }
        Group = new TypeMenu.TypeMenuItem
        {
            Name = "Избранное",
            Icon = Icons.Material.Filled.Star,
            Childs = pages.Select(page => new TypeMenu.TypeMenuItem
            {
                FavoriteId = page.Id, Name = page.Name, Icon = FavoriteIcons.Resolve(page.Icon),
                Href = QueryHelpers.AddQueryString(page.Url, Parameter, page.Id.ToString())
            }).ToList()
        };
        Menu = [Group, .. regularMenu];

        bool Matches(string url)
        {
            var saved = new Uri(uri, url);
            if (!saved.AbsolutePath.Equals(uri.AbsolutePath, StringComparison.OrdinalIgnoreCase) || saved.Fragment != uri.Fragment)
                return false;
            var other = QueryHelpers.ParseQuery(saved.Query);
            return parameters.Count == other.Count && parameters.All(p => other.TryGetValue(p.Key, out var v) && p.Value.Equals(v));
        }
    }

    public string Url { get; }
    public FavoritePage? SavedPage { get; }
    public FavoritePage? ActivePage { get; }
    public TypeMenu.TypeMenuItem? RegularItem { get; }
    public TypeMenu.TypeMenuItem? Group { get; }
    public IReadOnlyList<TypeMenu.TypeMenuItem> Menu { get; }

    public bool IsActive(TypeMenu.TypeMenuItem item) =>
        ActivePage is null ? item == RegularItem : item.FavoriteId == ActivePage.Id;
}
