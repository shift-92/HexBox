using Front.UniversalTables.Models;
using Front.UniversalTables.Drafts;
using Front.UniversalTables.Configuration;

namespace Front.UniversalTables.Services;

public enum WorkspaceWindowKind { Table, Form, Delete, Recovery, CollectionEditor, Properties, CatalogDependencies }
public sealed class WorkspaceWindow
{
    public Guid Id { get; }=Guid.NewGuid();
    public required WorkspaceWindowKind Kind {get;init;}
    public required string Title {get;init;}
    public TableWindowRequest? Table {get;init;}
    public FormSession? Form {get;init;}
    public ITableDataSource? FormData { get; init; }
    public TableKey? Entity {get;init;}
    public ITableDataSource? CollectionOwnerData { get; init; }
    public string? CollectionForeignKey { get; init; }
    public TableColumn? CollectionColumn { get; init; }
    public ITableDataSource? CollectionData { get; init; }
    public IReadOnlyList<TableKey>? SelectedRoots {get;init;}
    public bool Restore {get;init;}
    public CatalogDeleteTarget? DeleteTarget { get; init; }
    public IReadOnlyList<CatalogDeleteTarget>? CatalogDeleteTargets { get; init; }
    public ITableDataSource? DeleteData { get; init; }
    public bool Busy {get;internal set;}
}

// One controller per page/workspace. Do not register a global singleton.
public sealed class WorkspaceController(TableModelRegistry registry,DraftFactory factory,ITableDataSource data)
{
    private readonly List<WorkspaceWindow> _windows=[];
    public IReadOnlyList<WorkspaceWindow> Windows=>_windows;
    public ITableDataSource Data=>data;
    public event Action? Changed;
    public event Action<DispatchResult>? OperationFinished;
    private void Push(WorkspaceWindow window)
    {
        if(_windows.LastOrDefault()?.Busy==true) throw new InvalidOperationException("Дождитесь завершения операции.");
        _windows.Add(window); Changed?.Invoke();
    }
    public void OpenTable(Type type,string? foreignKey=null,Guid? parentId=null,string? title=null)
    {
        if((foreignKey is null)!=(parentId is null)) throw new ArgumentException("ForeignKey and ParentId must be supplied together.");
        var model=registry.Get(type);
        if(foreignKey is not null) CollectionRelations.FixedFilter(type,foreignKey,parentId!.Value);
        var request=new TableWindowRequest(Guid.NewGuid(),type,model.ObjectType,title ?? model.Title,foreignKey,parentId);
        Push(new(){Kind=WorkspaceWindowKind.Table,Title=request.Title,Table=request});
    }
    public void OpenDependency(DependencyGroup dependency)=>OpenTable(registry.Get(dependency.ChildObjectType).Type,
        dependency.ForeignKey,dependency.ParentId,dependency.Title);
    internal void OpenLinkedTable(Type type, string column, Guid parentId, string title, Func<IEnumerable<Common.Interfaces.Models.IModel>> rows)
    {
        var request = new TableWindowRequest(Guid.NewGuid(), type, registry.Get(type).ObjectType, title, ParentId: parentId)
            { SourceColumn = column, LinkedRows = rows };
        Push(new() { Kind = WorkspaceWindowKind.Table, Title = title, Table = request });
    }
    public void OpenCollectionEditor(TableKey parent, string title, string foreignKey, ITableDataSource? ownerData = null,
        TableColumn? column = null, ITableDataSource? collectionData = null) => Push(new()
    {
        Kind = WorkspaceWindowKind.CollectionEditor,
        Title = title,
        Entity = parent,
        CollectionOwnerData = ownerData,
        CollectionColumn = column,
        CollectionData = collectionData,
        CollectionForeignKey = foreignKey
    });
    public void OpenProperties(TableKey entity, string title) =>
        Push(new() { Kind = WorkspaceWindowKind.Properties, Title = title, Entity = entity });
    public void OpenForm(Type type,ChangeKind kind,object? source=null,IReadOnlyDictionary<string,object?>? fixedValues=null, ITableDataSource? formData=null, string? hiddenColumn=null)
    {
        var model=registry.Get(type);
        var session=factory.Create(type,formData ?? data,kind,source,fixedValues) with { HiddenColumn = hiddenColumn };
        var title=(kind switch {ChangeKind.Add=>"Добавление",ChangeKind.Copy=>"Копирование",_=>"Редактирование"})+": "+model.Title;
        Push(new(){Kind=WorkspaceWindowKind.Form,Title=title,Form=session,FormData=formData});
    }
    public void OpenDeletion(TableKey entity,bool restore=false, CatalogDeleteTarget? target=null, ITableDataSource? source=null)
    {
        registry.Get(entity.ObjectType);
        if(restore && data.Context.Mode!=TableMode.Ticket) throw new InvalidOperationException("Восстановление доступно только в заявке.");
        Push(new(){Kind=WorkspaceWindowKind.Delete,Title=restore ? "Восстановление" : "Удаление",Entity=entity,Restore=restore,DeleteTarget=target,DeleteData=source});
    }
    public void OpenBulkDeletion(IReadOnlyList<TableKey> selected)
    {
        var roots=selected.Distinct().ToArray();
        if(roots.Length==0) throw new ArgumentException("Объекты не выбраны.",nameof(selected));
        Push(new(){Kind=WorkspaceWindowKind.Delete,Title="Удалить выделенные",Entity=roots[0],SelectedRoots=roots});
    }
    public void OpenCatalogBulkDeletion(IReadOnlyList<CatalogDeleteTarget> targets, ITableDataSource source) =>
        Push(new() { Kind = WorkspaceWindowKind.Delete, Title = "Удалить выделенные", Entity = targets[0].Row,
            CatalogDeleteTargets = targets, DeleteData = source });
    public void OpenCatalogDependencies(WorkspaceWindow deletion, CatalogDeleteTarget target)
    {
        if (_windows.LastOrDefault() != deletion || deletion.Kind != WorkspaceWindowKind.Delete || deletion.Busy ||
            deletion.DeleteData is not { } source || !source.CanDelete(target.Row) ||
            !(deletion.DeleteTarget == target || deletion.CatalogDeleteTargets?.Contains(target) == true)) return;
        Push(new() { Kind = WorkspaceWindowKind.CatalogDependencies, Title = "Зависимые записи", Entity = target.Row,
            DeleteTarget = target, DeleteData = source });
    }
    public void OpenRecovery()=>Push(new(){Kind=WorkspaceWindowKind.Recovery,Title="Неподтверждённые операции"});
    public void SetBusy(Guid id,bool busy)
    {
        var window=_windows.FirstOrDefault(w=>w.Id==id);
        if(window is null) return;
        window.Busy=busy; Changed?.Invoke();
    }
    public bool Close(Guid id)
    {
        var top=_windows.LastOrDefault();
        if(top is null || top.Id!=id || top.Busy) return false;
        _windows.RemoveAt(_windows.Count-1); Changed?.Invoke(); return true;
    }
    public void Complete(Guid id,DispatchResult result)
    {
        if(result.Status is not (DispatchStatus.Confirmed or DispatchStatus.NotChanged)) return;
        Close(id); OperationFinished?.Invoke(result);
    }
}
