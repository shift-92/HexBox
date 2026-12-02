using Microsoft.AspNetCore.Components;

namespace Front.UniversalTables.Components;

public sealed class DateInputEventArgs : EventArgs
{
    public string? Value { get; set; }
    public bool Incomplete { get; set; }
}

[EventHandler("oncmdbdateinput", typeof(DateInputEventArgs))]
public static class EventHandlers;
