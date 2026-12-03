namespace Common.Models.User;

public sealed record FavoritePage(Guid Id, string Url, string Name, string Icon)
{
    public const string SettingType = "FavoritePages";

    public static bool IsLocalUrl(string? url) =>
        !string.IsNullOrEmpty(url) && url[0] == '/' && !url.StartsWith("//", StringComparison.Ordinal)
        && !url.Contains('\\') && !url.Any(char.IsControl);
}

public sealed record FavoritePagesUpdate(FavoritePage[] Previous, FavoritePage[] Pages);
