using DirectoryGroup = Common.Models.Group.Group;
using DirectoryUser = Common.Models.User.User;
using Front.UniversalTables.Services;

namespace Front.Services;

internal sealed class DirectorySyncService : IDirectorySync, IDisposable
{
    private readonly CurrentUserService _user;
    private readonly BackService _back;
    private readonly WebDataService _cache;

    public DirectorySyncService(CurrentUserService user, BackService back, WebDataService cache)
    {
        _user = user;
        _back = back;
        _cache = cache;
        _cache.WebDataEvent += OnChanged;
    }

    public bool CanSynchronize => _user.IsRole(EnumRole.DirectorySyncOperator.ToGuid());
    public event Action? Changed;

    public Task SynchronizeAsync(Type directory)
    {
        if (!CanSynchronize) throw new InvalidOperationException("Недостаточно прав для синхронизации справочника.");
        if (directory == typeof(DirectoryUser)) return _back.UpdateUsers();
        if (directory == typeof(DirectoryGroup)) return _back.UpdateGroups();
        throw new ArgumentOutOfRangeException(nameof(directory));
    }

    private Task OnChanged(string type, Guid sessionId, Guid userId, EventHubService.Operation operation, string? message)
    {
        if (operation != EventHubService.Operation.NotChange &&
            (type is DirectoryUser.OBJECT_TYPE or DirectoryGroup.OBJECT_TYPE || RoleAccessPolicy.Events.Contains(type)))
            Changed?.Invoke();
        return Task.CompletedTask;
    }

    public void Dispose() => _cache.WebDataEvent -= OnChanged;
}
