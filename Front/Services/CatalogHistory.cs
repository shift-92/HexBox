using Common.Interfaces.Models;
using Front.UniversalTables.Configuration;
using Front.UniversalTables.Drafts;
using Front.UniversalTables.Models;
using System.ComponentModel;

namespace Front.Services;

public sealed class CatalogHistory<T> where T : class, IModel
{
    private readonly CatalogTableData<T> _data;
    private readonly CurrentUserService _user;
    private readonly MetaDataService.Meta? _meta;
    private readonly Dictionary<string, TableColumn> _columns;
    private readonly TableColumn[] _tableColumns;

    public CatalogHistory(CatalogTableData<T> data, CurrentUserService user, MetaDataService.Meta? meta, IEnumerable<TableColumn> columns)
    {
        _data = data;
        _user = user;
        _meta = meta;
        _columns = new(StringComparer.Ordinal);
        _tableColumns = columns.ToArray();
        foreach (var column in _tableColumns)
            if (FieldName(column) is { } field && typeof(T).GetProperty(field) is { } property &&
                !property.IsDefined(typeof(HistoryIgnoreAttribute), true))
                _columns.TryAdd(field, column);
    }

    public static string? FieldName(TableColumn? column) =>
        column is { IsComputed: false, Collection: null } ? column.Reference?.ForeignKeyPath ?? column.PropertyPath : null;

    internal bool IsTemporal => _meta?.IsTemporal == true;
    internal bool CanViewDeleted => IsTemporal && _user.IsAccess(_meta, EnumLevelAccess.History) && CanViewHistoryField(nameof(IModel.Id)) &&
        CanViewHistoryField(nameof(IAuditable.PeriodEnd));
    internal bool CanViewDeletedBy => CanViewHistoryField(nameof(IAuditable.UserBy));

    private bool CanViewHistoryField(string name)
    {
        var field = _meta?.Fields.FirstOrDefault(f => f.Name == name);
        return _user.IsAccess(field, EnumLevelAccess.Read) && _user.IsAccess(field, EnumLevelAccess.History);
    }

    internal string[] DeletedFields() => _columns.OrderBy(pair => pair.Value.Order)
        .Where(pair => pair.Value.Visible && pair.Key is not (nameof(IModel.Id) or nameof(IAuditable.PeriodStart) or
            nameof(IAuditable.PeriodEnd) or nameof(IAuditable.UserBy) or nameof(IAuditable.ServiceBy) or nameof(ISequence.SequenceId)) &&
            CanViewHistoryField(pair.Key)).Select(pair => pair.Key).ToArray();

    public string[] FieldsFor(Guid id, string? field)
    {
        if (_meta is null || !_data.Rows(typeof(T)).Cast<T>().Any(row => row.Id == id) ||
            (field is null && !_user.IsAccess(_meta, EnumLevelAccess.History))) return [];

        return [.. _meta.Fields.Where(f => (field is null || f.Name == field) && _columns.ContainsKey(f.Name) &&
            _user.IsAccess(f, EnumLevelAccess.Read) && _user.IsAccess(f, EnumLevelAccess.History)).Select(f => f.Name)];
    }

    public string Title(string field) => _columns[field].Title;

    public bool CanRestore(Guid id, string field)
    {
        if (!_data.Registration.CatalogHistoryRestore || !_columns.TryGetValue(field, out var column) ||
            !column.CellEditable || !_data.CanWriteField(typeof(T), field) ||
            FieldsFor(id, field).Length == 0 || !_data.CanEdit(new(_data.Registration.ObjectType, id))) return false;
        if (column.Disabled is null) return true;
        var row = _data.Rows(typeof(T)).Cast<T>().Single(item => item.Id == id);
        var draft = FormDraft.ForCell(_data.Registration, _tableColumns, _data.Context, row, column);
        return !draft.IsDisabled(draft.GetField(column.Id));
    }

    public CommandEnvelope? RestoreCommand(Guid id, string field, string? value)
    {
        if (!CanRestore(id, field)) throw new InvalidOperationException("Восстановление поля недоступно.");
        var row = _data.Rows(typeof(T)).Cast<T>().Single(item => item.Id == id);
        var column = _columns[field];
        var draft = FormDraft.ForCell(_data.Registration, _tableColumns, _data.Context, row, column);
        var type = FormDraft.EditType(column);
        var actual = Nullable.GetUnderlyingType(type) ?? type;
        var restored = value is null || actual == typeof(string) ? value : TypeDescriptor.GetConverter(actual).ConvertFromInvariantString(value);
        draft.SetValue(draft.GetField(column.Id), restored);
        var request = draft.Build(_data);
        return request.Fields.Count == 0 ? null : CommandEnvelope.Create(_data.Context, request);
    }

    internal bool IsUserReference(string field) => _columns[field].Reference?.TargetType == typeof(Common.Models.User.User);

    public string? FormatValue(string field, string? value)
    {
        var column = _columns[field];
        if (column.BooleanLabels is { } labels && bool.TryParse(value, out var flag)) return labels.Format(flag);
        return column.Reference is { } link && Guid.TryParse(value, out var id)
            ? _data.ResolveReference(link.TargetType, id)?.Label ?? value
            : value;
    }
}
