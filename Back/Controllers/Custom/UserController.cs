using Microsoft.AspNetCore.Mvc;
using System.Text.Json.Serialization;

namespace Back.Controllers.Custom;

[Route("api/" + Common.Models.User.User.OBJECT_TYPE)]
public class UserController(IDbContextFactory<DataContext> dataContextFactory, IConfiguration configuration, DefaultService defaultService, ConnectionHub hub) : CmdbControllerBase<User>(dataContextFactory, hub)
{
    private readonly IDbContextFactory<DataContext> _dataContextFactory = dataContextFactory;
    private readonly ConnectionHub _hub = hub;
    private readonly string _server = configuration.GetSection("ActiveDirectory:Server").Value ?? throw new Exception("Не найден Active Directory Server.");
    private readonly int _port = configuration.GetSection("ActiveDirectory:Port").Get<int?>() ?? throw new Exception("Не найден Active Directory Port.");
    private readonly string _baseDn = configuration.GetSection("ActiveDirectory:Dn").Value ?? throw new Exception("Не найден Active Directory Dn.");

    /// <summary>
    /// Получить настройки пользователя
    /// </summary>
    [HttpGet, Route("[action]/{userId}")]
    public async Task<IActionResult> GetUserSetting(Guid userId, [FromQuery] string type)
    {
        if (IsFavoriteSetting(type) && !Equals(HttpContext.Items[ClaimsTransformer.TrustedServiceUserKey], userId)) return Forbid();
        using var context = _dataContextFactory.CreateDbContext();
        return Ok(await context.Set<UserSetting>().Where(x => x.UserId.Equals(userId) && x.Type.Equals(type)).Select(x => x.Value).FirstOrDefaultAsync());
    }

    /// <summary>
    /// Сохранить избранное текущего пользователя, если список не изменился в другой вкладке.
    /// </summary>
    [HttpPut, Route("[action]")]
    public async Task<IActionResult> SaveFavoritePages([FromBody] FavoritePagesUpdate update, CancellationToken ct)
    {
        if (HttpContext.Items[ClaimsTransformer.TrustedServiceUserKey] is not Guid userId || userId == Guid.Empty) return Forbid();
        if (update?.Pages is null || update.Previous is null || update.Pages.Any(p =>
            p is null || p.Id == Guid.Empty || !FavoritePage.IsLocalUrl(p.Url) ||
            string.IsNullOrWhiteSpace(p.Name) || string.IsNullOrWhiteSpace(p.Icon)) ||
            update.Pages.DistinctBy(p => p.Id).Count() != update.Pages.Length ||
            update.Pages.DistinctBy(p => p.Url).Count() != update.Pages.Length)
            return BadRequest("Некорректный список избранного.");

        var previous = System.Text.Json.JsonSerializer.Serialize(update.Previous);
        var value = System.Text.Json.JsonSerializer.Serialize(update.Pages);
        await using var db = await _dataContextFactory.CreateDbContextAsync(ct);
        var saved = await db.Database.ExecuteSqlInterpolatedAsync($"""
            MERGE [user].[user_settings] WITH (HOLDLOCK) AS target
            USING (SELECT {userId} AS user_id, {FavoritePage.SettingType} AS type) AS source
            ON target.user_id = source.user_id AND target.type = source.type
            WHEN MATCHED AND target.value COLLATE Latin1_General_100_BIN2 = {previous}
                THEN UPDATE SET value = {value}
            WHEN NOT MATCHED AND {update.Previous.Length} = 0
                THEN INSERT (user_id, type, value) VALUES (source.user_id, source.type, {value});
            """, ct);
        if (saved == 0) return Conflict("Избранное изменилось в другой вкладке.");
        await _hub.SendAsync("UserSettingHub", [userId, FavoritePage.SettingType]);
        return Ok();
    }

    /// <summary>
    /// Добавить или обновить настройки пользователя
    /// </summary>
    [HttpPost, Route("[action]")]
    public async Task<IActionResult> AddOrUpdateUserSetting([FromBody] UserSetting setting, [FromQuery] bool onlyIfMissing = false)
    {
        if (IsFavoriteSetting(setting.Type)) return BadRequest("Для избранного используйте SaveFavoritePages.");
        using var context = _dataContextFactory.CreateDbContext();
        if (onlyIfMissing)
        {
            // Первое открытие в другом circuit или сохранение пользователем может опередить перенос.
            var inserted = await context.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO [user].[user_settings] ([user_id], [type], [value])
                SELECT {setting.UserId}, {setting.Type}, {setting.Value}
                WHERE NOT EXISTS (SELECT 1 FROM [user].[user_settings] WITH (UPDLOCK, HOLDLOCK)
                                  WHERE [user_id] = {setting.UserId} AND [type] = {setting.Type})
                """);
            if (inserted > 0) await _hub.SendAsync("UserSettingHub", [setting.UserId, setting.Type]);
            return await GetUserSetting(setting.UserId, setting.Type);
        }
        await context.TransactionAsync(async () =>
        {
            var updated = await context.Set<UserSetting>().Where(x => x.UserId == setting.UserId && x.Type == setting.Type)
                .ExecuteUpdateAsync(update => update.SetProperty(x => x.Value, setting.Value));
            if (updated == 0)
            {
                context.Add(setting);
                await context.SaveChangesAsync();
            }
        }, System.Data.IsolationLevel.Serializable);
        await _hub.SendAsync("UserSettingHub", [setting.UserId, setting.Type]);
        return Ok();
    }

    /// <summary>
    /// Удалить настройки пользователя
    /// </summary>
    [HttpPost, Route("[action]")]
    public async Task<IActionResult> DeleteUserSetting([FromBody] UserSetting setting)
    {
        if (IsFavoriteSetting(setting.Type)) return BadRequest("Для избранного используйте SaveFavoritePages.");
        using var context = _dataContextFactory.CreateDbContext();
        await context.Set<UserSetting>().Where(x => x.UserId.Equals(setting.UserId) && x.Type.Equals(setting.Type)).ExecuteDeleteAsync();
        await _hub.SendAsync("UserSettingHub", [setting.UserId, setting.Type]);
        return Ok();
    }

    private static bool IsFavoriteSetting(string? type) =>
        string.Equals(type?.TrimEnd(), FavoritePage.SettingType, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Обновить пользователей
    /// </summary>
    [HttpPut, Route("[action]")]
    [ServiceFilter<DirectorySyncFilter<User>>]
    public async Task<IActionResult> UpdateOut()
    {
        var ous = (await defaultService.GetValue("USER_DN")).JsonDeserialize(Array.Empty<string>());
        var exceptions = (await defaultService.GetValue("USER_DN_EXCEPTIONS")).JsonDeserialize(Array.Empty<string>());
        var userWhenChanged = DateTime.TryParse(await defaultService.GetValue("USER_WHEN_CHANGED"), out var result) ? result : new DateTime(1990, 1, 1);
        if (ous.Length == 0) return Conflict("Не указаны DN для поиска.");
        using var context = _dataContextFactory.CreateDbContext();
        var parameter = new Parameter { Context = context, HttpContext = HttpContext };
        var whenChanged = userWhenChanged;
        using var ad = new ActiveDirectoryService(_server, _port, _baseDn);

        var tasks = ous.Select(async ou => (await ad.GetAttributesFromCollection($"(&(objectCategory=person)(objectClass=user)(whenChanged>={userWhenChanged:yyyyMMddHHmmss}.0Z))", ["objectGUID", "whenChanged", "sAMAccountName", "mail",
            "sn", "givenName", "middleName", "title", "department", "info", "thumbnailPhoto", "telephoneNumber", "mobile", "userAccountControl", "manager", "distinguishedName"], ou)).Select(x => new User
        {
            Id = new Guid((byte[])x["objectGUID"]!),
            WhenChanged = (DateTime)x["whenChanged"]!,
            Login = ((string)x["sAMAccountName"]!).ToUpper(),
            Mail = (string?)x["mail"] ?? string.Empty,
            LastName = (string?)x["sn"] ?? string.Empty,
            FirstName = (string?)x["givenName"] ?? string.Empty,
            MiddleName = (string?)x["middleName"] ?? string.Empty,
            Title = (string?)x["title"] ?? string.Empty,
            DepartmentName = (string?)x["department"] ?? string.Empty,
            DepartmentFullName = (string?)x["info"] ?? string.Empty,
            Manager = (string?)x["manager"] ?? string.Empty,
            Telephone = (string?)x["telephoneNumber"] ?? string.Empty,
            Mobile = (string?)x["mobile"] ?? string.Empty,
            Photo = (byte[]?)x["thumbnailPhoto"] ?? [],
            DistinguishedName = (string)x["distinguishedName"]!,
            Disable = ((int)x["userAccountControl"]! & 2) > 0,
            Deleted = false
        })).ToArray();
        await Task.WhenAll(tasks);
        var adUsers = tasks.SelectMany(x => x.Result).Where(x => exceptions.Length == 0 || !exceptions.Any(e => x.DistinguishedName.EndsWith(e, StringComparison.OrdinalIgnoreCase))).ToArray();
        var adIds = adUsers.Select(x => x.Id);
        var entities = await parameter.Context.Set<User>().Where(x => adIds.Contains(x.Id)).ToArrayAsync();
        foreach (var adUser in adUsers)
        {
            whenChanged = whenChanged < adUser.WhenChanged ? adUser.WhenChanged : whenChanged;

            var entity = entities.FirstOrDefault(x => x.Id.Equals(adUser.Id));
            if (entity == null) parameter.Context.Set<User>().Add(adUser);
            else parameter.Context.Entry(entity).CurrentValues.SetValues(adUser);
        }

        // отметить удаленных
        var deleteUsers = (await ad.GetDeletedUsers(userWhenChanged)).ToDictionary(x => new Guid((byte[])x["objectGUID"]!), x => (DateTime)x["whenChanged"]!);
        var dbUsers = await parameter.Context.Set<User>().Where(x => deleteUsers.Keys.Contains(x.Id)).ToArrayAsync();
        foreach (var dbUser in dbUsers)
        {
            dbUser.WhenChanged = deleteUsers[dbUser.Id];
            whenChanged = whenChanged < dbUser.WhenChanged ? dbUser.WhenChanged : whenChanged;
            dbUser.Deleted = true;
        }

        await Save(parameter, true);
        await defaultService.SetValue("USER_WHEN_CHANGED", whenChanged.ToString("yyyy-MM-ddTHH:mm:ss.fff"));
        return Ok();
    }
}
