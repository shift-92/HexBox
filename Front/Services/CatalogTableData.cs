using DirectoryGroup = Common.Models.Group.Group;
using Common.Models.Team;
using TeamModel = Common.Models.Team.Team;
using DirectoryUser = Common.Models.User.User;
using Front.Models.Cmdb.ItSystem;
using Common.Models.Rule;
using IpModel = Common.Models.Ip.Ip;
using Common.Interfaces.Models;
using Front.UniversalTables.Configuration;
using Front.UniversalTables.Models;
using Front.UniversalTables.Services;

namespace Front.Services;

public interface ICatalogTableData : ITableDataSource
{
    ModelRegistration Registration { get; }
    IReadOnlyList<TableColumn> CollectionColumns { get; }
    long Version { get; }
    bool Observes(string type);
    void RefreshRows();
    bool ReadOnly { get; }
    bool CanEditRows { get; }
    bool CanCreateRows { get; }
    bool CanDeleteRows { get; }
    CatalogDeleteTarget? DeletionTarget(object row);
    CatalogDeleteTarget? DeletionTarget(TableKey key);
    Task<DeletePreview> PreviewDeleteAsync(TableKey root, CancellationToken ct);
    Task<DeletePreview> PreviewDeleteManyAsync(IReadOnlyList<CatalogDeleteTarget> targets, CancellationToken ct);
    ITableDataSource CreationData();
    internal TableNotice? ChangeNotice(WebDataService.CatalogChange change);
}

public sealed class CatalogTableData<T> : ICatalogTableData where T : class, IModel
{
    private readonly WebDataService _webData;
    private readonly CatalogCache _setting;
    private readonly CurrentUserService _user;
    private readonly TableModelRegistry _registry;
    private readonly ReferenceBinding[] _links;
    private readonly string[] _editableFields;
    private readonly bool _canFillCreationForm;
    private readonly Func<T, bool>? _rowFilter;
    private readonly Func<IEnumerable<IModel>>? _linkedRows;
    private readonly IServiceProvider _services;
    private readonly bool _ownedTeamsOnly;
    private readonly Guid? _memberTeam;
    private bool OwnMemberTeam => _memberTeam is Guid teamId && _user.OwnsTeam(teamId);
    private bool OwnerScope => _ownedTeamsOnly && _user.OwnedTeams().Any() || OwnMemberTeam;
    public bool ReadOnly { get; init; }
    internal Func<IModel, bool>? EditReferenceFilter { get; init; }
    public bool IsCatalogCreation { get; }
    private IReadOnlyList<T> _rows = [];
    private Dictionary<Guid, T>? _rowsById;
    private Dictionary<(Type Type, Guid Id), IModel> _references = [];
    public long Version { get; private set; }
    public string DisplayName => _setting.DisplayName;
    public bool Observes(string type) => _setting.EventTypes.Contains(type, StringComparer.OrdinalIgnoreCase);

    public TableContext Context { get; }
    public bool HasAccess { get; }
    public event Action<DataInvalidation>? Invalidated;

    public CatalogTableData(WebDataService webData, CurrentUserService user, TableModelRegistry registry, IServiceProvider services,
        Func<T, bool>? rowFilter = null, bool forCreation = false)
        : this(webData, user, registry, services, rowFilter, forCreation, null) { }

    internal CatalogTableData(WebDataService webData, CurrentUserService user, TableModelRegistry registry, IServiceProvider services,
        Func<T, bool>? rowFilter, bool forCreation, Func<IEnumerable<IModel>>? linkedRows, bool ownedTeamsOnly = false, Guid? memberTeam = null)
    {
        _webData = webData;
        _setting = webData.GetCache(typeof(T));
        _user = user;
        _registry = registry;
        _ownedTeamsOnly = ownedTeamsOnly && typeof(T) == typeof(TeamModel);
        _memberTeam = typeof(T) == typeof(TeamUser) ? memberTeam : null;
        _rowFilter = rowFilter;
        _linkedRows = linkedRows;
        _services = services;
        IsCatalogCreation = forCreation;
        Context = new(TableMode.Live, user.UserId) { IsCatalog = true };
        HasAccess = CanReadReferenceType(typeof(T));
        var columns = HasAccess ? registry.Get(typeof(T)).CreateColumns(services, this) : [];
        CollectionColumns = columns.Where(column => column.Collection is not null).ToArray();
        _links = columns.Select(column => column.Reference).OfType<ReferenceBinding>().ToArray();
        _editableFields = columns.Where(column => column.CellEditable).Select(column => column.SettingsField).ToArray();
        _canFillCreationForm = HasAccess && CatalogFieldAccess.CanFillCreationForm(Registration, services, webData, user, this);
        RefreshRows();
    }

    private MetaDataService.Meta? Meta(Type type) => _webData.Meta.MetaData.GetValueOrDefault(_webData.GetCache(type).Name);

    public bool CanReadReferenceType(Type type) => CatalogFieldAccess.CanReadModel(_user, Meta(type)) ||
        OwnerScope && (type == typeof(TeamModel) || type == typeof(TeamUser) || type == typeof(DirectoryUser) ||
            _ownedTeamsOnly && (type == typeof(TeamGroup) || type == typeof(DirectoryGroup)));

    public bool CanReadField(Type type, string property)
    {
        var separator = property.IndexOf('.');
        if (separator < 0) return HasAccess && (_user.IsAccess(Meta(type)?.Fields.FirstOrDefault(field => field.Name == property), EnumLevelAccess.Read) ||
            OwnerScope && (type == typeof(TeamModel) && property is nameof(TeamModel.Name) or nameof(TeamModel.GroupId) ||
                type == typeof(TeamUser) && property is nameof(TeamUser.TeamId) or nameof(TeamUser.UserId)));
        var navigation = property[..separator];
        var key = type.GetProperty(nameof(IModel.Id));
        return key is not null && ColumnMetadata.StringArgument(key, nameof(Common.Attributes.MainObjectAttribute)) == navigation &&
            CanReadField(type, key.Name) && type.GetProperty(navigation) is { } target &&
            CanReadField(target.PropertyType, property[(separator + 1)..]);
    }

    public bool CanReadCollection(Type elementType, string foreignKey) => HasAccess && CanReadReferenceType(elementType);
    public bool CanReadCollectionItem(IModel item) => _webData.GetData().TryGetValue(item.GetObjectType(), out var setting)
        && setting.CanReadRow(item, _user) && (!OwnerScope || item switch
        {
            TeamModel team => _user.OwnsTeam(team.Id),
            TeamUser member => _user.OwnsTeam(member.TeamId),
            _ => true
        });

    public IModel? FindReadableItem(Type type, Guid id)
    {
        if (!HasAccess || !CanReadReferenceType(type) ||
            !_webData.GetData().TryGetValue(_registry.Get(type).ObjectType, out var setting)) return null;
        return setting.Rows.FirstOrDefault(item => item.Id == id && CanReadCollectionItem(item));
    }

    public int CountReadableItems(Type type, IEnumerable<IModel> items) => items.Count(CanReadCollectionItem);

    public void RefreshRows()
    {
        List<T> rows = !HasAccess ? [] : _linkedRows is null ? _webData.GetList<T>(_user)
            : _linkedRows().Cast<T>().Where(row => CanReadCollectionItem(row)).ToList();
        if (_ownedTeamsOnly) rows.RemoveAll(row => !_user.OwnsTeam(row.Id));
        if (_rowFilter is not null) rows.RemoveAll(row => !_rowFilter(row));
        // Индексируем только ссылки из доступных колонок и строк текущей выборки.
        var references = new Dictionary<(Type, Guid), IModel>();
        foreach (var row in rows)
            foreach (var link in _links)
                if (link.ReadNavigation?.Invoke(row) is IModel item)
                    references.TryAdd((link.TargetType, item.Id), item);
        _rows = rows;
        _rowsById = null;
        _references = references;
        Version++;
        Invalidated?.Invoke(new(new HashSet<string> { _setting.Name }, Version));
    }

    public IReadOnlyList<object> Rows(Type type) => type == typeof(T) ? _rows : [];
    public ModelRegistration Registration => _registry.Get(typeof(T));
    public IReadOnlyList<TableColumn> CollectionColumns { get; }
    public bool CanCreateRows => !ReadOnly && HasAccess && Registration.CatalogCreate && (OwnMemberTeam || _canFillCreationForm &&
        _user.IsAccess(Meta(typeof(T)), EnumLevelAccess.Add)) && Registration.AvailableCreationKey(_rows) != Guid.Empty;
    public bool CanDeleteRows => !ReadOnly && CatalogFieldAccess.CanManage(_user, _setting.Name) && HasAccess && Registration.CatalogDelete is not null && (OwnMemberTeam || _user.IsAccess(Meta(typeof(T)), EnumLevelAccess.Remove));
    private T? DeletableRow(TableKey key)
    {
        if (key.ObjectType != _setting.Name || !CanDeleteRows || Registration.CatalogDelete!.ProtectedKeys?.Contains(key.Id) == true)
            return null;
        _rowsById ??= _rows.ToDictionary(row => row.Id);
        return _rowsById.TryGetValue(key.Id, out var item) && item is not TeamUser { Team.GroupId: not null } &&
            CanReadCollectionItem(item) && _rowFilter?.Invoke(item) != false ? item : null;
    }

    public bool CanDelete(TableKey key) => DeletableRow(key) is not null;
    public CatalogDeleteTarget? DeletionTarget(object row) => row is T item && _rows.Contains(item)
        ? DeletionTarget(new TableKey(_setting.Name, item.Id)) : null;
    public CatalogDeleteTarget? DeletionTarget(TableKey key)
    {
        var registration = Registration;
        if (DeletableRow(key) is not { } item || registration.CatalogDelete is not { } fields) return null;

        var name = ReadableLabel(item, fields.Label);
        var parents = fields.Parents.ToDictionary(field => field, field => (Guid?)typeof(T).GetProperty(field)!.GetValue(item));
        var labels = parents.Where(p => p.Value.HasValue).Select(p =>
            ReadableLabel(item, p.Key) is { Length: > 0 } label ? label : CanReadField(typeof(T), p.Key) ? p.Value.ToString() : "Название недоступно");
        return new(new(_setting.Name, item.Id), parents,
            $"{registration.Title} — {(string.IsNullOrWhiteSpace(name) ? item.Id.ToString() : name)}",
            string.Join(", ", labels.DefaultIfEmpty("Не указан")), fields.ConfirmationMessage);
    }
    public async Task<DeletePreview> PreviewDeleteAsync(TableKey root, CancellationToken ct)
    {
        var path = $"{root.ObjectType}/CatalogDeleteDependencies/{root.Id}";
        var json = await _services.GetRequiredService<BackService>().Get(path, ct: ct);
        var dependencies = System.Text.Json.JsonSerializer.Deserialize<Common.Models.CatalogDeleteDependencies>(json, TableJson.Options)
            ?? throw new InvalidOperationException("Не удалось получить зависимости.");
        var allowed = dependencies.Groups.Length == 0 && !dependencies.HasHiddenDependencies;
        return new DeletePreview(allowed, null, [], [root]) { CatalogDependencies = dependencies };
    }

    public async Task<DeletePreview> PreviewDeleteManyAsync(IReadOnlyList<CatalogDeleteTarget> targets, CancellationToken ct)
    {
        if (targets.Any(target => !CanDelete(target.Row)))
            return new(false, "Одна из выбранных записей недоступна для удаления.", [], []);
        var blocked = await _services.GetRequiredService<BackService>().GetBulkDeleteDependencies(_setting.Name,
            targets.Select(target => target.Row.Id).ToArray(), ct);
        return new(blocked.Count == 0, blocked.Count == 0 ? null : "Сначала удалите или отвяжите зависимые записи.", [], [])
            { BlockedCatalogRows = blocked };
    }

    private string? ReadableLabel(T item, string field)
    {
        if (!CanReadField(typeof(T), field)) return null;
        var link = _links.FirstOrDefault(link => link.ForeignKeyPath == field);
        if (link is null) return typeof(T).GetProperty(field)?.GetValue(item)?.ToString();
        if (!CanReadReferenceType(link.TargetType) || link.ReadNavigation?.Invoke(item) is not IModel target ||
            !_webData.GetData().TryGetValue(target.GetObjectType(), out var setting) || !setting.CanReadRow(target, _user)) return null;
        if (link.CatalogLabel is { } label) return label(target);
        return setting.ReadableName(target, name => CanReadField(link.TargetType, name));
    }

    TableNotice? ICatalogTableData.ChangeNotice(WebDataService.CatalogChange change)
    {
        if (change.Type != _setting.Name || Registration.CatalogDelete is not { } fields ||
            !HasAccess || !CanReadReferenceType(typeof(T))) return null;
        var previous = _rowFilter is not null && change.Operation == EventHubService.Operation.Update
            ? _rows.Select(row => row.Id).ToHashSet() : null;
        var rows = change.Rows.OfType<T>().Where(row => CanReadCollectionItem(row) &&
            (_rowFilter?.Invoke(row) != false || previous?.Contains(row.Id) == true)).ToArray();
        if (rows.Length == 0) return null;
        var operation = change.Operation switch
        {
            EventHubService.Operation.Add => "Добавлено",
            EventHubService.Operation.Update => "Изменено",
            EventHubService.Operation.Delete => "Удалено",
            _ => null
        };
        if (operation is null) return null;
        var actor = "Автор не указан";
        if (change.UserId != Guid.Empty)
        {
            actor = "Пользователь";
            if (change.UserId == _user.UserId) actor = "Вы";
            else if (CanReadReferenceType(typeof(DirectoryUser)) &&
                _webData.User.FindById(change.UserId) is { } user && CanReadCollectionItem(user))
            {
                var name = user.ReadableName(field => CanReadField(typeof(DirectoryUser), field));
                if (!string.IsNullOrWhiteSpace(name)) actor = name;
            }
        }
        var message = $"{operation} строк: {rows.Length}";
        if (rows.Length == 1 && _rowFilter?.Invoke(rows[0]) != false &&
            ReadableLabel(rows[0], fields.Label) is { } label && !string.IsNullOrWhiteSpace(label))
            message += $" · {label}";
        return TableNotice.ByUser(DateTimeOffset.UtcNow, change.UserId, actor, message, change.ActionId) with { AffectedRows = rows.Length };
    }
    public ITableDataSource CreationData() => new CatalogTableData<T>(_webData, _user, _registry, _services, _rowFilter, forCreation: true, linkedRows: null, memberTeam: _memberTeam) { ReadOnly = this.ReadOnly };
    public bool CanWriteField(Type type, string property) => !ReadOnly && (CatalogFieldAccess.CanWrite(_webData, _user, _webData.GetCache(type).Name, property, IsCatalogCreation) ||
        type == typeof(T) && (IsCatalogCreation && OwnMemberTeam && property is nameof(TeamUser.TeamId) or nameof(TeamUser.UserId) ||
            !IsCatalogCreation && type == typeof(TeamModel) && property == nameof(TeamModel.GroupId) && _user.OwnedTeams().Any()));
    public bool CanEditRows => _editableFields.Any(property => CanWriteField(typeof(T), property));
    internal bool CanEditColumn(string field) => _editableFields.Contains(field) && CanWriteField(typeof(T), field);
    internal bool CanEditGroup(Guid teamId) => !ReadOnly && (_user.OwnsTeam(teamId) ||
        CatalogFieldAccess.CanWrite(_webData, _user, TeamModel.OBJECT_TYPE, nameof(TeamModel.GroupId)));
    public bool CanEdit(TableKey key) => key.ObjectType == _setting.Name && CanEditRows &&
        (typeof(T) != typeof(TeamModel) || _editableFields.Any(field => field != nameof(TeamModel.GroupId)) || CanEditGroup(key.Id)) &&
        _rows.Any(row => row.Id == key.Id && (_rowFilter?.Invoke(row) ?? true) && CanReadCollectionItem(row));
    public RowState GetRowState(TableKey key) => new(false, false);
    public CellDifference GetDifference(CellKey key) => CellDifference.None;
    public ReferenceOption? ResolveReference(Type type, Guid id) =>
        _references.TryGetValue((type, id), out var item) && CanReadCollectionItem(item) ? CatalogOption(type, item) : null;
    public IReadOnlyList<ReferenceOption> ReferenceOptions(Type type) =>
        [.. _references.Where(pair => pair.Key.Type == type && CanReadCollectionItem(pair.Value)).Select(pair => CatalogOption(type, pair.Value))];
    public IReadOnlyDictionary<Guid, string> ExportReferenceLabels(Type type) =>
        ReadableOptions(type, null, forExport: true).ToDictionary(option => option.Id, option => option.Label);
    public IEnumerable<ReferenceOption> EditReferenceOptions(Type type) =>
        CanEditReference(type) ? ReadableOptions(type, null) : [];
    public ReferenceOption? ResolveEditReference(Type type, Guid id) =>
        CanEditReference(type) ? ReadableOptions(type, id).FirstOrDefault() : null;

    private bool CanEditReference(Type type) => _links.Any(link => link.TargetType == type &&
        _editableFields.Contains(link.ForeignKeyPath) && CanWriteField(typeof(T), link.ForeignKeyPath));

    private IEnumerable<ReferenceOption> ReadableOptions(Type type, Guid? id, bool forExport = false)
    {
        if (!HasAccess || Meta(type) is not { } meta) yield break;
        var setting = _webData.GetCache(type);

        var fullLabel = forExport ? _user.IsAdmin() : _user.IsAccess(meta, EnumLevelAccess.Read);
        var readable = fullLabel ? null :
            meta.Fields.Where(f => _user.IsAccess(f, EnumLevelAccess.Read)).Select(f => f.Name).ToHashSet();
        if (readable is { Count: 0 } && !(OwnerScope && !forExport && CanReadReferenceType(type))) yield break;
        var catalogLabel = _links.FirstOrDefault(link => link.TargetType == type)?.CatalogLabel;
        HashSet<Guid>? directoryGroups = null;
        if (!forExport && typeof(T) == typeof(TeamModel) && type == typeof(TeamGroup) && CanReadReferenceType(typeof(DirectoryGroup)))
        {
            directoryGroups = [];
            var showName = CanReadField(typeof(DirectoryGroup), nameof(DirectoryGroup.Name));
            var showId = CanReadField(typeof(DirectoryGroup), nameof(DirectoryGroup.Id));
            var showPath = CanReadField(typeof(DirectoryGroup), nameof(DirectoryGroup.DistinguishedName));
            foreach (var group in _webData.GetList<DirectoryGroup>(_user))
            {
                if (group.Id == Guid.Empty || group.Deleted || id.HasValue && group.Id != id) continue;
                var name = showName ? group.Name : group.Id.ToString();
                var target = new TeamGroup { Id = group.Id, Name = name };
                if (EditReferenceFilter?.Invoke(target) == false) continue;
                directoryGroups.Add(group.Id);
                yield return new(group.Id, name)
                {
                    Item = target,
                    Description = Common.Models.ModelDescription.Join(showName ? group.Name : null, showId ? group.Id.ToString() : null),
                    DirectoryPath = showPath ? group.DistinguishedName : null
                };
            }
        }
        foreach (var item in setting.Rows)
        {
            if ((id.HasValue && item.Id != id) || item.Id == Guid.Empty || directoryGroups?.Contains(item.Id) == true || !CanReadCollectionItem(item) ||
                (!forExport && EditReferenceFilter?.Invoke(item) == false)) continue;
            if (catalogLabel is not null) yield return CatalogLabelOption(item, catalogLabel, item);
            else if (HasRelatedLabel(item)) yield return Option(item);
            else if (readable is null) yield return forExport ? new(item.Id, item.ToString()) : Option(item);
            else
            {
                var label = setting.ReadableName(item, readable.Contains);
                yield return new ReferenceOption(item.Id, string.IsNullOrWhiteSpace(label) ? item.Id.ToString() : label) { Item = item };
            }
        }
    }

    private ReferenceOption CatalogOption(Type type, IModel item) =>
        _links.FirstOrDefault(link => link.TargetType == type)?.CatalogLabel is { } label
            ? CatalogLabelOption(item, label, type == typeof(DirectoryUser) ? item : null) : Option(item);

    private ReferenceOption CatalogLabelOption(IModel item, Func<IModel, string?> format, IModel? optionItem)
    {
        var label = format(item) ?? item.Id.ToString();
        return new(item.Id, label)
        {
            Item = optionItem,
            Description = HasRelatedLabel(item) ? _webData.PassportReference(item, _user)?.Description ?? label : label
        };
    }

    private static bool HasRelatedLabel(IModel item) => PassportLabels.Supports(item) || item is IpModel
        or RuleServerNet or RuleExternalNet or RuleExternalIp or RuleUserNet or RuleUserNetAccess or RuleNetObjectSubnet;

    private ReferenceOption Option(IModel item) => HasRelatedLabel(item)
        ? _webData.PassportReference(item, _user) ?? new(item.Id, item.Id.ToString())
        : new(item.Id, item.ToString())
        { Description = item.ToDescription(), Item = item };
}
