using IChildUser = Common.Interfaces.IChildUser;
using TeamModel = Common.Models.Team.Team;
using DirectoryUser = Common.Models.User.User;
using Common.Interfaces.Models;
using Common.Models.ItSystem;
using Front.Models.Cmdb.ItSystem;
using Front.UniversalTables.Models;
using Front.UniversalTables.Services;

namespace Front.Services.Ticket;

internal sealed class PassportAssignmentTables
{
    private readonly Dictionary<Type, IReadOnlyList<object>> _rows = [];
    public CompositeTableDataSource Data { get; }
    public bool HasReadableAssignments => _rows.Count > 0;
    public bool CanRead(Type type) => _rows.ContainsKey(type);
    public bool CanReadMembers(Type linkType) => CanRead(typeof(PassportAssignment<>).MakeGenericType(linkType));

    public PassportAssignmentTables(TableModelRegistry registry, Guid userId, TableEventLog? eventLog)
    {
        Data = new(new(TableMode.Live, userId), registry, type => _rows.GetValueOrDefault(type) ?? [],
            session: _ => [], tracked: _ => false, deleted: _ => new HashSet<Guid>(), state: _ => new(false, false),
            difference: _ => CellDifference.None, canEdit: _ => false, canReadField: (type, _) => _rows.ContainsKey(type))
        {
            EventLog = eventLog
        };
    }

    public void Refresh(WebDataService webData, CurrentUserService user, Guid systemId)
    {
        bool CanRead(string type, string field)
        {
            var model = webData.Meta.MetaData.GetValueOrDefault(type);
            return user.IsAccess(model, EnumLevelAccess.Read) &&
                user.IsAccess(model?.Fields.FirstOrDefault(f => f.Name == field), EnumLevelAccess.Read);
        }

        var canReadUsers = user.IsAccess(webData.Meta.MetaData.GetValueOrDefault(DirectoryUser.OBJECT_TYPE), EnumLevelAccess.Read);
        var canReadTeams = user.IsAccess(webData.Meta.MetaData.GetValueOrDefault(TeamModel.OBJECT_TYPE), EnumLevelAccess.Read);
        bool ReadDescriptionField(IModel item, string field) =>
            (item is not DirectoryUser || canReadUsers) && (item is not TeamModel || canReadTeams) && webData.CanReadField(item, field, user);
        string PersonName(IChildUser link)
        {
            var name = canReadUsers && link.User is { } person
                ? person.ReadableName(field => webData.CanReadField(person, field, user)) : null;
            return string.IsNullOrEmpty(name) ? link.UserId.ToString() : name;
        }

        void Load<T>(string field, Func<T, Guid> parent, Func<T, string> label) where T : class, IModel, new()
        {
            var type = typeof(PassportAssignment<T>);
            var objectType = new T().GetObjectType();
            if (CanRead(objectType, nameof(ItSystemOwner.ItSystemId)) && CanRead(objectType, field))
                _rows[type] = [.. webData.GetList<T>(user).Where(row => parent(row) == systemId)
                    .Select(row =>
                    {
                        var name = label(row);
                        var option = PassportLabels.For(row, ReadDescriptionField, webData.FindCatalogRow);
                        return new PassportAssignment<T>
                        {
                            Id = row.Id, Name = name, Description = option?.Description ?? name,
                            UserId = canReadUsers && row is IChildUser person ? person.UserId : null
                        };
                    })];
            else
                _rows.Remove(type);
        }

        Load<ItSystemOwner>(nameof(ItSystemOwner.UserId), x => x.ItSystemId, PersonName);
        Load<ItSystemExploitationPerson>(nameof(ItSystemExploitationPerson.UserId), x => x.ItSystemId, PersonName);
        Load<ItSystemArchitect>(nameof(ItSystemArchitect.UserId), x => x.ItSystemId, PersonName);
        Load<ItSystemAdministrator>(nameof(ItSystemAdministrator.UserId), x => x.ItSystemId, PersonName);
        Load<ItSystemTeam>(nameof(ItSystemTeam.TeamId), x => x.ItSystemId,
            x => canReadTeams && x.Team is { } team && webData.CanReadField(team, nameof(TeamModel.Name), user) &&
                team.Name is { Length: > 0 } name ? name : x.TeamId.ToString());
        Data.PublishInvalidation(new(AssignmentTypes, 0));
    }

    public static IReadOnlySet<string> AssignmentTypes { get; } = new HashSet<string>
    {
        ItSystemOwner.OBJECT_TYPE, ItSystemExploitationPerson.OBJECT_TYPE, ItSystemArchitect.OBJECT_TYPE,
        ItSystemAdministrator.OBJECT_TYPE, ItSystemTeam.OBJECT_TYPE
    };
}
