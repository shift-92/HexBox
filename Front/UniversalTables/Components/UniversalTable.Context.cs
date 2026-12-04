using Common.Interfaces.Models;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;
using Front.UniversalTables.Configuration;
using Front.UniversalTables.Drafts;
using Front.UniversalTables.Models;
using Front.UniversalTables.Query;

namespace Front.UniversalTables.Components;

public partial class UniversalTable
{
    [Parameter] public EventCallback AddRequested {get;set;}
    [Parameter] public bool AllowBulkEdit { get; set; } = true;
    [Parameter] public EventCallback<IReadOnlyList<TableKey>> DeleteSelectedRequested {get;set;}
    [Parameter] public EventCallback<TableKey> RestoreRequested {get;set;}
    [Parameter] public IReadOnlyList<TableMenuItem> ViewMenuItems { get; set; } = [];
    [Parameter] public IReadOnlyList<TableMenuItem> ObjectViewMenuItems { get; set; } = [];
    private IReadOnlyList<TableMenuItem> _customMenu=[];
    private IReadOnlyList<TableMenuItem> _menuItems=[];
    private TableMenuContext? _contextMenu;
    private readonly List<string> _groups=[];
    private readonly HashSet<string> _collapsed=[];
    private List<FlatTableRow> _flatRows=[];
    private bool _dialogEditor,_bulkBusy;
    private bool HasRowActions => EditRequested.HasDelegate || CopyRequested.HasDelegate || DeleteRequested.HasDelegate ||
        RowOperationRequested.HasDelegate || RestoreRequested.HasDelegate;

    private object? GroupValue(object row,TableColumn column)=>column.GroupValue is { } custom ? custom(row) : column.Reference is { } reference ? FormDraft.ReadPath(row,reference.ForeignKeyPath) : column.Read(row);
    private void BuildGroups()=>_flatRows=FlatGroups.Build(_rows, [.. _groups.Select(id=>_columns.Single(c=>c.Id==id))], _collapsed,GroupValue,(row,column)=>column.GroupValue is not null ? GroupValue(row,column)?.ToString() ?? "(пусто)" : DisplayText(row,column) is {Length:>0} text ? text : "(пусто)");
    private void ToggleGroup(string path) { if(!_collapsed.Remove(path)) _collapsed.Add(path); BuildGroups(); }
    private bool Editable(CellContext cell)
    {
        FormDraft? draft = null;
        return CanEditColumn(cell.Column) && CanOperate(cell.Entity) && CellEnabled(cell, ref draft);
    }

    [JSInvokable]
    public void OpenContextMenu(string? rowId,string? columnId,bool group,double x,double y)
    {
        if(_bulkBusy || _exporting) return;
        _hover=null; _menuX=x; _menuY=y;
        var row=_rows.FirstOrDefault(r=>((IModel)r).Id.ToString()==rowId);
        var column=_columns.FirstOrDefault(c=>c.Id==columnId);
        _menuEntity=row is null ? null : Key(row);
        var area=TableMenuArea.Table | (row is null ? 0 : TableMenuArea.Row) | (column is null ? 0 : TableMenuArea.Column) | (row is not null && column is not null ? TableMenuArea.Cell : 0) | (group ? TableMenuArea.Group : 0);
        _contextMenu=new(Data,row,column,SelectedObjects,area);
        var items=new List<TableMenuItem>();
        TableMenuItem Item(string id,string title,int order,Func<Task> run,Func<bool>? enabled=null)=>new()
        { Id=id,Title=title,Order=order,Execute=_=>run(),Enabled=_=>enabled?.Invoke() ?? true };
        if(_field is not null)
        {
            items.Add(Item("cancel-edit","Отменить изменение",0,CloseEditorAsync,()=>_field?.Busy!=true));
            _menuItems=items; StateHasChanged(); return;
        }
        items.Add(Item("reset-query","Сбросить фильтры и сортировку",100,()=>QueryChangedAsync(new())));
        items.Add(Item("reset-columns","Сбросить настройки колонок",200,ResetLayoutAsync));
        items.Add(new() { Id="columns",Title="Видимость колонок",Order=300,Separator=TableMenuSeparator.Bottom,Children= [.. _columns.OrderBy(c=>c.Order).Select(VisibilityMenuItem)] });
        if(!ReadOnly && AddRequested.HasDelegate) items.Add(Item("add","Добавить объект",400,()=>AddRequested.InvokeAsync(),()=>!ReadOnly));
        var deleteKeys=SelectedKeys;
        if(!ReadOnly && DeleteSelectedRequested.HasDelegate) items.Add(Item("delete-selected","Удалить выделенные",410,()=>DeleteSelectedRequested.InvokeAsync(deleteKeys),
            ()=>deleteKeys.Count>0 && deleteKeys.All(CanDeleteRow)));
        items.Add(Item("ungroup","Отменить все группировки",500,()=>{_groups.Clear();_collapsed.Clear();BuildGroups();return Task.CompletedTask;},()=>_groups.Count>0));
        if (row is not null)
        {
            IReadOnlyList<TableMenuItem> actions = !ReadOnly && HasRowActions ? ObjectMenuItems(row) : [];
            TableMenuItem[] children = [.. actions, .. ObjectViewMenuItems];
            items.Add(new()
            {
                Id = "object", Title = "Объект", Order = 600, Children = children,
                Visible = context => children.Any(item => item.IsVisible(context))
            });
        }
        if(group && column is not null) items.Add(Item("ungroup-column",$"Убрать группировку по «{column.Title}»",510,()=>{_groups.Remove(column.Id);_collapsed.Clear();BuildGroups();return Task.CompletedTask;},()=>_groups.Contains(column.Id)));
        if(column is not null && !group)
        {
            items.Add(Item("reset-column-filter","Сбросить фильтр столбца",700,()=>
            {var query=_query.Copy();query.Filters.RemoveAll(f=>f.ColumnId==column.Id);return QueryChangedAsync(query);}));
            items.Add(Item("hide-column","Скрыть столбец",800,()=>VisibilityAsync(column,false)));
            items.Add(Item("group-column","Сгруппировать",900,()=>{_groups.Add(column.Id);BuildGroups();return Task.CompletedTask;},()=>!_groups.Contains(column.Id) && (column.Collection is null || column.GroupValue is not null)));
        }
        if(row is not null && column is not null)
        {
            var cell=new CellContext(row,Key(row),column,column.Read(row),Data.GetDifference(new(Key(row),column.Id)));
            if(column.Collection is null)
            {
                items.Add(Item("copy-value","Копировать значение",1000,()=>Helper.TryCopyToClipboardAsync(JS, DisplayText(row,column))));
                var selected=SelectedKeys.ToArray();
                if(AllowBulkEdit && !ReadOnly && Data.CanEdit(cell.Entity)) items.Add(Item("apply-value","Применить значение к выделенным строкам",1100,()=>ApplyValueAsync(cell,selected),()=>Editable(cell) && selected.Length>0));
            }
            if(column.Collection is not null || (!ReadOnly && Data.CanEdit(cell.Entity))) items.Add(Item("edit-value",column.Collection is null ? "Изменить" : "Открыть коллекцию",1200,async()=>
            {
                await ActivateAsync(cell);
                if(_field is not null && !_dialogEditor) {_dialogEditor=true;_editorStyle="left:50%;top:20%;transform:translateX(-50%);width:min(640px,90vw)";}
            },()=>column.Collection is not null ? CanOpenCollection(column) : Editable(cell)));
        }
        items.AddRange(ViewMenuItems);
        if(!ReadOnly) items.AddRange(_customMenu);
        _menuItems=items; StateHasChanged();
    }
    private IReadOnlyList<TableMenuItem> ObjectMenuItems(object row)
    {
        var key=Key(row);
        TableMenuItem Item(string id,string title,int order,Func<Task> run,Func<bool> enabled)=>new()
        { Id=id,Title=title,Order=order,Execute=_=>run(),Enabled=_=>enabled() };
        var edit = Item("edit-object","Изменить",100,
            ()=>EditRequested.HasDelegate ? EditRequested.InvokeAsync(row) : RowOperationRequested.InvokeAsync(new(row,key,RowOperation.Edit)),
            ()=>(EditRequested.HasDelegate || RowOperationRequested.HasDelegate) && CanOperate(key));
        var copy = Item("copy-object","Копировать",300,
            ()=>CopyRequested.HasDelegate ? CopyRequested.InvokeAsync(row) : RowOperationRequested.InvokeAsync(new(row,key,RowOperation.Copy)),
            ()=>CopyRequested.HasDelegate ? !ReadOnly && !Data.GetRowState(key).IsDeleted : RowOperationRequested.HasDelegate && CanOperate(key));
        var delete = Item("delete-object","Удалить",200,
            ()=>DeleteRequested.HasDelegate ? DeleteRequested.InvokeAsync(row) : RowOperationRequested.InvokeAsync(new(row,key,RowOperation.Delete)),
            ()=>DeleteRequested.HasDelegate ? !ReadOnly && _field is null && !Data.GetRowState(key).IsDeleted &&
                (!Data.Context.IsCatalog || Data.CanDelete(key)) && !Dispatcher.IsBlocked(Data.Context.OperationScope(key))
                : RowOperationRequested.HasDelegate && CanOperate(key));
        if (!RowOperationRequested.HasDelegate && !RestoreRequested.HasDelegate)
        {
            List<TableMenuItem> actions = [];
            if (EditRequested.HasDelegate) actions.Add(edit);
            if (DeleteRequested.HasDelegate) actions.Add(delete);
            if (CopyRequested.HasDelegate) actions.Add(copy);
            return actions;
        }
        return
        [
            edit,
            delete,
            copy,
            Item("restore-object","Восстановить",400,()=>RestoreRequested.InvokeAsync(key),()=>!ReadOnly && RestoreRequested.HasDelegate && Data.CanRestore(key) && !Dispatcher.IsBlocked(Data.Context.OperationScope(key)))
        ];
    }
    private bool CanDeleteRow(TableKey key) => !ReadOnly && _field is null && Data.CanDelete(key) &&
        !Data.GetRowState(key).IsDeleted && !Dispatcher.IsBlocked(Data.Context.OperationScope(key));
    private TableMenuItem VisibilityMenuItem(TableColumn column)
    {
        TableMenuItem? item=null;
        item=new() {Id="visible:"+column.Id,Title=(column.Visible ? "✓ " : "")+column.Title,
            Order=column.Order,CloseOnClick=false,Execute=async _=>
            {
                await VisibilityAsync(column,!column.Visible);
                item!.Title=(column.Visible ? "✓ " : "")+column.Title;
            }};
        return item;
    }
    private void CancelMenu(MouseEventArgs e)=>OpenContextMenu(null,null,false,e.ClientX,e.ClientY);
    private async Task ExecuteMenuAsync(TableMenuItem item)
    {
        var context=_contextMenu;
        if(context is null || !(item.Enabled?.Invoke(context) ?? true)) return;
        if(item.CloseOnClick) CloseRowMenu();
        try {if(item.Execute is not null) await item.Execute(context);}
        catch(Exception ex) {Error(ex.Message);}
    }
    private async Task ApplyValueAsync(CellContext source,TableKey[] selected)
    {
        if(!AllowBulkEdit || _bulkBusy || !Editable(source)) return;
        var value=source.Column.Reference is { } reference ? FormDraft.ReadPath(source.Row,reference.ForeignKeyPath) : source.Value;
        if (Data.Context.IsCatalog)
        {
            await ApplyCatalogValueAsync(source, selected, value);
            return;
        }
        CommandEnvelope Build(TableKey key)
        {
            var row=ReadRows().Single(r=>Key(r)==key);
            if(!CanOperate(key)) throw new InvalidOperationException("Одна из выделенных строк недоступна для изменения.");
            var draft=CreateCellDraft(row,source.Column);
            draft.SetValue(draft.GetField(source.Column.Id),value);
            return CommandEnvelope.Create(Data.Context,draft.Build(Data));
        }
        foreach(var key in selected) Build(key);
        if(await Dialogs.ShowMessageBoxAsync("Применить значение",$"Применить значение к {selected.Length} строкам? Операции выполняются последовательно; при ошибке уже подтверждённые изменения сохранятся.",yesText:"Применить",cancelText:"Отмена")!=true) return;
        _bulkBusy=true;
        StateHasChanged();
        var completed=0;
        try
        {
            foreach(var key in selected)
            {
                var result=await Dispatcher.SendAsync(Build(key),ConfirmationTimeout,_lifetime.Token);
                if(result.Status is not (DispatchStatus.Confirmed or DispatchStatus.NotChanged)) throw new InvalidOperationException(result.Message ?? "Операция не подтверждена; обработка остановлена.");
                completed++;
            }
        }
        finally {_bulkBusy=false;Rebuild();Log($"Обработано строк: {completed} из {selected.Length}",completed!=selected.Length);}
    }

    private async Task ApplyCatalogValueAsync(CellContext source, IReadOnlyList<TableKey> selected, object? value)
    {
        if (!AllowBulkEdit || ReadOnly || _bulkBusy || (_unknown && _field is not null) || selected.Count == 0) return;
        var editor = _field;
        _bulkBusy = true;
        try
        {
            if (editor?.Error is { } error) throw new InvalidOperationException(error);
            var targets = ReadRows().ToDictionary(Key);
            List<BulkRowChange> changes = [];
            foreach (var key in selected)
            {
                if (!targets.TryGetValue(key, out var row) || !Data.CanEdit(key) || Data.GetRowState(key).IsDeleted ||
                    Dispatcher.IsBlocked(Data.Context.OperationScope(key))) throw new InvalidOperationException("Одна из выделенных строк недоступна.");
                var draft = editor is not null && key == source.Entity ? _cellDraft! : CreateCellDraft(row, source.Column);
                draft.SetValue(draft.GetField(source.Column.Id), value);
                var request = draft.Build(Data);
                if (request.Fields.Count > 0) changes.Add(new(key, request.Fields));
            }
            if (changes.Count == 0) { Log("В выделенных строках уже установлено это значение.", false); return; }
            if (editor is not null) editor.Busy = true;
            var label = source.Column.Reference is { } reference && value is Guid id
                ? Data.ResolveEditReference(reference.TargetType, id)?.Label : value is null ? null : Options.Format(value, source.Column);
            if (await Dialogs.ShowMessageBoxAsync("Изменить выделенные строки",
                $"Поле «{source.Column.Title}», значение «{label ?? "пусто"}». Выделено строк: {selected.Count}. Изменится: {changes.Count}.",
                yesText:"Применить", cancelText:"Отмена") != true || _disposed) return;
            var batch = new EditRequest(ChangeKind.BulkEdit, changes[0].Root, null, [], [], new Dictionary<string,System.Text.Json.JsonElement>()) { BulkRows = changes };
            var result = await Dispatcher.SendAsync(CommandEnvelope.Create(Data.Context, batch), ConfirmationTimeout, _lifetime.Token);
            if (_disposed) return;
            if (result.Status != DispatchStatus.Confirmed)
            {
                if (editor is not null)
                {
                    _unknown = result.Status == DispatchStatus.Unknown;
                    _cellDraft?.ShowFieldErrors(result.FieldErrors);
                }
                Error(result.Message ?? "Групповое изменение не подтверждено.", result.ActionId);
                return;
            }
            Log($"Изменено строк: {changes.Count}.", false, result.ActionId);
            if (editor is not null) { editor.Busy = false; await CloseEditorAsync(); }
        }
        catch (Exception ex) { if (!_disposed) Error(ex.Message); }
        finally
        {
            if (editor is not null) editor.Busy = false;
            _bulkBusy = false;
            if (!_disposed) Rebuild();
        }
    }
}
