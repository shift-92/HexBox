using Front.UniversalTables.Configuration;
using Front.UniversalTables.Models;
using Front.UniversalTables.Services;
using Microsoft.JSInterop;

namespace Front.UniversalTables.Components;

public partial class UniversalTable
{
    private readonly SemaphoreSlim _layoutGate = new(1, 1);
    private IReadOnlyList<ColumnLayout> _defaultLayout = [];
    private Dictionary<string, ColumnLayout>? _inheritedLayout;
    private Dictionary<string, ColumnLayout> _userLayout = [];
    private TableLayoutKey _layoutKey;
    private bool _layoutReloadPending;

    private ColumnLayout[] SnapshotLayout(bool includeTitles = false) =>
        [.. _columns.Select(c => new ColumnLayout(c.Id, c.Order, c.Width, c.Visible, includeTitles ? c.Title : null))];

    private void LayoutInvalidated(TableLayoutKey? key)
    {
        if (!_disposed && (key is null || key == _layoutKey)) _ = InvokeAsync(ReloadLayoutAsync);
    }

    private void SharedLayoutChanged(string objectType)
    {
        if (objectType == _registration.ObjectType || _columns.Any(column => column.SettingsObjectType == objectType)) LayoutInvalidated(_layoutKey);
    }

    private Task ReloadLayoutAsync() => WithLayoutLockAsync(LoadLayoutAsync, "Не удалось загрузить настройки столбцов");

    private async Task LoadLayoutAsync(CancellationToken ct)
    {
        if (_field is not null)
        {
            _layoutReloadPending = true;
            return;
        }
        var settings = await LayoutStore.LoadAsync(_layoutKey.SettingsType, _layoutKey.UserId, ct);
        ct.ThrowIfCancellationRequested();
        // Редактор мог открыться, пока загружались настройки из другой сессии.
        _layoutReloadPending = _field is not null;
        if (_layoutReloadPending) return;

        var before = SnapshotLayout(includeTitles: true);
        var global = _defaultLayout.Concat(settings.Global).ToList();
        foreach (var column in _columns)
        {
            if (_fieldSettings?.GetFieldSetting(column.SettingsObjectType ?? _registration.ObjectType, column.MetadataField) is { } field)
                global.Add(new(column.Id, field.Order, field.Width, field.Visible, field.Title));
        }
        ColumnMetadata.ApplyLayout(_columns, new(global, []));
        _inheritedLayout = SnapshotLayout().ToDictionary(c => c.ColumnId);
        var defaults = _defaultLayout.ToDictionary(c => c.ColumnId);
        _userLayout = [];
        foreach (var entry in settings.User)
        {
            var value = entry with { Title = null };
            if (entry.LegacySnapshot && defaults.TryGetValue(entry.ColumnId, out var original))
                value = Differences(entry, original);
            if (HasOverrides(value)) _userLayout[entry.ColumnId] = value;
        }
        ColumnMetadata.ApplyLayout(_columns, new([], [.. _userLayout.Values]));
        if (_initialized && !before.SequenceEqual(SnapshotLayout(includeTitles: true)))
        {
            CloseRowMenu();
            Rebuild();
        }
    }

    private static ColumnLayout Differences(ColumnLayout value, ColumnLayout baseline) => new(value.ColumnId,
        value.Order != baseline.Order ? value.Order : null,
        value.Width != baseline.Width ? value.Width : null,
        value.Visible != baseline.Visible ? value.Visible : null);

    private static bool HasOverrides(ColumnLayout value) =>
        value.Order.HasValue || value.Width.HasValue || value.Visible.HasValue;

    private Task ResetLayoutAsync() => WithLayoutLockAsync(async ct =>
    {
        await LayoutStore.ResetUserAsync(_layoutKey.SettingsType, _layoutKey.UserId, ct);
        await LoadLayoutAsync(ct);
    }, "Не удалось сбросить настройки столбцов");

    private Task ChangeLayoutAsync(Action change) => WithLayoutLockAsync(async ct =>
    {
        if (_field is not null) return;
        if (_inheritedLayout is null) await LoadLayoutAsync(ct);
        if (_field is not null || _inheritedLayout is null) return;
        var before = SnapshotLayout();
        change();
        var after = SnapshotLayout();
        if (before.SequenceEqual(after)) return;
        var overrides = new Dictionary<string, ColumnLayout>(_userLayout);
        for (var i = 0; i < after.Length; i++)
        {
            var column = after[i];
            if (before[i] == column) continue;
            var previous = overrides.GetValueOrDefault(column.ColumnId);
            var difference = Differences(column, _inheritedLayout[column.ColumnId]);
            var updated = new ColumnLayout(column.ColumnId,
                before[i].Order == column.Order ? previous?.Order : difference.Order,
                before[i].Width == column.Width ? previous?.Width : difference.Width,
                before[i].Visible == column.Visible ? previous?.Visible : difference.Visible);
            if (HasOverrides(updated)) overrides[column.ColumnId] = updated;
            else overrides.Remove(column.ColumnId);
        }
        try
        {
            if (overrides.Count == 0) await LayoutStore.ResetUserAsync(_layoutKey.SettingsType, _layoutKey.UserId, ct);
            else await LayoutStore.SaveUserAsync(_layoutKey.SettingsType, _layoutKey.UserId, [.. overrides.Values], ct);
            _userLayout = overrides;
        }
        catch
        {
            ColumnMetadata.ApplyLayout(_columns, new([], before));
            throw;
        }
        if (!string.IsNullOrEmpty(_search)) Rebuild();
    }, "Не удалось сохранить настройки столбцов");

    private async Task WithLayoutLockAsync(Func<CancellationToken, Task> operation, string error)
    {
        if (_disposed) return;
        var ct = _lifetime.Token;
        try
        {
            await _layoutGate.WaitAsync(ct);
            try { ct.ThrowIfCancellationRequested(); await operation(ct); }
            finally { _layoutGate.Release(); }
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { }
        catch (Exception ex) { if (!_disposed) Error($"{error}: {ex.Message}"); }
        if (_initialized && !_disposed) StateHasChanged();
    }

    private Task VisibilityAsync(TableColumn column, bool visible) =>
        ChangeLayoutAsync(() => column.Visible = visible);

    [JSInvokable]
    public Task ResizeColumn(string id, double width) => ChangeLayoutAsync(() =>
    {
        if (!double.IsFinite(width)) return;
        var column = _columns.Single(c => c.Id == id);
        column.Width = Math.Max(column.MinWidth, width);
    });

    [JSInvokable]
    public Task MoveColumn(string source, string target, bool after) => ChangeLayoutAsync(() =>
    {
        if (source == target) return;
        var columns = _columns.OrderBy(c => c.Order).ThenBy(c => c.Id, StringComparer.Ordinal).ToList();
        var orders = columns.Select(c => (long)c.Order).ToArray();
        var item = columns.Single(c => c.Id == source);
        var destination = columns.Single(c => c.Id == target);
        var sourceIndex = columns.IndexOf(item);
        columns.RemoveAt(sourceIndex);
        var targetIndex = columns.IndexOf(destination) + (after ? 1 : 0);
        if (targetIndex == sourceIndex) return;
        columns.Insert(targetIndex, item);
        // При равном Order таблица сортирует по Id. Раздвигаем только позиции, мешающие переносу.
        int Gap(int i) => string.CompareOrdinal(columns[i - 1].Id, columns[i].Id) < 0 ? 0 : 1;
        for (var i = 1; i < columns.Count; i++) orders[i] = Math.Max(orders[i], orders[i - 1] + Gap(i));
        if (orders[^1] > int.MaxValue)
        {
            orders[^1] = int.MaxValue;
            for (var i = columns.Count - 1; i > 0; i--) orders[i - 1] = Math.Min(orders[i - 1], orders[i] - Gap(i));
        }
        for (var i = 0; i < columns.Count; i++) columns[i].Order = (int)orders[i];
    });
}
