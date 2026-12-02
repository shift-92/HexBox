using Common.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace Back.Controllers.Custom;

[Route("api/" + ItSystem.OBJECT_TYPE)]
public partial class ItSystemController(IDbContextFactory<DataContext> dataContextFactory, IHttpClientFactory clientFactory, DefaultService defaultService, ConnectionHub hub, IConfiguration configuration, PassportSchemaFiles schemaFiles) : CmdbControllerBase<ItSystem>(dataContextFactory, hub)
{
    private readonly IDbContextFactory<DataContext> _dataContextFactory = dataContextFactory;
    private readonly ConnectionHub _hub = hub;
    private readonly string _url = configuration.GetSection("Jira:Url").Value ?? throw new InvalidOperationException("Не найден Jira.Url.");
    private readonly string _token = "";// configuration.GetSection("Jira:Token").Value ?? throw new InvalidOperationException("Не найден Jira.Token.");

    /// <summary>
    /// Обновить IT системы
    /// </summary>
    [HttpPut, Route("[action]")]
    public async Task<IActionResult> UpdateOut([FromQuery] bool force = false)
    {
        var itSystemUpdated = !force && DateTime.TryParse(await defaultService.GetValue("INSIGHT_ITSYSTEM_UPDATED"), out var result) ? result : new DateTime(1990, 1, 1);
        var lastUpdated = itSystemUpdated;
        var insightItSystems = (await defaultService.GetValue("INSIGHT_ITSYSTEM")).JsonDeserialize(new List<ItSystemInsight>());

        using var jira = new JiraService(clientFactory, _url, _token);
        using var context = _dataContextFactory.CreateDbContext();
        var parameter = new Parameter { Context = context, HttpContext = HttpContext };
        var itSystems = await parameter.Context.Set<ItSystem>().ToArrayAsync();
        List<long> ids = [];

        foreach (var insightItSystem in insightItSystems)
        {
            string[] attributes = [.. insightItSystem.Fields.Values.Select(x => x.ToString()), .. insightItSystem.Includes.Values.Select(x => x.ToString()), insightItSystem.Passport.ToString()];
            var jiraItems = (await jira.GetInsightObjects(insightItSystem.Schema, insightItSystem.Type, attributes, itSystemUpdated)).JsonDeserialize<Insight.Root>(new()).ObjectEntries;
            var logins = jiraItems.SelectMany(x => x.Attributes).SelectMany(x => x.ObjectAttributeValues).Select(x => x.User?.Name.ToUpper()).OfType<string>().ToArray();
            var users = await parameter.Context.Set<User>().AsNoTracking().Where(x => !x.Deleted && logins.Contains(x.Login)).Select(x => new { x.Login, x.Id }).ToDictionaryAsync(x => x.Login, x => x.Id);

            foreach (var jiraItem in jiraItems)
            {
                if (force) ids.Add(jiraItem.Id);
                var itSystem = itSystems.FirstOrDefault(x => x.Key.Equals(jiraItem.Id));
                if (itSystem != null)
                {
                    itSystem.Deleted = false;
                    parameter.Context.Entry(itSystem).CurrentValues.SetValues(GetFields(jiraItem, insightItSystem));
                }
                else
                {
                    itSystem = new ItSystem { Id = Guid.NewGuid(), Key = jiraItem.Id };
                    await itSystem.BuildObject(GetFields(jiraItem, insightItSystem));
                    parameter.Context.Set<ItSystem>().Add(itSystem);
                }

                if (insightItSystem.Includes.TryGetValue(ItSystemExploitationPerson.OBJECT_TYPE, out var exploitationPersonId)) await UpdateUsers<ItSystemExploitationPerson>(jiraItem, exploitationPersonId, itSystem.Id, users);
                if (insightItSystem.Includes.TryGetValue(ItSystemOwner.OBJECT_TYPE, out var ownerId)) await UpdateUsers<ItSystemOwner>(jiraItem, ownerId, itSystem.Id, users);
                if (insightItSystem.Includes.TryGetValue(ItSystemArchitect.OBJECT_TYPE, out var architectId)) await UpdateUsers<ItSystemArchitect>(jiraItem, architectId, itSystem.Id, users);
                if (insightItSystem.Includes.TryGetValue(ItSystemAdministrator.OBJECT_TYPE, out var administratorId)) await UpdateUsers<ItSystemAdministrator>(jiraItem, administratorId, itSystem.Id, users);

                lastUpdated = lastUpdated < jiraItem.Updated ? jiraItem.Updated : lastUpdated;
            }
        }
        if (force)
            foreach (var itSystem in itSystems)
            {
                if (itSystem.Deleted || ids.Contains(itSystem.Key)) continue;
                itSystem.Deleted = true;
            }

        await Save(parameter, true);
        await defaultService.SetValue("INSIGHT_ITSYSTEM_UPDATED", lastUpdated.ToString("yyyy-MM-ddTHH:mm:ss.fff"));
        return Ok();

        async Task UpdateUsers<T>(Insight.ObjectEntry jira, int key, Guid itSystemId, Dictionary<string, Guid> users) where T : class, IModel, IChildUser, IChildItSystem, new()
        {
            var jiraUsers = jira.Attributes.FirstOrDefault(x => x.ObjectTypeAttributeId == key)?.ObjectAttributeValues.Select(x => x.User != null && users.TryGetValue(x.User.Name.ToUpper(), out var id) ? id : (Guid?)null).OfType<Guid>().ToArray() ?? [];
            var dbUsers = await parameter.Context.Set<T>().Where(x => x.ItSystemId == itSystemId).ToArrayAsync();
            // Удаление
            foreach (var dbUser in dbUsers)
            {
                if (jiraUsers.Contains(dbUser.UserId)) continue;
                parameter.Context.Set<T>().Remove(dbUser);
            }
            // Добавление
            foreach (var jiraUser in jiraUsers)
            {
                if (dbUsers.Any(x => x.UserId.Equals(jiraUser))) continue;
                parameter.Context.Set<T>().Add(new T { ItSystemId = itSystemId, UserId = jiraUser });
            }
        }
    }

    private static Dictionary<string, string?> GetFields(Insight.ObjectEntry jira, ItSystemInsight insight)
    {
        Dictionary<string, string?> fields = [];
        foreach (var field in insight.Fields)
        {
            var values = jira.Attributes.FirstOrDefault(x => x.ObjectTypeAttributeId == field.Value)?.ObjectAttributeValues.Select(x => x.DisplayValue);
            if (values == null) continue;
            fields.Add(field.Key, string.Join(", ", values));
        }
        var passportId = jira.Attributes.FirstOrDefault(x => x.ObjectTypeAttributeId == insight.Passport)?.ObjectAttributeValues[0].ConfluencePage?.Id;
        if (passportId.HasValue) fields.Add("Passport", string.Format($"https://{passportId}"));
        return fields;
    }

    private class Insight
    {
        public class Root
        {
            public ObjectEntry[] ObjectEntries { get; set; } = [];
        }

        public class ObjectEntry
        {
            public long Id { get; set; }
            public DateTime Updated { get; set; }
            public Attribute[] Attributes { get; set; } = [];
        }
        public class Attribute
        {
            public int ObjectTypeAttributeId { get; set; }
            public ObjectAttributeValue[] ObjectAttributeValues { get; set; } = [];
        }

        public class ObjectAttributeValue
        {
            public string? Value { get; set; }
            public string? DisplayValue { get; set; }
            public ConfluencePage? ConfluencePage { get; set; }
            public User? User { get; set; }
        }

        public class ConfluencePage
        {
            public long Id { get; set; }
        }

        public class User
        {
            public string Name { get; set; } = string.Empty;
        }
    }

    private class ItSystemInsight
    {
        public string Schema { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
        public int Passport { get; set; }
        public Dictionary<string, int> Fields { get; set; } = [];
        public Dictionary<string, int> Includes { get; set; } = [];
    }
}
