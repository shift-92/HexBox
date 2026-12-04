using Microsoft.AspNetCore.Components;

namespace Front.UniversalTables.Configuration;

public sealed record PagedTableColumn<T>(string Title, string Width, RenderFragment<T> Cell,
    string Field, PagedFilterKind Kind, Func<string, string?>? ChoiceLabel = null,
    string? QueryExpression = null)
{
    public string ValueExpression => Kind == PagedFilterKind.Enum ? $"int({QueryExpression ?? Field})" : QueryExpression ?? Field;
    public bool IsDate => Kind is PagedFilterKind.Date or PagedFilterKind.CalendarDate;
}

public enum PagedFilterKind { Text, Number, Guid, Date, Enum, Choice, CalendarDate }
