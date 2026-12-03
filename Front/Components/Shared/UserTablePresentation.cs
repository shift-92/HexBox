using Common.Interfaces;
using Common.Interfaces.Models;
using Common.Models.Vm;
using Front.UniversalTables.Components;
using Front.UniversalTables.Configuration;
using Front.UniversalTables.Drafts;
using Front.UniversalTables.Services;
using Microsoft.AspNetCore.Components;
using DirectoryUser = Common.Models.User.User;

namespace Front.Components.Shared;

internal static class UserTablePresentation
{
    internal static void Configure(Type model, TableColumn column, ITableDataSource data)
    {
        if (column.Reference is { } reference && reference.TargetType == typeof(DirectoryUser))
        {
            RenderFragment Person(CellContext cell, bool withDetails)
            {
                if (FormDraft.ReadPath(cell.Row, reference.ForeignKeyPath) is not Guid id || id == Guid.Empty)
                    return Empty;
                if (!data.CanReadReferenceType(typeof(DirectoryUser))) return Empty;
                var user = (data.Context.IsCatalog ? reference.ReadNavigation?.Invoke(cell.Row) :
                    data.ResolveReference(typeof(DirectoryUser), id)?.Item) as DirectoryUser;
                if (user is not null && user.Id == id && data.CanReadCollectionItem(user)) return UserView.For(user, data, withDetails: withDetails);
                return data.Context.IsCatalog ? Empty : builder => builder.AddContent(0, id.ToString());
            }
            column.CellTemplate = cell => Person(cell, false);
            column.TooltipTemplate = cell => Person(cell, true);
            return;
        }
        if (model == typeof(DirectoryUser) && column.PropertyPath == nameof(DirectoryUser.Manager))
        {
            column.CellTemplate = cell => UserView.ForManager((string?)cell.Value, data);
            column.TooltipTemplate = column.CellTemplate;
            return;
        }
        if (model == typeof(DirectoryUser) && column.PropertyPath is nameof(DirectoryUser.Photo) or nameof(DirectoryUser.LastName))
        {
            var photo = column.PropertyPath == nameof(DirectoryUser.Photo);
            column.CellTemplate = cell => UserView.For((DirectoryUser)cell.Row, data, onlyPhoto: photo, surnameOnly: !photo);
            column.TooltipTemplate = cell => UserView.For((DirectoryUser)cell.Row, data, withDetails: true);
            column.FilterTemplate = choice => builder => builder.AddContent(0, choice.Label);
            return;
        }
        if (DirectorySelection.MemberType(column.Collection) != typeof(DirectoryUser)) return;
        column.CellTemplate = cell => Group(cell, data);
        column.TooltipTemplate = cell => Group(cell, data, expanded: true, preview: true);
        column.FilterTemplate = choice =>
        {
            if (choice.Available && choice.Row is { } row && choice.Value.ValueKind == System.Text.Json.JsonValueKind.String &&
                choice.Value.TryGetGuid(out var key) && Links(column, column.Read(row), data).FirstOrDefault(link => Equals(column.CollectionFilterKey(link), key)) is { } member)
                return UserView.ForId(MemberId(member), data);
            return builder => builder.AddContent(0, choice.Label);
        };
    }

    internal static RenderFragment Group(CellContext cell, ITableDataSource data, bool expanded = false, bool preview = false)
    {
        var ids = Links(cell.Column, cell.Value, data).Select(MemberId).Where(id => id != Guid.Empty).Distinct().ToArray();
        return builder =>
        {
            builder.OpenComponent<UserGroupView>(0);
            builder.AddAttribute(1, nameof(UserGroupView.UserIds), ids);
            builder.AddAttribute(2, nameof(UserGroupView.Data), data);
            builder.AddAttribute(3, nameof(UserGroupView.Expanded), expanded);
            builder.AddAttribute(4, nameof(UserGroupView.Preview), preview);
            builder.CloseComponent();
        };
    }

    private static IEnumerable<IModel> Links(TableColumn column, object? value, ITableDataSource data) =>
        data.CanReadCollectionField(column.Collection!.ElementType, nameof(IChildUser.UserId)) &&
        data.CanReadReferenceType(typeof(DirectoryUser)) && value is IEnumerable<IModel> links
            ? links.Where(data.CanReadCollectionItem) : [];

    internal static Guid MemberId(IModel link) => link switch
    {
        IChildUser member => member.UserId,
        VmAdmin admin => admin.UserId,
        VmOwner owner => owner.UserId,
        _ => throw new InvalidOperationException(link.GetObjectType())
    };

    private static readonly RenderFragment Empty = _ => { };
}
