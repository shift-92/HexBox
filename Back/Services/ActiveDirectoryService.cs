using System.DirectoryServices.Protocols;
using System.Globalization;
using System.Text;

namespace Back.Services;

public class ActiveDirectoryService(string server, int port, string baseDn) : IDisposable
{
    private readonly string _server = server;
    private readonly int _port = port;
    private readonly string _baseDn = baseDn;

    /// <summary>
    /// Получить удаленных пользователей
    /// </summary>
    /// <param name="date"></param>
    /// <returns></returns>
    public async Task<List<Dictionary<string, object?>>> GetDeletedUsers(DateTime date)
    {
        await Task.Yield();
        using var connection = new LdapConnection(new LdapDirectoryIdentifier(_server, _port));
        connection.SessionOptions.ReferralChasing = ReferralChasingOptions.None;
        var typeAndFuncValue = GetTypeAndFuncValue(connection, _baseDn, ["objectGUID", "whenChanged"]);
        var deletedUsers = GetCollection(connection, $"CN=Deleted Objects,{_baseDn}", $"(&(isDeleted=TRUE)(objectClass=user)(whenChanged>={date:yyyyMMddHHmmss}.0Z))", SearchScope.Subtree, ["objectGUID", "whenChanged"], typeAndFuncValue, true).Select(x => x.ToDictionary(x => x.Key, x => x.Value.Value)).ToList();
        return deletedUsers;
    }

    /// <summary>
    /// Получить удаленные группы
    /// </summary>
    /// <param name="date"></param>
    /// <returns></returns>
    public async Task<List<Dictionary<string, object?>>> GetDeletedGroups(DateTime date)
    {
        await Task.Yield();
        using var connection = new LdapConnection(new LdapDirectoryIdentifier(_server, _port));
        connection.SessionOptions.ReferralChasing = ReferralChasingOptions.None;
        var typeAndFuncValue = GetTypeAndFuncValue(connection, _baseDn, ["objectGUID", "whenChanged"]);
        var deletedUsers = GetCollection(connection, $"CN=Deleted Objects,{_baseDn}", $"(&(isDeleted=TRUE)(objectCategory=group)(whenChanged>={date:yyyyMMddHHmmss}.0Z))", SearchScope.Subtree, ["objectGUID", "whenChanged"], typeAndFuncValue, true).Select(x => x.ToDictionary(x => x.Key, x => x.Value.Value)).ToList();
        return deletedUsers;
    }

    /// <summary>
    /// Получить список дочерних групп и пользователей группы
    /// </summary>
    /// <param name="id"></param>
    /// <returns></returns>
    public async Task<(Dictionary<Guid, DateTime> ChildGroups, Dictionary<Guid, string?> Users)> GetChildGroupsAndUsers(Guid id)
    {
        await Task.Yield();
        using var connection = new LdapConnection(new LdapDirectoryIdentifier(_server, _port));
        connection.SessionOptions.ReferralChasing = ReferralChasingOptions.None;
        var distinguishedName = (string)GetObject(connection, _baseDn, $"(&(objectCategory=group)(objectGUID=\\{string.Join("\\", id.ToByteArray().Select(b => b.ToString("X2")))}))", SearchScope.Subtree, ["distinguishedName"])["distinguishedName"].Value!;
        var typeAndFuncValue = GetTypeAndFuncValue(connection, _baseDn, ["objectGUID", "whenChanged", "distinguishedName", "sAMAccountName"]);

        Dictionary<Guid, DateTime> childGroups = [];
        Dictionary<Guid, string?> users = [];
        UpdateListUsersFromGroup(distinguishedName);
        return (childGroups, users);
        void UpdateListUsersFromGroup(string distinguishedName, string? name = null)
        {
            var members = GetMemberRange(connection, distinguishedName);
            var membersUsers = members.Length > 0
                ? GetCollection(connection, _baseDn, $"(&(objectCategory=person)(objectClass=user)(|{string.Join("", members.Select(x => $"(distinguishedName={EscapeLdapSearchFilter(x)})"))}))", SearchScope.Subtree, ["objectGUID", "whenChanged", "distinguishedName", "sAMAccountName"], typeAndFuncValue)
                .Select(x => x.ToDictionary(x => x.Key, x => x.Value.Value)).ToList() : [];
            var groupDns = members.Where(x => !membersUsers.Any(i => (string)i["distinguishedName"]! == x)).ToArray();
            if (groupDns.Length > 0)
            {
                var groups = GetCollection(connection, _baseDn, $"(&(objectCategory=group)(|{string.Join("", groupDns.Select(x => $"(distinguishedName={EscapeLdapSearchFilter(x)})"))}))", SearchScope.Subtree, ["objectGUID", "whenChanged", "distinguishedName", "sAMAccountName"], typeAndFuncValue)
                    .Select(x => x.ToDictionary(x => x.Key, x => x.Value.Value)).ToList();
                foreach (var group in groups)
                {
                    var objectGuid = new Guid((byte[])group["objectGUID"]!);
                    if (!childGroups.ContainsKey(objectGuid))
                    {
                        childGroups.Add(objectGuid, (DateTime)group["whenChanged"]!);
                        UpdateListUsersFromGroup((string)group["distinguishedName"]!, (string)group["sAMAccountName"]!);
                    }
                }
            }

            foreach (var memberUser in membersUsers)
            {
                var objectGuid = new Guid((byte[])memberUser["objectGUID"]!);
                if (users.TryGetValue(objectGuid, out var value)) value = value == null ? name : $"{value}, {name}";
                else users.Add(objectGuid, name);
            }
        }
    }

    /// <summary>
    /// Получить всех пользователей в группе в виде списка
    /// </summary>
    /// <param name="id"></param>
    /// <param name="attributes"></param>
    /// <param name="dn"></param>
    /// <returns></returns>
    public async Task<List<Dictionary<string, object?>>> GetUsersFromGroup(Guid id, string[] attributes, string? dn = null)
    {
        dn ??= _baseDn;
        await Task.Yield();
        var isDn = attributes.Select(x => x.ToUpper()).Contains("DISTINGUISHEDNAME");
        using var connection = new LdapConnection(new LdapDirectoryIdentifier(_server, _port));
        connection.SessionOptions.ReferralChasing = ReferralChasingOptions.None;
        var distinguishedName = (string)GetObject(connection, dn, $"(&(objectCategory=group)(objectGUID=\\{string.Join("\\", id.ToByteArray().Select(b => b.ToString("X2")))}))", SearchScope.Subtree, ["distinguishedName"])["distinguishedName"].Value!;
        var typeAndFuncValue = GetTypeAndFuncValue(connection, dn, [.. attributes, "distinguishedName"]);
        List<string> cache = [];
        List<Dictionary<string, object?>> list = [];
        UpdateListUsersFromGroup(distinguishedName);
        return list;

        void UpdateListUsersFromGroup(string distinguishedName)
        {
            var members = GetMemberRange(connection, distinguishedName);
            var users = members.Length > 0 ? GetCollection(connection, dn, $"(&(objectCategory=person)(objectClass=user)(|{string.Join("", members.Select(x => $"(distinguishedName={EscapeLdapSearchFilter(x)})"))}))",
                SearchScope.Subtree, [.. attributes, "distinguishedName"], typeAndFuncValue).Select(x => x.ToDictionary(x => x.Key, x => x.Value.Value)).ToList() : [];

            foreach (var member in members.Where(x => !users.Any(user => (string)user["distinguishedName"]! == x)))
            {
                if (!cache.Contains(member))
                {
                    cache.Add(member);
                    UpdateListUsersFromGroup(member);
                }
            }

            list.AddRange(users);
        }
    }

    /// <summary>
    /// Получить всех пользователей в группе в виде дерева
    /// </summary>
    /// <param name="id"></param>
    /// <param name="attributes"></param>
    /// <param name="dn"></param>
    /// <returns></returns>
    public async Task<List<Dictionary<string, object?>>> GetTreeMembersFromGroup(Guid id, string[] attributes, string? dn = null)
    {
        dn ??= _baseDn;
        await Task.Yield();
        var isDn = attributes.Select(x => x.ToUpper()).Contains("DISTINGUISHEDNAME");
        using var connection = new LdapConnection(new LdapDirectoryIdentifier(_server, _port));
        connection.SessionOptions.ReferralChasing = ReferralChasingOptions.None;
        var distinguishedName = (string)GetObject(connection, dn, $"(&(objectCategory=group)(objectGUID=\\{string.Join("\\", id.ToByteArray().Select(b => b.ToString("X2")))}))", SearchScope.Subtree, ["distinguishedName"])["distinguishedName"].Value!;
        var typeAndFuncValue = GetTypeAndFuncValue(connection, dn, [.. attributes, "distinguishedName"]);
        Dictionary<string, List<Dictionary<string, object?>>> cache = [];
        var result = GetTreeMembersFromGroup(distinguishedName);
        List<Dictionary<string, object?>> GetTreeMembersFromGroup(string distinguishedName)
        {
            var members = GetMemberRange(connection, distinguishedName);
            var users = members.Length > 0
                ? GetCollection(connection, dn, $"(&(objectCategory=person)(objectClass=user)(|{string.Join("", members.Select(x => $"(distinguishedName={EscapeLdapSearchFilter(x)})"))}))", SearchScope.Subtree, [.. attributes, "distinguishedName"], typeAndFuncValue).Select(x => x.ToDictionary(x => x.Key, x => x.Value.Value)).ToList()
                : [];
            var groupDns = members.Where(x => !users.Any(i => (string)i["distinguishedName"]! == x)).ToArray();
            foreach (var user in users)
            {
                if (!isDn) user.Remove("distinguishedName");
                user.Add("isUser", true);
            }
            if (groupDns.Length > 0)
            {
                var groups = GetCollection(connection, dn, $"(&(objectCategory=group)(|{string.Join("", groupDns.Select(x => $"(distinguishedName={EscapeLdapSearchFilter(x)})"))}))", SearchScope.Subtree, [.. attributes, "distinguishedName"], typeAndFuncValue).Select(x => x.ToDictionary(x => x.Key, x => x.Value.Value)).ToList();
                foreach (var group in groups)
                {
                    if (cache.TryGetValue((string)group["distinguishedName"]!, out var value))
                    {
                        group.Add("member", value);
                        users.Add(group);
                        continue;
                    }

                    var member = GetTreeMembersFromGroup((string)group["distinguishedName"]!);
                    if (!isDn) member.ForEach(x => x.Remove("distinguishedName"));
                    group.Add("member", member);
                    cache.Add((string)group["distinguishedName"]!, member);
                    if (!isDn) group.Remove("distinguishedName");
                    users.Add(group);
                }
            }
            return users;
        }
        return result;
    }

    /// <summary>
    /// Получить коллекцию объектов AD с указанными атрибутами
    /// </summary>
    /// <param name="filter">Ldap фильтр</param>
    /// <param name="attributes">Перечисление атрибутов</param>
    /// <param name="dn">Корневой каталог для поиска</param>
    /// <param name="showDeleted">Искать в удаленных</param>
    /// <returns></returns>
    /// <exception cref="ArgumentNullException"></exception>
    public async Task<IEnumerable<Dictionary<string, object?>>> GetAttributesFromCollection(string filter, string[] attributes, string? dn = null, bool showDeleted = false)
    {
        await Task.Yield();
        dn ??= _baseDn;
        if (string.IsNullOrWhiteSpace(filter)) throw new ArgumentNullException(nameof(filter));
        if (attributes.Length == 0) throw new ArgumentNullException(nameof(attributes));
        attributes = [.. attributes.Select(x => x.ToLower()).Distinct()];
        using var connection = new LdapConnection(new LdapDirectoryIdentifier(_server, _port));
        connection.SessionOptions.ReferralChasing = ReferralChasingOptions.None;
        return GetCollection(connection, dn, filter, (SearchScope)2, attributes, showDeleted: showDeleted).Select(x => x.ToDictionary(x => x.Key, x => x.Value.Value));
    }

    /// <summary>
    /// Получить объект AD с указанными атрибутами
    /// </summary>
    /// <param name="filter">Ldap фильтр</param>
    /// <param name="attributes">Перечисление атрибутов</param>
    /// <param name="dn">Корневой каталог для поиска</param>
    /// <param name="showDeleted">Искать в удаленных</param>
    /// <returns></returns>
    /// <exception cref="ArgumentNullException"></exception>
    public async Task<Dictionary<string, object?>> GetAttributesFromObject(string filter, string[] attributes, string? dn = null, bool showDeleted = false)
    {
        await Task.Yield();
        dn ??= _baseDn;
        if (string.IsNullOrWhiteSpace(filter)) throw new ArgumentNullException(nameof(filter));
        if (attributes.Length == 0) throw new ArgumentNullException(nameof(attributes));
        attributes = [.. attributes.Select(x => x.ToLower()).Distinct()];
        using var connection = new LdapConnection(new LdapDirectoryIdentifier(_server, _port));
        connection.SessionOptions.ReferralChasing = ReferralChasingOptions.None;
        return GetObject(connection, dn, filter, (SearchScope)2, attributes, showDeleted: showDeleted).ToDictionary(x => x.Key, x => x.Value.Value);
    }

    /// <summary>
    /// Получить коллекцию объектов AD с указанными атрибутами
    /// </summary>
    private static List<Dictionary<string, (Type Type, object? Value)>> GetCollection(LdapConnection connection, string dn, string filter, SearchScope search, string[] attributes, Dictionary<string, (Type, Func<DirectoryAttribute?, object?>)>? typeAttributes = null, bool showDeleted = false)
    {
        typeAttributes ??= GetTypeAndFuncValue(connection, dn, attributes);
        List<Dictionary<string, (Type Type, object? Value)>> list = [];
        var request = new SearchRequest(dn, filter, search, attributes);
        if (showDeleted)
        {
            var deletedControl = new ShowDeletedControl();
            request.Controls.Add(deletedControl);
        }
        var requestControl = new PageResultRequestControl(1000);
        var optionsControl = new SearchOptionsControl(System.DirectoryServices.Protocols.SearchOption.DomainScope);
        request.Controls.Add(requestControl);
        request.Controls.Add(optionsControl);
        var pages = 0;
        while (true)
        {
            pages++;
            if (connection.SendRequest(request) is SearchResponse response && response.Entries.Count > 0)
            {
                foreach (var control in response.Controls)
                    if (control is PageResultResponseControl responseControl)
                    {
                        requestControl.Cookie = responseControl.Cookie;
                        break;
                    }
                foreach (SearchResultEntry entry in response.Entries) list.Add(GetAttributes(entry, typeAttributes));
            }
            if (requestControl.Cookie.Length == 0) break;
        }
        return list;
    }

    /// <summary>
    /// Получить объект AD с указанными атрибутами
    /// </summary>
    private static Dictionary<string, (Type Type, object? Value)> GetObject(LdapConnection connection, string dn, string filter, SearchScope search, string[] attributes, bool showDeleted = false)
    {
        var request = new SearchRequest(dn, filter, search, attributes);
        if (showDeleted)
        {
            var deletedControl = new ShowDeletedControl();
            request.Controls.Add(deletedControl);
        }
        request.Controls.Add(new PageResultRequestControl(1));
        if (connection.SendRequest(request) is SearchResponse response && response.Entries.Count > 0) return GetAttributes(response.Entries[0], GetTypeAndFuncValue(connection, dn, attributes));
        throw new LdapException("Не удалось найти в Active Directory");
    }

    /// <summary>
    /// Получить всех членов группы
    /// </summary>
    private static string[] GetMemberRange(LdapConnection connection, string distinguishedName, int range = 0)
    {
        List<string> members = [];
        var end = false;
        while (!end)
        {
            try
            {
                var request = new SearchRequest(distinguishedName, "(objectCategory=group)", SearchScope.Base, [$"member;range={range}-*"]);
                request.Controls.Add(new PageResultRequestControl(1));
                if (connection.SendRequest(request) is SearchResponse response && response.Entries.Count > 0)
                {
                    string[] result = response.Entries[0].Attributes.Contains($"member;range={range}-{range + 1499}")
                        ? [.. response.Entries[0].Attributes[$"member;range={range}-{range + 1499}"].GetValues(typeof(string)).Cast<string>()]
                        : [.. response.Entries[0].Attributes[$"member;range={range}-*"].GetValues(typeof(string)).Cast<string>()];
                    members.AddRange(result);
                    if (result.Length < 1500) break;
                }
                range += 1500;
            }
            catch
            {
                end = true;
            }
        }

        return [.. members];
    }

    /// <summary>
    /// Экранирование значения фильтров
    /// </summary>
    public static string EscapeLdapSearchFilter(string searchFilter)
    {
        var escape = new StringBuilder();
        for (int i = 0; i < searchFilter.Length; ++i)
        {
            char current = searchFilter[i];
            switch (current)
            {
                case '\\':
                    escape.Append(@"\5c");
                    break;
                case '*':
                    escape.Append(@"\2a");
                    break;
                case '(':
                    escape.Append(@"\28");
                    break;
                case ')':
                    escape.Append(@"\29");
                    break;
                case '\u0000':
                    escape.Append(@"\00");
                    break;
                case '/':
                    escape.Append(@"\2f");
                    break;
                default:
                    escape.Append(current);
                    break;
            }
        }

        return escape.ToString();
    }

    /// <summary>
    /// Получить атрибуты
    /// </summary>
    private static Dictionary<string, (Type, object?)> GetAttributes(SearchResultEntry entry, Dictionary<string, (Type Type, Func<DirectoryAttribute?, object?> FuncValue)> attributes)
        => attributes.ToDictionary(x => x.Key, x => (x.Value.Type, x.Value.FuncValue.Invoke(entry.Attributes.Contains(x.Key) ? entry.Attributes[x.Key] : null)));

    /// <summary>
    /// Получить значения для атрибутов
    /// </summary>
    private static Dictionary<string, (Type, Func<DirectoryAttribute?, object?>)> GetTypeAndFuncValue(LdapConnection connection, string dn, string[] attributes)
    {
        var dns = dn.Split(",");
        var schemaAttributes = GetCollection(connection, $"CN=Schema,CN=Configuration,{dns[^2]},{dns[^1]}", $"(&(objectClass=attributeSchema)(|{string.Join("", attributes.Select(x => $"(lDAPDisplayName={x})"))}))", SearchScope.OneLevel, ["lDAPDisplayName", "isSingleValued", "attributeSyntax", "oMSyntax"],
            new Dictionary<string, (Type, Func<DirectoryAttribute?, object?>)> { { "lDAPDisplayName", (typeof(string), x => x!.GetValues(typeof(string))[0]) },
                { "isSingleValued", (typeof(bool), x => bool.Parse((string)x!.GetValues(typeof(string))[0])) },
                { "attributeSyntax", (typeof(string), x => x!.GetValues(typeof(string))[0]) },
                { "oMSyntax", (typeof(string), x => x!.GetValues(typeof(string))[0]) } });
        return schemaAttributes.ToDictionary(x => (string)x["lDAPDisplayName"].Value!, x => GetType((bool)x["isSingleValued"].Value!, (string)x["attributeSyntax"].Value!, (string)x["oMSyntax"].Value!));

        static (Type, Func<DirectoryAttribute?, object?>) GetType(bool isSingle, string syntax, string om) => $"{syntax}-{om}" switch
        {
            "2.5.5.8-1" => (isSingle ? typeof(bool) : typeof(bool[]), x =>
            {
                if (x == null) return isSingle ? null : Array.Empty<bool>();
                var values = x.GetValues(typeof(string));
                return isSingle ? bool.Parse((string)values[0]) : values.Select(v => bool.Parse((string)v));
            }
            ),
            "2.5.5.11-23" or "2.5.5.11-24" => (isSingle ? typeof(DateTime) : typeof(DateTime[]), x =>
            {
                if (x == null) return isSingle ? null : Array.Empty<DateTime>();
                var values = x.GetValues(typeof(string));
                return isSingle ? GetDateTime((string)values[0]) : values.Select(v => GetDateTime((string)v));
                static DateTime GetDateTime(string date) => DateTime.ParseExact(date, "yyyyMMddHHmmss.0Z", null, DateTimeStyles.AssumeLocal | DateTimeStyles.AdjustToUniversal);
            }
            ),
            "2.5.5.9-10" or "2.5.5.9-2" => (isSingle ? typeof(int) : typeof(int[]), x =>
            {
                if (x == null) return isSingle ? null : Array.Empty<int>();
                var values = x.GetValues(typeof(string));
                return isSingle ? int.Parse((string)values[0]) : values.Select(v => int.Parse((string)v));
            }
            ),
            "2.5.5.1-127" or "2.5.5.2-6" or "2.5.5.3-27" or "2.5.5.4-20" or "2.5.5.5-19" or "2.5.5.5-22" or "2.5.5.6-18" or "2.5.5.12-64" or "2.5.5.13-127" => (isSingle ? typeof(string) : typeof(string[]), x =>
            {
                if (x == null) return isSingle ? null : Array.Empty<string>();
                var values = x.GetValues(typeof(string));
                return isSingle ? values[0] : values;
            }
            ),
            "2.5.5.10-4" or "2.5.5.10-127" or "2.5.5.17-4" => (isSingle ? typeof(byte[]) : typeof(byte[][]), x =>
            {
                if (x == null) return isSingle ? null : Array.Empty<byte[]>();
                var values = x.GetValues(typeof(byte[]));
                return isSingle ? values[0] : values;
            }
            ),
            "2.5.5.16-65" => (isSingle ? typeof(long) : typeof(long[]), x =>
            {
                if (x == null) return isSingle ? null : Array.Empty<long>();
                var values = x.GetValues(typeof(string));
                return isSingle ? long.Parse((string)values[0]) : values.Select(v => long.Parse((string)v));
            }
            ),
            _ => (isSingle ? typeof(object) : typeof(object[]), x =>
            {
                if (x == null) return isSingle ? null : Array.Empty<object>();
                var values = x.GetValues(x[0].GetType());
                return isSingle ? values[0] : values;
            }
            )
        };
    }

    public void Dispose() => GC.SuppressFinalize(this);
}