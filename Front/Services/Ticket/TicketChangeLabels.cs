using Common.Interfaces.Models;
using Common.Ticket.Metadata;
using Common.Ticket.Services;
using Front.Models.Cmdb.ItSystem;
using Front.Models.Cmdb.Rule;
using DirectoryUser = Common.Models.User.User;

namespace Front.Services.Ticket;

internal static class TicketChangeLabels
{
    internal static ChangePresentationOptions Create(WebDataService cache, CurrentUserService user)
    {
        IModel? CatalogRow(Type type, Guid id) => type == typeof(DirectoryUser)
            ? cache.User.FindById(id) : cache.FindCatalogRow(type, id);

        string? CatalogLabel(Type type, Guid id)
        {
            var label = cache.ReadableRowLabel(CatalogRow(type, id), user);
            return string.IsNullOrWhiteSpace(label) || label == id.ToString() ? null : label;
        }

        string? EntityLabel(Type type, TicketEntityState entity, EditorState state)
        {
            var row = FlatMapper.MaterializeRow(type, entity);
            IModel? Find(Type targetType, Guid id)
            {
                var name = Common.Models.Data.DataNameTypes[targetType];
                if (state.Entities.TryGetValue(new(name, id), out var target)) return FlatMapper.MaterializeRow(targetType, target);
                return LiveTableData.IsExternalReference(targetType) ? CatalogRow(targetType, id) : null;
            }
            bool Read(IModel item, string field) => state.Entities.TryGetValue(new(item.GetObjectType(), item.Id), out var target)
                ? target.Properties.ContainsKey(field) : cache.CanReadField(item, field, user);

            var label = PassportLabels.For(row, Read, Find)?.Label ?? RuleLabels.For(row, Read, Find);
            return label == entity.Key.Id.ToString() ? null : label;
        }

        return new() { EntityName = EntityLabel, ReferenceName = CatalogLabel };
    }
}
