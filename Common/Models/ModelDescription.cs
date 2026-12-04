namespace Common.Models;

public static class ModelDescription
{
    public static string Join(params string?[] parts) =>
        string.Join(" / ", parts.Where(part => !string.IsNullOrWhiteSpace(part)));

    public static string Route(string? source, string? target) =>
        string.Join(" → ", new[] { source, target }.Where(part => !string.IsNullOrWhiteSpace(part)));

    public static string? NameOrId(string? name, Guid id) =>
        !string.IsNullOrWhiteSpace(name) ? name : id == Guid.Empty ? null : id.ToString();

    public static string UserAssignment(string? parentName, Guid parentId, User.User? user, Guid userId, bool includeFullName = false, string? detail = null) =>
        Join(NameOrId(parentName, parentId), includeFullName ? user?.GetFullName() : null,
            NameOrId(user?.Login, userId == Guid.Empty ? user?.Id ?? Guid.Empty : userId), detail);

    public static string? UtcTime(DateTime utc) => utc == default ? null :
        utc.ToString("dd.MM.yyyy HH:mm:ss.FFFFFFF 'UTC'", System.Globalization.CultureInfo.InvariantCulture);
}
