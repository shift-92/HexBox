using Common.Interfaces.Models;
using Microsoft.AspNetCore.Components;
using Front.UniversalTables.Models;
using Front.UniversalTables.Drafts;
using Front.UniversalTables.Services;
using System.ComponentModel.DataAnnotations;

namespace Front.UniversalTables.Configuration;

public sealed record ReferenceBinding(Type TargetType, string ForeignKeyPath, bool Nullable)
{
    internal bool ExternalToTicket { get; init; }
    internal bool CanBeEmpty(TableContext context) => Nullable || context.Mode == TableMode.Ticket && ExternalToTicket;
    public Func<object, object?>? ReadNavigation { get; init; }
    internal Func<IModel, string?>? CatalogLabel { get; init; }
}
public sealed record CollectionBinding(Type ElementType, string ForeignKey);
internal sealed record CatalogCollectionTarget(Type Type, string ForeignKey, Func<object, IEnumerable<IModel>> Rows);
internal sealed record CollectionPresentation(Func<object, string> Text, Func<IModel, string> ItemLabel, ColumnReadRequirement[]? Requirements, bool RequireForeignKey);
public sealed record CellContext(object Row, TableKey Entity, TableColumn Column, object? Value, CellDifference Difference);
internal sealed record ColumnDataContext(IReadOnlyList<object> Rows, Func<Task> Refresh);
public sealed record FilterChoiceContext(TableColumn Column, object? Row, System.Text.Json.JsonElement Value, string Label, bool Available);
public sealed class FieldDraft
{
    public required TableColumn Column { get; init; }
    public object? OriginalValue { get; init; }
    private object? _value;
    public object? Value
    {
        get => _value;
        set
        {
            if (EditorInput is { } input) input(value);
            else _value = value;
        }
    }
    // Пользовательские шаблоны привязываются к Value так же, как встроенные редакторы.
    internal Action<object?>? EditorInput { get; set; }
    internal void ApplyValue(object? value)
    {
        _value = value;
        IncludeInSubmission = true;
        Error = null;
        ValidationError = null;
        FocusRequested = false;
    }
    public bool ReadOnly { get; set; }
    public bool Busy { get; set; }
    public string? Error { get; set; }
    internal string? ValidationError { get; set; }
    internal string? DisplayError => Error ?? ValidationError;
    internal bool FocusRequested { get; set; }
    public bool IncludeInSubmission { get; set; } = true;
    public Dictionary<string, object?> State { get; } = [];
}

public sealed class TableColumn
{
    public bool IsComputed { get; init; }
    public bool ShowInTicket { get; init; }
    internal bool ShowInLivePassport { get; set; }
    internal RenderFragment<ColumnDataContext>? DataLoader { get; set; }
    internal ColumnReadPath[]? ReadPaths { get; set; }
    internal string? ReadAccessNote { get; set; }
    internal CollectionPresentation? CollectionPresentation { get; set; }
    internal CatalogCollectionTarget? CatalogTarget { get; set; }
    public Action<FieldChanges>? ValuesChanged { get; set; }
    public Func<FormDraft, object, bool>? Predict { get; set; }
    public Func<FormDraft, bool>? Disabled { get; set; }
    public IReadOnlyList<GlobalFilterOperator> CustomOperators { get; set; } = [];
    public required string Id { get; init; }
    public required string PropertyPath { get; init; }
    internal string? SettingsObjectType { get; set; }
    internal string MetadataField => SettingsObjectType is null ? SettingsField : Id;
    public string SettingsField => IsComputed ? Id : Reference?.ForeignKeyPath ?? PropertyPath;
    public required Type ValueType { get; init; }
    public required Func<object, object?> Read { get; init; }
    public required Func<object, object?> FilterValue { get; set; }
    public required Type FilterType { get; set; }
    internal IReadOnlyDictionary<Guid, string>? KeyNames { get; set; }
    public required Func<object, object?> SortValue { get; set; }
    public FilterKind FilterKind { get; set; }
    public ReferenceBinding? Reference { get; set; }
    internal string? CatalogLabelField { get; set; }
    internal Func<IModel, Func<string, bool>, string?>? FormatCatalogLabel { get; set; }
    public CollectionBinding? Collection { get; set; }
    public bool HasCustomFilter { get; set; }
    public bool HasCustomSort { get; set; }
    public Func<object,object?>? GroupValue { get; set; }
    public string Title { get; set; } = "";
    public string? Description { get; set; }
    public double Width { get; set; } = 160;
    public double MinWidth { get; set; } = 48;
    public int Order { get; set; }
    public bool Visible { get; set; } = true;
    public bool CellEditable { get; set; }
    internal bool EditableOnCatalogCreate { get; set; }
    internal bool CanEditInCatalog(bool creating) => (CellEditable || creating && EditableOnCatalogCreate) &&
        !IsComputed && Collection is null && !SettingsField.Contains('.');
    internal bool CanClearRelatedReference { get; set; }
    public bool FormVisible { get; set; } = true;
    public bool? FormEditable { get; set; }
    public bool Required { get; set; }
    internal ValidationAttribute[] Validators { get; set; } = [];
    internal string? NetworkMask { get; set; }
    internal BooleanLabelsAttribute? BooleanLabels { get; set; }
    internal bool NullableText { get; set; }
    public bool CopyValue { get; set; } = true;
    public string? InheritFromFixedParent { get; set; }
    public bool OneToOne { get; set; }
    public Func<object, RenderFragment>? Display { get; set; }
    public Func<object, string>? DisplayText { get; set; }
    public Func<object, object?>? ExportValue { get; set; }
    internal Func<IModel, object> CollectionFilterKey { get; set; } = item => item.Id;
    internal Type CollectionKeyType { get; set; } = typeof(Guid);
    public Func<object, string>? CatalogText { get; set; }
    public Func<object, object?>? CatalogSortValue { get; set; }
    public Func<object, string>? SearchText { get; set; }

    public RenderFragment<CellContext>? CellTemplate { get; set; }
    public Func<CellContext, string?>? CellHref { get; set; }
    public RenderFragment<CellContext>? TooltipTemplate { get; set; }
    public RenderFragment<FilterChoiceContext>? FilterTemplate { get; set; }
    public Func<object,object?>? FilterChoiceValue { get; set; }
    public FilterOperator? DefaultFilterOperator { get; set; }
    public RenderFragment<FieldDraft>? EditorTemplate { get; set; }

    public string? GetSearchText(object row)
    {
        if ((SearchText ?? CatalogText) is { } text) return text(row);
        if (Reference is { } reference) return reference.ReadNavigation?.Invoke(row)?.ToString();
        var value = Read(row);
        return value is bool flag && BooleanLabels is { } labels ? $"{labels.Format(flag)} {flag}" : value?.ToString();
    }
}
