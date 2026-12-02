using Microsoft.AspNetCore.Components;

namespace Front.Components.Shared;

public partial class TreeView<T> : ComponentBase where T : new()
{
    [Parameter, EditorRequired] public required List<TreeItem> Items { get; set; }

    [Parameter, EditorRequired] public required RenderFragment<TreeItem> View { get; set; }

    [Parameter] public RenderFragment? EmptyContent { get; set; }

    [Parameter] public int UpdateTree { get; set; }

    [Parameter] public bool MultiSelected { get; set; }

    [Parameter] public int ItemHeight { get; set; } = 50;

    [Parameter] public int? Height { get; set; }

    public List<TreeItem> SelectedItems = [];

    private int _updateTree;

    private List<TreeItem> _items = [];

    protected override void OnInitialized() => Update();

    protected override void OnParametersSet()
    {
        if (_updateTree != UpdateTree)
        {
            _updateTree = UpdateTree;
            Update();
        }
    }

    public void Update()
    {
        _items = [];
        AddItems(Items, 0);
        StateHasChanged();
    }

    private void AddItems(List<TreeItem> items, int margin)
    {
        foreach (var item in items)
        {
            item.Margin = margin;
            _items.Add(item);
            if (item.IsExpanded) AddItems(item.Items, margin + 6);
            if (item.Select) Select(item.Select, item);
        }
    }

    private void Select(bool select, TreeItem item)
    {
        item.Select = select;
        SelectedItemsChanged(select, item);
        SelectParent(select, item.Parent);
        foreach (var child in item.Items) Select(select, child);
    }

    private void SelectParent(bool select, TreeItem? item)
    {
        if (item == null) return;
        if (!select || item.Items.All(x => x.Select))
        {
            item.Select = select;
            SelectedItemsChanged(select, item);
            SelectParent(select, item.Parent);
        }
    }

    private void SelectedItemsChanged(bool select, TreeItem item)
    {
        if (select)
        {
            if (!SelectedItems.Any(x => x.Id.Equals(item.Id))) SelectedItems.Add(item);
        }
        else SelectedItems.RemoveAll(x => x.Id.Equals(item.Id));
    }

    public class TreeItem
    {
        public Guid Id { get; private set; } = Guid.NewGuid();
        public TreeItem? Parent { get; set; }
        public T Item { get; set; } = new();
        public List<TreeItem> Items { get; set; } = [];
        public bool IsExpanded { get; set; }
        public int Margin { get; set; }
        public bool Select { get; set; }
    }
}