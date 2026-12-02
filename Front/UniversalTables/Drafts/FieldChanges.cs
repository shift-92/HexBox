using Front.UniversalTables.Configuration;
using Front.UniversalTables.Models;

namespace Front.UniversalTables.Drafts;

// Все значения одного жеста редактирования проверяются до изменения черновика.
public sealed class FieldChanges
{
    private readonly FormDraft _draft;
    internal Dictionary<FieldDraft, object?> Updates { get; } = [];
    public bool IsFixed(string columnId) => _draft.IsFixed(columnId);

    internal object? DependencyValue(string columnId) =>
        _draft.Fields.Any(field => field.Column.Id == columnId) ? this[columnId] : _draft.DependencyValue(columnId);

    internal FieldChanges(FormDraft draft, FieldDraft field, object? value)
    {
        _draft = draft;
        Updates.Add(field, value);
    }

    public object? this[string columnId]
    {
        get
        {
            var field = _draft.GetField(columnId);
            return Updates.TryGetValue(field, out var value) ? value : field.Value;
        }
        set => Updates[_draft.GetField(columnId)] = value;
    }

    public void Clear(string columnId)
    {
        // Скрытое пустое свойство уже очищено. Для заполненного нужна доступная колонка.
        var field = _draft.Fields.FirstOrDefault(f => f.Column.Id == columnId);
        if (field is not null && !field.IncludeInSubmission && this[columnId] is null) return;
        if (field is null && !_draft.IsFixed(columnId) && _draft.ModelType.GetProperty(columnId) is { } property &&
            (_draft.Kind == ChangeKind.Add || (_draft.Context.IsCatalog && _draft.Source is { } source && property.GetValue(source) is null))) return;
        this[columnId] = null;
    }
}
