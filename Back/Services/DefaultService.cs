using System.Collections.ObjectModel;

namespace Back.Services;
// LOG_STORAGE
// USER_DN
// USER_DN_EXCEPTIONS
public class DefaultService(IDbContextFactory<DataContext> dataContextFactory)
{
    public const string ACCESS = "cmdb";
    public const string ACCESS_USER = "cmdb_user";
    public const string ACCESS_ALL = $"{ACCESS},{ACCESS_USER}";

    public const string ALL_USERS = "Все пользователи";
    public const string ADMINISTRATOR = "Администратор";
    public const string OWNER_IT_SYSTEM = "Владелец ИТ-системы";

    public const string ADD = "add";
    public const string UPDATE = "update";
    public const string DELETE = "delete";
    public static readonly ReadOnlyDictionary<string, int> Operations = new(new Dictionary<string, int> { { ADD, 1 }, { UPDATE, 2 }, { DELETE, 3 } });

    private Dictionary<string, string> _defaultValues = [];
    private bool _load;

    public async Task<string> GetValue(string key)
    {
        await Load();
        return _defaultValues[key];
    }

    public async Task SetValue(string key, string value)
    {
        await Load();
        using var context = dataContextFactory.CreateDbContext();
        var db = await context.Set<DefaultSetting>().FirstOrDefaultAsync(x => x.Key.Equals(key));
        if (db == null) context.Add(new DefaultSetting { Key = key, Value = value });
        else
        {
            db.Value = value;
            context.Update(db);
        }
        await context.SaveChangesAsync();

        if (!_defaultValues.TryAdd(key, value)) _defaultValues[key] = value;
    }

    public async Task SetValues(Dictionary<string, string> settings)
    {
        await Load();

        using var context = dataContextFactory.CreateDbContext();
        var dbs = await context.Set<DefaultSetting>().Where(x => settings.Keys.Contains(x.Key)).ToArrayAsync();
        foreach (var setting in settings)
        {
            var db = dbs.FirstOrDefault(x => x.Key.Equals(setting.Key));
            if (db == null) context.Add(new DefaultSetting { Key = setting.Key, Value = setting.Value });
            else
            {
                db.Value = setting.Value;
                context.Update(db);
            }
        }
        await context.SaveChangesAsync();

        foreach (var setting in settings) if (!_defaultValues.TryAdd(setting.Key, setting.Value)) _defaultValues[setting.Key] = setting.Value;
    }

    private async Task Load()
    {
        while (_load) await Task.Delay(100);
        if (_defaultValues.Count == 0) await GetDefaultValues();
        if (_defaultValues.Count == 0) throw new InvalidOperationException("Не удалось получить значения по умолчанию.");
    }

    private async Task GetDefaultValues()
    {
        _load = true;
        using var context = dataContextFactory.CreateDbContext();
        _defaultValues = await context.Set<DefaultSetting>().ToDictionaryAsync(x => x.Key, x => x.Value);
        _load = false;
    }
}