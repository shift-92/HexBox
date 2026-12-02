using Common.Interfaces.Models;
using Common.Ticket.Services;
using System.Reflection;
using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using Front.UniversalTables.Configuration;
using Front.UniversalTables.Models;
using Front.UniversalTables.Services;

namespace Front.UniversalTables.Drafts;

public sealed class FormDraft
{
    public Type ModelType { get; }
    public TableKey Root { get; }
    public Guid? SourceId { get; }
    public IModel? Source { get; }
    public ChangeKind Kind { get; }
    public TableContext Context { get; }
    public List<FieldDraft> Fields { get; }=[];
    public List<CollectionDraft> Collections { get; }=[];
    private readonly Dictionary<string,JsonElement> _fixed=[];
    private readonly string[] _alternativeParents;
    private readonly bool _catalogCell;
    private FieldDraft? _input;
    public bool IsFixed(string field) => _fixed.ContainsKey(field);
    internal FormDraft(FormDraft child)
    {
        if(child.Collections.Count!=0) throw new InvalidOperationException("Nested child collections are not supported.");
        ModelType=child.ModelType; Root=child.Root; Source=child.Source; SourceId=child.SourceId; Kind=child.Kind; Context=child.Context;
        _alternativeParents = child._alternativeParents;
        foreach(var pair in child._fixed) _fixed.Add(pair.Key,pair.Value);
        foreach(var field in child.Fields)
        {
            var copy=new FieldDraft {Column=field.Column,OriginalValue=field.OriginalValue,Value=field.Value,
                ReadOnly=field.ReadOnly,Busy=field.Busy,Error=field.Error,ValidationError=field.ValidationError,IncludeInSubmission=field.IncludeInSubmission};
            foreach(var pair in field.State) copy.State.Add(pair.Key,pair.Value);
            Fields.Add(copy);
        }
    }
    public FormDraft(ModelRegistration registration,IReadOnlyList<TableColumn> columns,TableContext context, ChangeKind kind,object? source=null,IReadOnlyDictionary<string,object?>? defaults=null, IReadOnlyDictionary<string,object?>? fixedValues=null,Guid? newId=null,bool cellOperation=false)
    {
        if(kind is not (ChangeKind.Add or ChangeKind.Copy or ChangeKind.Edit)) throw new ArgumentException("Недопустимый тип формы.");
        if(kind!=ChangeKind.Add && (source is not IModel || !registration.Type.IsInstanceOfType(source))) throw new ArgumentException("Требуется исходная модель.");
        ModelType=registration.Type; Context=context; Kind=kind;
        _catalogCell = cellOperation && context.IsCatalog;
        _alternativeParents = registration.CatalogDelete is { MutuallyExclusive: true } relation ? relation.Parents : [];
        Source=source as IModel;
        SourceId=Source?.Id;
        Root=new(registration.ObjectType,kind==ChangeKind.Edit ? SourceId!.Value : newId ?? Guid.NewGuid());
        if(Root.Id==Guid.Empty) throw new ArgumentException("Пустой идентификатор сущности.");
        if(fixedValues is not null)
            foreach(var pair in fixedValues)
            {
                var property=ModelType.GetProperty(pair.Key) ?? throw new ArgumentException("Недопустимое фиксированное свойство: " + pair.Key);
                _fixed.Add(pair.Key,TableJson.Value(pair.Value,property.PropertyType));
            }
        foreach(var column in columns.Where(c=>!c.IsComputed && (cellOperation || c.FormVisible) && c.Collection is null && c.PropertyPath!=nameof(IModel.Id)).OrderBy(c=>c.Order))
        {
            var target=column.Reference?.ForeignKeyPath ?? column.PropertyPath;
            var type=EditType(column);
            if(!Scalar(type)) throw new NotSupportedException("Вместо этого укажите скалярный/справочный столбец " + column.PropertyPath);
            var original=source is null ? null : ReadPath(source,target);
            object? value=original;
            var include=true;
            if(kind==ChangeKind.Add || kind==ChangeKind.Copy && !column.CopyValue)
            {
                include=defaults is not null && defaults.ContainsKey(target);
                value=include ? defaults![target] : type.IsValueType ? Activator.CreateInstance(type) : null;
            }
            // Очистка зависимой ссылки не требует выбора объекта из её справочника.
            var editable = cellOperation ? column.CellEditable || column.CanClearRelatedReference : column.FormEditable ?? column.CellEditable;
            var readOnly=!editable || context.Mode==TableMode.Ticket && column.OneToOne;
            if(_fixed.TryGetValue(target,out var forced)) { value=forced.Deserialize(type,TableJson.Options); readOnly=true; }
            else if (kind == ChangeKind.Copy && _alternativeParents.Contains(target) && _alternativeParents.Any(IsFixed))
                value = null;
            Fields.Add(new(){Column=column,OriginalValue=original,Value=value,ReadOnly=readOnly,IncludeInSubmission=include});
        }
    }
    public static FormDraft ForCell(ModelRegistration model, IReadOnlyList<TableColumn> columns, TableContext context, object row, TableColumn column) =>
        new(model, column.ValuesChanged is null && column.Disabled is null && column.Predict is null ? [column] : columns,
            context, ChangeKind.Edit, row, cellOperation: true);

    public static Type EditType(TableColumn column) => column.Reference is { } reference ? reference.Nullable ? typeof(Guid?) : typeof(Guid) : column.ValueType;
    public static object? ReadPath(object row,string path)
    {
        object? current=row;
        foreach(var part in path.Split('.'))
        {
            if(current is null) return null;
            current=current.GetType().GetProperty(part)?.GetValue(current);
        }
        return current;
    }
    private static bool Scalar(Type type)
    {
        type=Nullable.GetUnderlyingType(type) ?? type;
        return type==typeof(string) || type==typeof(byte[]) || type.IsValueType;
    }
    internal FieldDraft GetField(string columnId) => Fields.FirstOrDefault(field => field.Column.Id == columnId)
        ?? throw new InvalidOperationException($"Поле «{columnId}» недоступно в черновике.");

    public object? GetValue(string columnId) => Fields.FirstOrDefault(field => field.Column.Id == columnId)?.Value;

    internal object? DependencyValue(string columnId)
    {
        var field = Fields.FirstOrDefault(f => f.Column.Id == columnId);
        return field is null && Context.IsCatalog && Source is not null ? ReadPath(Source, columnId) : field?.Value;
    }

    internal void SetInputValue(FieldDraft field, object? value)
    {
        if (!_catalogCell || field.Column.ValuesChanged is null) { SetValue(field, value); return; }
        if (!Fields.Contains(field) || IsDisabled(field)) throw new InvalidOperationException("Поле недоступно для редактирования.");
        // При посимвольном вводе промежуточное пустое значение не должно очищать соседнюю границу диапазона.
        field.ApplyValue(value);
        _input = field;
    }

    public bool IsDisabled(FieldDraft field) => field.ReadOnly || field.Busy || field.Column.Disabled?.Invoke(this) == true;

    internal bool IsRequired(FieldDraft field, ITableDataSource data) => Context.Mode == TableMode.Ticket
        ? data.IsRequiredField(Root.ObjectType, field.Column.SettingsField) : field.Column.Required;

    internal bool IsMissingForStage(FieldDraft field, ITableDataSource data) => Context.Mode == TableMode.Ticket &&
        IsRequired(field, data) && TicketRequiredFields.IsEmpty(field.Value);

    public bool CanSelect(FieldDraft field, ReferenceOption option) => option.Selectable &&
        (field.Column.Predict is not { } rule || option.Item is { } item && rule(this, item));

    public void SetValue(FieldDraft field,object? value)
    {
        if (!Fields.Contains(field) || IsDisabled(field))
            throw new InvalidOperationException("Поле недоступно для редактирования.");
        if (field.Column.ValuesChanged is { } rule && !Equals(field.Value, value))
        {
            // Сохраняем ввод в этом поле до исправления. Правила диапазона могут переставить границы.
            if (ValueError(field.Column, value) is { } error)
            {
                field.ApplyValue(value);
                field.ValidationError = error;
                return;
            }
            var changes = new FieldChanges(this, field, value);
            rule(changes);
            foreach (var (target, next) in changes.Updates)
                if ((target.ReadOnly || target.Busy) && !Equals(target.Value, next))
                    throw new InvalidOperationException($"Связанное поле «{target.Column.Title}» недоступно для изменения.");
            foreach (var (target, next) in changes.Updates)
            {
                if (target.ReadOnly || target.Busy) continue;
                target.ApplyValue(next);
            }
            return;
        }
        field.ApplyValue(value);
    }
    internal void ValidateField(FieldDraft field)
    {
        field.ValidationError = null;
        if (field.Error is not null || field.ReadOnly && !IsFixed(field.Column.SettingsField)) return;
        if (Kind == ChangeKind.Edit && Equals(field.Value, field.OriginalValue)) return;
        field.ValidationError = ValueError(field.Column, field.Value);
    }

    private string? ValueError(TableColumn column, object? value)
    {
        var type = EditType(column);
        if (value is not null && !(Nullable.GetUnderlyingType(type) ?? type).IsInstanceOfType(value))
            return $"Неверный тип значения в поле «{column.Title}».";
        // Черновик можно сохранять по частям. Обязательность проверяется при переходе заявки.
        if (Context.Mode == TableMode.Ticket && TicketRequiredFields.IsEmpty(value) &&
            column.Reference?.CanBeEmpty(Context) != false &&
            (value is not null || !type.IsValueType || Nullable.GetUnderlyingType(type) is not null)) return null;
        if (value is null && (column.Required || type.IsValueType && Nullable.GetUnderlyingType(type) is null) ||
            column.Required && value is string text && string.IsNullOrWhiteSpace(text))
            return $"Заполните поле «{column.Title}».";
        if (column.Reference is { Nullable: false } && value is Guid id && id == Guid.Empty)
            return $"Выберите значение поля «{column.Title}».";
        if (column.Validators.Length == 0) return null;
        var context = new ValidationContext((object?)Source ?? this) { DisplayName = column.Title, MemberName = column.SettingsField };
        foreach (var validator in column.Validators)
        {
            if (validator.GetValidationResult(value, context) is { } result) return result.ErrorMessage;
        }
        if (column.NetworkMask == "subnet" && value is string network && !Front.Models.SubnetMask.IsIpv4Network(network))
            return $"Введите подсеть IPv4 в поле «{column.Title}», например 10.0.1.0/24.";
        return null;
    }

    internal void ShowFieldErrors(IReadOnlyList<FieldError>? errors)
    {
        if (errors is null) return;
        FieldDraft? first = null;
        foreach (var group in errors.GroupBy(error => error.Field))
        {
            var field = Fields.FirstOrDefault(f => group.Key == f.Column.SettingsField ||
                group.Key == Root.ObjectType + "." + f.Column.SettingsField || group.Key == ModelType.Name + "." + f.Column.SettingsField);
            if (field is null) continue;
            field.ValidationError = string.Join(Environment.NewLine, group.Select(e => e.Message));
            first ??= field;
        }
        if (first is not null) first.FocusRequested = true;
    }

    public EditRequest Build(ITableDataSource? data = null)
    {
        foreach (var field in Fields) ValidateField(field);
        var invalid = Fields.FirstOrDefault(field => (!field.ReadOnly || IsFixed(field.Column.SettingsField)) && field.DisplayError is not null);
        if (invalid is not null)
        {
            invalid.FocusRequested = true;
            throw new InvalidOperationException(invalid.DisplayError);
        }
        if (_input is { } input)
        {
            var snapshot = new FormDraft(this);
            var field = snapshot.GetField(input.Column.Id);
            field.Value = field.OriginalValue;
            try
            {
                snapshot.SetValue(field, input.Value);
                return snapshot.Build(data);
            }
            catch (InvalidOperationException ex)
            {
                input.ValidationError = ex.Message;
                input.FocusRequested = true;
                throw;
            }
        }
        if (_alternativeParents.Length > 0 && (Kind != ChangeKind.Edit ||
            Fields.Any(f => _alternativeParents.Contains(f.Column.Id) && !Equals(f.OriginalValue, f.Value))))
        {
            if (_alternativeParents.Count(HasParent) != 1)
                throw new InvalidOperationException("Выберите ровно один родительский объект.");
        }
        var changes=new List<FieldChange>();
        var targets=new HashSet<string>(StringComparer.Ordinal);
        foreach(var field in Fields.Where(f=>!f.ReadOnly))
        {
            if(!field.IncludeInSubmission) continue;
            var column=field.Column; var target=column.Reference?.ForeignKeyPath ?? column.PropertyPath;
            if(Kind==ChangeKind.Edit && Equals(field.OriginalValue,field.Value)) continue;
            if(!targets.Add(target)) throw new InvalidOperationException("Дубликат редактируемого целевого объекта: " + target);
            var type=EditType(column);
            if ((Context.IsCatalog || column.Predict is not null) && column.Reference is { } reference && field.Value is Guid selected &&
                (Context.Mode != TableMode.Ticket || selected != Guid.Empty) &&
                (data?.ResolveEditReference(reference.TargetType, selected) is not { } option || !CanSelect(field, option)))
            {
                field.ValidationError = $"«{column.Title}»: выбранное значение недоступно.";
                field.FocusRequested = true;
                throw new InvalidOperationException(field.ValidationError);
            }
            changes.Add(new(column.Id, [.. target.Split('.').Select(p=>new PathSegment(p))], TableJson.Value(field.Value,type))
            {
                OriginalValue = Context.IsCatalog && Kind == ChangeKind.Edit ? TableJson.Value(field.OriginalValue,type) : default
            });
        }
        var collectionChanges=Collections.Select(c=>c.Build(data)).Where(c=>c.Items.Count>0).ToArray();
        if(collectionChanges.Select(c=>c.Property).Distinct(StringComparer.Ordinal).Count()!=collectionChanges.Length) throw new InvalidOperationException("Дубликат копии черновика коллекции.");
        return new(Kind,Root,SourceId,changes,collectionChanges,_fixed.ToDictionary(p=>p.Key,p=>p.Value.Clone()));
    }

    private bool HasParent(string property)
    {
        if (_fixed.TryGetValue(property, out var fixedValue))
            return fixedValue.ValueKind == JsonValueKind.String && fixedValue.TryGetGuid(out var id) && id != Guid.Empty;
        var field = Fields.FirstOrDefault(f => f.Column.Id == property);
        var value = field?.Value;
        if (field is null && Kind == ChangeKind.Edit && Source is not null) value = ReadPath(Source, property);
        return value is Guid parent && parent != Guid.Empty;
    }
}
