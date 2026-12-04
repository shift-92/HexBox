using Common.Models.Role;
using RoleModel = Common.Models.Role.Role;
using Front.Models;
using Microsoft.AspNetCore.Components.Server.Circuits;
using MudBlazor;
using System.Security.Claims;

namespace Front.Services;

public class CurrentUserService(ILogger<CurrentUserService> logger, IConfiguration configuration, OnlineUserService onlineUsers) : CircuitHandler
{
    private bool _connected;
    public bool IsConnected => _connected;
    private OnlineUserService.Visit? _lastVisit;

    /// <summary>
    /// Список разрешенных сайтов
    /// </summary>
    public readonly string[] ValidUrls = configuration.GetSection("ValidUrls").Get<string[]>() ?? throw new Exception("Не найден ValidUrls.");

    public CancellationTokenSource Cts { get; set; } = new();

    public Guid SessionId { get; set; } = Guid.NewGuid();

    public Guid UserId { get; set; }

    public string Login { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;

    public string Mail { get; set; } = string.Empty;

    public byte[] Photo { get; set; } = [];

    public string? Ip { get; set; }

    public int TimeZone { get; set; }

    public string FormatTicketTime(DateTimeOffset time) => time.ToOffset(TimeSpan.FromMinutes(TimeZone))
        .ToString("dd.MM.yyyy HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture);

    public string Url { get; set; } = string.Empty;

    public List<TypeMenu.TypeMenuItem> MenuItems { get; set; } = [];

    public const string IT_SYSTEMS = "Информационные системы";

    public const string VIRTUALIZATION = "Виртуализация";

    public const string HARDWARE = "Оборудование, договора";

    public const string SERVER = "Серверы и СХД";

    public const string BACKUP = "Резервное копирование";

    public const string NETWORK = "Сетевое оборудование и МСЭ";

    public const string TELEPHONY = "Телефония и КЦ";

    public const string DICTIONARIES = "Общие справочники";

    public async Task SetCurrentUser(ClaimsPrincipal claimsPrincipal, string? ip, int timeZone, WebDataService webData)
    {
        try
        {
            var login = claimsPrincipal.Claims.FirstOrDefault(claim => claim.Type == "preferred_username")?.Value ?? throw new Exception("Не удалось получить логин пользователя.");
            login = login[(login.IndexOf('\\') + 1)..];
            var name = claimsPrincipal.Claims.FirstOrDefault(claim => claim.Type == ClaimTypes.Name || claim.Type == "name")?.Value ?? throw new Exception("Не удалось получить имя пользователя.");
            Login = login;
            Name = name;
            Ip = ip;
            TimeZone = timeZone;

            var user = webData.User.FindByLogin(Login) ?? throw new Exception("Не удалось получить пользователя.");
            UserId = user.Id;
            Name = user.Name;
            Title = user.Title;
            Mail = user.Mail;
            Photo = user.Photo;

            OwnedTeams = () => webData.RelatedRows<Common.Models.Team.TeamOwner>(typeof(Common.Models.User.User), nameof(Common.Models.User.User.TeamOwners), UserId);
            Roles = () => webData.Roles.Where(x => x.Id.Equals(EnumRole.AllUser.ToGuid()) || x.Teams.Any(t => t.Team?.TeamUsers.Any(u => u.UserId.Equals(UserId)) == true) || x.Users.Any(u => u.UserId.Equals(UserId)));
            Accesses = () => Roles().SelectMany(x => x.Accesses).Distinct();
            await SetMenu(webData);
        }
        catch (Exception ex)
        {
            var error = new Exception("Ошибка авторизации.", ex);
            logger.LogError("{ex}", error);
            throw error;
        }
    }

    internal Func<IEnumerable<Common.Models.Team.TeamOwner>> OwnedTeams { get; private set; } = () => [];
    internal bool OwnsTeam(Guid id) => OwnedTeams().Any(owner => owner.TeamId == id);

    public Func<IEnumerable<RoleModel>> Roles = () => [];

    public Func<IEnumerable<RoleAccess>> Accesses = () => [];

    public async Task SetMenu(WebDataService webData) => MenuItems = TypeMenu.GetMenuItems(webData.Meta, this);

    public void SetUrl(string url)
    {
        Url = url;
        if (UserId == Guid.Empty) return;
        _lastVisit = new(UserId, DateTimeOffset.UtcNow, url);
        if (_connected) onlineUsers.Update(SessionId, _lastVisit);
    }

    public override Task OnConnectionUpAsync(Circuit circuit, CancellationToken cancellationToken)
    {
        _connected = true;
        if (_lastVisit is not null) onlineUsers.Update(SessionId, _lastVisit);
        return Task.CompletedTask;
    }

    public override Task OnConnectionDownAsync(Circuit circuit, CancellationToken cancellationToken)
    {
        _connected = false;
        onlineUsers.Update(SessionId, null);
        return Task.CompletedTask;
    }

    public bool IsAdmin() => Roles().Any(x => x.Id.Equals(EnumRole.Administrator.ToGuid()));

    public bool IsRole(Guid roleId) => Roles().Any(x => x.Id.Equals(EnumRole.Administrator.ToGuid()) || x.Id.Equals(roleId));

    public bool IsTicketAccess() => Roles().Any(x => x.Id.Equals(EnumRole.Administrator.ToGuid()) || x.Id.Equals(EnumRole.Architect.ToGuid()) || x.Id.Equals(EnumRole.InformationSecurity.ToGuid()) || x.Id.Equals(EnumRole.NetworkInfrastructure.ToGuid()) || x.Id.Equals(EnumRole.ServerInfrastructure.ToGuid()));

    public bool HasPassportAssignment(Common.Models.ItSystem.ItSystem system) =>
        system.Owners.Any(link => link.UserId == UserId) || system.ExploitationPersons.Any(link => link.UserId == UserId) ||
        system.Teams.Any(link => link.Team?.TeamUsers.Any(member => member.UserId == UserId) == true);

    /// <summary>
    /// Доступ по идентификатору
    /// </summary>
    public bool IsAccess(string access, EnumLevelAccess level) => IsAdmin() || Accesses().Any(x => x.Level.HasFlag(level) && access.StartsWith(x.Access, StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// Доступ по идентификаторам
    /// </summary>
    public bool IsAccess(string[] accesses, EnumLevelAccess level)
    {
        var roleAccesses = Accesses().ToArray();
        return IsAdmin() || accesses.All(access => roleAccesses.Any(x => x.Level.HasFlag(level) && access.StartsWith(x.Access, StringComparison.OrdinalIgnoreCase)));
    }

    /// <summary>
    /// Доступ по типу данных
    /// </summary>
    public bool IsAccess(MetaDataService.Meta? metaType, EnumLevelAccess level) => (metaType?.AccessLevels.HasFlag(level) ?? false) && IsAccess(metaType.Access, level);

    /// <summary>
    /// Доступ по свойству данных
    /// </summary>
    public bool IsAccess(MetaDataService.MetaField? metaField, EnumLevelAccess level) => (metaField?.AccessLevels.HasFlag(level) ?? false) && IsAccess(metaField.Access, level);

    /// <summary>
    /// Доступ по идентификатору в указанных ролях
    /// </summary>
    public bool IsAccess(string access, EnumLevelAccess level, Guid[] roleIds) => Roles().Any(x => roleIds.Contains(x.Id) && x.Accesses.Any(a => a.Level.HasFlag(level) && access.StartsWith(a.Access, StringComparison.OrdinalIgnoreCase)));

    /// <summary>
    /// Доступ по типу данных в указанных ролях
    /// </summary>
    public bool IsAccess(MetaDataService.Meta? metaType, EnumLevelAccess level, Guid[] roleIds) => (metaType?.AccessLevels.HasFlag(level) ?? false) && IsAccess(metaType.Access, level, roleIds);

    /// <summary>
    /// Доступ по свойству данных в указанных ролях
    /// </summary>
    public bool IsAccess(MetaDataService.MetaField? metaField, EnumLevelAccess level, Guid[] roleIds) => (metaField?.AccessLevels.HasFlag(level) ?? false) && IsAccess(metaField.Access, level, roleIds);
}
