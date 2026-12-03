using DirectoryGroup = Common.Models.Group.Group;
using DirectoryUser = Common.Models.User.User;
using Front.Components.Shared;

namespace Front.Services;

public class UserService
{
    private sealed record Index(Dictionary<Guid, DirectoryUser> Users, Dictionary<string, DirectoryUser> Logins, Dictionary<string, DirectoryUser> DistinguishedNames);
    private volatile Index _index = new([], new(StringComparer.OrdinalIgnoreCase), new(StringComparer.OrdinalIgnoreCase));

    internal void Refresh(IReadOnlyList<DirectoryUser> users)
    {
        var logins = new Dictionary<string, DirectoryUser>(StringComparer.OrdinalIgnoreCase);
        var distinguishedNames = new Dictionary<string, DirectoryUser>(StringComparer.OrdinalIgnoreCase);
        foreach (var user in users)
        {
            logins.TryAdd(user.Login, user);
            if (!string.IsNullOrEmpty(user.DistinguishedName)) distinguishedNames.TryAdd(user.DistinguishedName, user);
        }
        _index = new(users.ToDictionary(user => user.Id), logins, distinguishedNames);
    }

    public async Task<IEnumerable<DirectoryUser>> SearchUsersAsync(string text, CancellationToken ct = default) => await SearchUsersAsync(text, null, ct);

    public async Task<IEnumerable<DirectoryUser>> SearchUsersAsync(string text, Func<DirectoryUser, bool>? predict, CancellationToken ct = default)
    {
        await Task.Yield();
        var textRu = text.SwitcherENRU();
        return _index.Users.Values
            .AsParallel()
            .WithCancellation(ct)
            .Where(predict ?? (x => true))
            .Where(x => x.Name.Contains(textRu, StringComparison.OrdinalIgnoreCase)
                || x.Login.Contains(text, StringComparison.OrdinalIgnoreCase)
                || x.Id.ToString().Equals(text, StringComparison.OrdinalIgnoreCase))
            .Take(5);
    }

    public DirectoryUser? GetUser(string text)
    {
        text = text.Trim();
        var users = _index.Users.Values
            .Where(x => JoinString(x.LastName, x.FirstName, x.MiddleName).Equals(text)
                || JoinString(x.LastName, x.FirstName).Equals(text)
                || JoinString(x.FirstName, x.LastName).Equals(text)
                || JoinString(x.FirstName, x.MiddleName, x.LastName).Equals(text)
                || string.Format(USER_FORMAT, x.Name, x.Login).Equals(text)).ToArray();
        if (users.Length == 1) return users[0];
        return null;
    }

    public const string USER_FORMAT = "{0} ({1})";

    private static string JoinString(params string[] strings) => string.Join(" ", strings);

    internal DirectoryUser? FindById(Guid id) => _index.Users.GetValueOrDefault(id);
    internal DirectoryUser? FindByLogin(string login) => _index.Logins.GetValueOrDefault(login);

    internal DirectoryUser? FindByDistinguishedName(string name) => _index.DistinguishedNames.GetValueOrDefault(name);

    public DirectoryUser GetUser(Guid id) => FindById(id) ?? new() { Id = id };

    public DirectoryUser? GetUser(Guid? id) => id.HasValue ? GetUser(id.Value) : null;

    public DirectoryUser GeUserFromLogin(string login) => FindByLogin(login) ?? new() { Login = login };

    public Dictionary<Guid, DirectoryUser> GetUsers(Guid[]? ids = null) => ids == null ? _index.Users.ToDictionary() : _index.Users.Where(x => ids.Contains(x.Key)).ToDictionary();

    public class TreeUsers
    {
        public List<TreeView<TreeUser>.TreeItem> Items { get; set; } = [];

        public void Add(DirectoryUser user, bool isExpanded)
        {
            if (string.IsNullOrEmpty(user.DistinguishedName)) return;
            var paths = user.DistinguishedName.Split(',').Skip(1).Reverse().ToList();
            var i = 0;
            var lastItems = Items;
            TreeView<TreeUser>.TreeItem? lastItem = null;
            while (i < paths.Count)
            {
                var item = lastItems.ToList().FirstOrDefault(x => x.Item.Key == paths[i]);
                if (item == null)
                {
                    item = new TreeView<TreeUser>.TreeItem { Parent = lastItem, Item = new TreeUser { Key = paths[i] }, IsExpanded = isExpanded };
                    lastItems.Add(item);
                }
                if (i == paths.Count - 1) item.Items.Add(new TreeView<TreeUser>.TreeItem { Parent = item, Item = new TreeUser { Key = user.DistinguishedName, User = user } });
                lastItem = item;
                lastItems = item.Items;
                i++;
            }
        }
    }

    public class TreeUser
    {
        public object? Id { get; set; }

        public string Key { get; set; } = string.Empty;

        public DirectoryUser? User { get; set; }
    }

    public class TreeGroups
    {
        public List<TreeView<TreeGroup>.TreeItem> Items { get; set; } = [];

        public void Add(DirectoryGroup group, bool isExpanded)
        {
            if (string.IsNullOrEmpty(group.DistinguishedName)) return;
            var paths = group.DistinguishedName.Split(',').Skip(1).Reverse().ToList();
            var i = 0;
            var lastItems = Items;
            TreeView<TreeGroup>.TreeItem? lastItem = null;
            while (i < paths.Count)
            {
                var item = lastItems.ToList().FirstOrDefault(x => x.Item.Key == paths[i]);
                if (item == null)
                {
                    item = new TreeView<TreeGroup>.TreeItem { Parent = lastItem, Item = new TreeGroup { Key = paths[i] }, IsExpanded = isExpanded };
                    lastItems.Add(item);
                }
                if (i == paths.Count - 1) item.Items.Add(new TreeView<TreeGroup>.TreeItem { Parent = item, Item = new TreeGroup { Key = group.DistinguishedName, Group = group } });
                lastItem = item;
                lastItems = item.Items;
                i++;
            }
        }
    }

    public class TreeGroup
    {
        public object? Id { get; set; }

        public string Key { get; set; } = string.Empty;

        public DirectoryGroup? Group { get; set; }
    }
}