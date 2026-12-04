using Common.Interfaces.Models;
using Front.UniversalTables.Configuration;
using Front.UniversalTables.Drafts;
using Front.UniversalTables.Models;

namespace Front.UniversalTables.Services;

public sealed record FormSession(FormDraft Draft,IReadOnlyList<TableColumn> Columns)
{
    public string? HiddenColumn { get; init; }
}

public sealed class DraftFactory(TableModelRegistry registry,IServiceProvider services,ITableDefaultsProvider defaults)
{
    public FormSession Create(Type type,ITableDataSource data,ChangeKind kind,object? source=null,
        IReadOnlyDictionary<string,object?>? fixedValues=null,bool includeCollections=true)
    {
        var registration=registry.Get(type);
        var columns=registration.CreateColumns(services,data);
        Guid? newId = null;
        if (data.Context.IsCatalog && kind is ChangeKind.Add or ChangeKind.Copy)
        {
            if (registration.CatalogCreationKeys is not null)
            {
                newId = registration.AvailableCreationKey(data.Rows(type));
                if (newId == Guid.Empty) throw new InvalidOperationException("Все ключи справочника заняты.");
            }
            columns = columns.Where(c => c.FormEditable == true).ToArray();
            if (fixedValues is { Count: > 0 })
            {
                var values = new Dictionary<string, object?>(fixedValues);
                foreach (var (key, id) in fixedValues)
                {
                    var link = columns.FirstOrDefault(c => c.SettingsField == key)
                        ?? throw new InvalidOperationException("Нет доступа к полю родителя.");
                    if (link.InheritFromFixedParent is not { } field) continue;
                    var inherited = columns.FirstOrDefault(c => c.SettingsField == field);
                    if (id is not Guid parentId || link.Reference is not { } reference || inherited?.Reference is not { } inheritedLink ||
                        !data.CanReadField(reference.TargetType, field) ||
                        data.ResolveEditReference(reference.TargetType, parentId)?.Item is not { } parent ||
                        FormDraft.ReadPath(parent, field) is not Guid value || data.ResolveEditReference(inheritedLink.TargetType, value) is null)
                        throw new InvalidOperationException("Недоступно связанное поле родителя: " + field);
                    if (values.TryGetValue(field, out var supplied) && !Equals(supplied, value))
                        throw new InvalidOperationException("Значение поля не соответствует родителю: " + inherited.Title);
                    values[field] = value;
                }
                fixedValues = values;
            }
        }
        var draft=new FormDraft(registration,columns,data.Context,kind,source,
            defaults.Defaults(type,kind),fixedValues,newId);
        foreach(var field in draft.Fields)
        {
            if(kind != ChangeKind.Edit && field.Column.Reference is { } reference && !reference.CanBeEmpty(data.Context) &&
                field.Value is Guid id && id==Guid.Empty)
            {
                // Do not silently submit Guid.Empty when a required FK has not been selected.
                field.Value=null;
            }
        }
        if(includeCollections && !data.Context.IsCatalog)
        {
            foreach(var column in columns.Where(c=>c.FormVisible && c.Collection is not null))
            {
                if(column.PropertyPath.Contains('.')) continue;
                var child=registry.Get(column.Collection!.ElementType);
                var children=data.Rows(child.Type).Where(row=>
                    !data.GetRowState(new TableKey(child.ObjectType,((IModel)row).Id)).IsDeleted);
                draft.Collections.Add(new CollectionDraft(draft,column,child,child.CreateColumns(services,data),children,defaults));
            }
        }
        return new(draft,columns);
    }
    public void ValidateSubmission(FormDraft draft,ITableDataSource data)
    {
        if(draft.Context!=data.Context) throw new InvalidOperationException("Контекст формы изменился. Откройте форму заново.");
        if(draft.Kind==ChangeKind.Edit && (!data.CanEdit(draft.Root) || data.GetRowState(draft.Root).IsDeleted))
            throw new InvalidOperationException("Редактирование объекта больше недоступно.");
    }
}
