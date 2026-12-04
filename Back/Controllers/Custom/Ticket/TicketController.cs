using Common.Ticket.Engine;
using Common.Ticket.Metadata;
using Common.Ticket.Services;
using Microsoft.AspNetCore.JsonPatch.SystemTextJson;
using Microsoft.AspNetCore.Mvc;
using System.Reflection;
using System.Text.Json;
using System.Data;
using System.ComponentModel.DataAnnotations;
using SystemModel = Common.Models.ItSystem.ItSystem;
using Microsoft.AspNetCore.HttpLogging;
using Microsoft.AspNetCore.Authorization;

namespace Back.Controllers.Custom.Ticket;

[Route("api/" + Common.Models.Ticket.Ticket.OBJECT_TYPE)]
public class TicketController(ILogger<TicketController> logger, IDbContextFactory<DataContext> dataContextFactory, IHttpClientFactory clientFactory, DefaultService defaultService, ConnectionHub hub, IConfiguration configuration,
    ModelRegistry registry, HistoryEngine engine, CommandPlanner planner, EfRealDataApplier realDataApplier, EditorStateDiffer stateDiffer, PassportSchemaFiles schemaFiles) : CmdbControllerBase<Common.Models.Ticket.Ticket>(dataContextFactory, hub)
{
    private readonly IDbContextFactory<DataContext> _dataContextFactory = dataContextFactory;
    private readonly ConnectionHub _hub = hub;
    private readonly string _ticketUrl = configuration.GetSection("TicketUrl").Value ?? throw new InvalidOperationException("Не найден TicketUrl.");
    private readonly string _url = configuration.GetSection("Jira:Url").Value ?? throw new InvalidOperationException("Не найден Jira:Url.");
    private readonly string _token = configuration.GetSection("Jira:Token").Value ?? throw new InvalidOperationException("Не найден Jira:Token.");
    private const int MaxOperations = 10_000;

    public override async Task<IActionResult> Add([FromBody] Common.Models.Ticket.Ticket item) => Conflict(Errors.NOT_SUPPORT);
    public override async Task<IActionResult> Update([FromBody] Common.Models.Ticket.Ticket item) => Conflict(Errors.NOT_SUPPORT);
    public override async Task<IActionResult> AddOrUpdate([FromBody] Common.Models.Ticket.Ticket item) => Conflict(Errors.NOT_SUPPORT);
    public override async Task<IActionResult> Action(Guid? id, [FromBody] JsonPatchDocument<Common.Models.Ticket.Ticket> document) => Conflict(Errors.NOT_SUPPORT);
    public override async Task<IActionResult> Delete(Guid id) => Conflict(Errors.NOT_SUPPORT);

    /// <summary>
    /// Получить текущую заявку по изменению ИТ Системы или создать, если ее нет
    /// </summary>
    [HttpPost($"{Common.Models.ItSystem.ItSystem.OBJECT_TYPE}/{{itSystemId:guid}}")]
    public async Task<ActionResult<TicketDto>> ItSystem(Guid itSystemId, [FromQuery] bool add)
    {
        var userId = HttpContext.Request.Headers.TryGetValue("cmdb-user-id", out var user) && Guid.TryParse(user.ToString(), out var u) ? u : throw new Exception("Не указан 'cmdb-user-id'.");
        using var context = _dataContextFactory.CreateDbContext();

        IQueryable<Guid?> ActiveTicket(IQueryable<Common.Models.Ticket.Ticket> tickets) => tickets
            .Where(x => x.MainObjectType == Common.Models.ItSystem.ItSystem.OBJECT_TYPE && x.MainObjectKey == itSystemId &&
                (x.Status == EnumTicketStatus.Project || x.Status == EnumTicketStatus.Open || x.Status == EnumTicketStatus.InWork))
            .Select(x => (Guid?)x.Id);
        var tickets = context.Set<Common.Models.Ticket.Ticket>();
        var access = await ReadAccessAsync(context, userId, itSystemId, HttpContext.RequestAborted);
        if (access is null) return Forbid();
        if (!add) return Ok(new TicketDto(await ActiveTicket(tickets).FirstOrDefaultAsync(), itSystemId));
        var newId = Guid.NewGuid();
        var id = await context.TransactionAsync(async () =>
        {
            context.ChangeTracker.Clear();
            var existing = await ActiveTicket(tickets.FromSql($"SELECT * FROM [ticket].[tickets] WITH (UPDLOCK, HOLDLOCK) WHERE main_object_key = {itSystemId}")).FirstOrDefaultAsync();
            if (existing.HasValue) return existing.Value;
            await CreateProjectAsync(context, itSystemId, userId, newId);
            return newId;
        }, IsolationLevel.Serializable);
        if (id == newId)
        {
            await _hub.SendTicketHub(id, itSystemId, EnumTicketStatus.Project, HttpContext);
            await _hub.SendFrontHub(Common.Models.Ticket.Ticket.OBJECT_TYPE, id, [], Operation.Add, HttpContext);
        }
        return Ok(new TicketDto(id, itSystemId));
    }

    private async Task CreateProjectAsync(DataContext context, Guid itSystemId, Guid userId, Guid ticketId)
    {
        IQueryable<T> SnapshotRows<T>() where T : class => context.Set<T>().AsNoTracking();
        var typeId = (await SnapshotRows<TicketType>().Where(x => x.Type == Common.Models.ItSystem.ItSystem.OBJECT_TYPE).FirstOrDefaultAsync())?.Id ?? throw new Exception("Тип заявки не найден.");
        var system = await SnapshotRows<ItSystem>().FirstOrDefaultAsync(x => x.Id == itSystemId) ?? throw new Exception("ИТ Система не найдена.");
        List<IModel> rows = [system];
        rows.AddRange(await SnapshotRows<ItSystemTeam>().Where(link => link.ItSystemId == itSystemId).ToArrayAsync());
        var vms = SnapshotRows<Vm>().Where(x => x.ItSystemId == itSystemId);
        var vmIds = vms.Select(v => v.Id);
        rows.AddRange(await vms.ToArrayAsync());
        rows.AddRange(await SnapshotRows<VmDisk>().Where(x => vmIds.Contains(x.VmId)).ToArrayAsync());
        rows.AddRange(await SnapshotRows<VmSoftware>().Where(x => vmIds.Contains(x.VmId)).ToArrayAsync());
        rows.AddRange(await SnapshotRows<VmAdmin>().Where(x => vmIds.Contains(x.VmId)).ToArrayAsync());
        var clusters = SnapshotRows<Cluster>().Where(x => x.ItSystemId == itSystemId);
        var clusterIds = clusters.Select(v => v.Id);
        rows.AddRange(await clusters.ToArrayAsync());
        rows.AddRange(await SnapshotRows<VmDnsName>().Where(x => clusterIds.Contains(x.ClusterId)).ToArrayAsync());
        rows.AddRange(await SnapshotRows<VmAlias>().Where(x => (x.VmId.HasValue && vmIds.Contains(x.VmId.Value)) || (x.ClusterId.HasValue && clusterIds.Contains(x.ClusterId.Value))).ToArrayAsync());
        var ips = SnapshotRows<Ip>().Where(x => (x.VmId.HasValue && vmIds.Contains(x.VmId.Value)) || (x.ClusterId.HasValue && clusterIds.Contains(x.ClusterId.Value)));
        var ipIds = ips.Select(x => x.Id);
        rows.AddRange(await ips.ToArrayAsync());
        rows.AddRange(await SnapshotRows<RuleServerNet>().Where(x => (x.SourceId.HasValue && ipIds.Contains(x.SourceId.Value)) || (x.TargetId.HasValue && ipIds.Contains(x.TargetId.Value))).ToArrayAsync());
        var externalNets = SnapshotRows<RuleExternalNet>().Where(x => ipIds.Contains(x.IpId));
        var externalIds = externalNets.Select(x => x.Id);
        rows.AddRange(await externalNets.ToArrayAsync());
        rows.AddRange(await SnapshotRows<RuleExternalIp>().Where(x => externalIds.Contains(x.RuleId)).ToArrayAsync());
        var userNets = SnapshotRows<RuleUserNet>().Where(x => x.ItSystemId == itSystemId);
        var userNetIds = userNets.Select(x => x.Id);
        rows.AddRange(await userNets.ToArrayAsync());
        rows.AddRange(await SnapshotRows<RuleUserNetAccess>().Where(x => userNetIds.Contains(x.UserNetId)).ToArrayAsync());
        var original = FlatMapper.Capture(registry, rows);

        engine.Validate(original);
        var json = StateJson.Serialize(original);
        context.Set<Common.Models.Ticket.Ticket>().Add(new Common.Models.Ticket.Ticket
        {
            Id = ticketId,
            UserId = userId,
            MainObjectType = Common.Models.ItSystem.ItSystem.OBJECT_TYPE,
            MainObjectKey = itSystemId,
            TypeId = typeId,
            LastSequence = 0,
            Status = EnumTicketStatus.Project,
            OriginalJson = json,
            CurrentJson = json
        });
        context.Set<TicketStatus>().Add(new TicketStatus
        {
            UserId = userId,
            DateTimeUtc = DateTime.UtcNow.AddSeconds(-1),
            TicketId = ticketId,
            Status = EnumTicketStatus.Create
        });
        context.Set<TicketStatus>().Add(new TicketStatus
        {
            UserId = userId,
            DateTimeUtc = DateTime.UtcNow,
            TicketId = ticketId,
            Status = EnumTicketStatus.Project
        });

        await context.SaveChangesAsync();
    }

    /// <summary>
    /// Получить заявку
    /// </summary>
    [HttpGet("{ticketId:guid}")]
    public async Task<ActionResult<TicketInfoDto>> GetTicket(Guid ticketId, CancellationToken ct)
    {
        var userId = HttpContext.Request.Headers.TryGetValue("cmdb-user-id", out var user) && Guid.TryParse(user.ToString(), out var u) ? u : throw new Exception("Не указан 'cmdb-user-id'.");

        using var db = _dataContextFactory.CreateDbContext();

        var row = await db.Set<Common.Models.Ticket.Ticket>().Include(x => x.Statuses).AsNoTracking().SingleOrDefaultAsync(x => x.Id == ticketId, ct);

        if (row is null) return NotFound();
        var access = await ReadAccessAsync(db, userId, row.MainObjectKey, ct);
        if (access is null) return Forbid();

        var original = access.Rows(StateJson.Deserialize(row.OriginalJson));
        var current = row.CurrentJson == row.OriginalJson ? original : access.Rows(StateJson.Deserialize(row.CurrentJson));

        var required = await RequiredFieldsAsync(db, row, ct);
        var visible = VisibleRequirements(required, access);
        return Ok(new TicketInfoDto(row.Id, row.MainObjectKey, row.LastSequence, row.Status, [.. row.Statuses.Select(x => new TicketStatusDto(x.DateTimeUtc, x.Status, x.RoleId, x.UserId, x.Comment, x.SequenceId))], original, current, access.ReadableFields, access.Version, visible, OuterKey: access.CanReadOuterKey ? row.OuterKey : null));
    }

    [Authorize(Roles = DefaultService.ACCESS, AuthenticationSchemes = Configure.AUTHENTICATE_SCHEME_SERVICE)]
    [HttpPost("rule-history/{ruleType}")]
    public async Task<ActionResult<RuleTicketDto[]>> RuleHistory(string ruleType, [FromBody] Guid[] ids, CancellationToken ct)
    {
        if (ruleType is not (RuleServerNet.OBJECT_TYPE or RuleExternalNet.OBJECT_TYPE or RuleUserNetAccess.OBJECT_TYPE) ||
            ids is null || ids.Length > 1000) return BadRequest("Некорректный запрос истории сетевых правил.");
        if (ids.Length == 0) return Ok(Array.Empty<RuleTicketDto>());
        var userId = HttpContext.GetUserId();
        if (userId == Guid.Empty) return Forbid();
        await using var db = await _dataContextFactory.CreateDbContextAsync(ct);
        var roles = await UserRoles(db, userId).Include(role => role.Accesses).AsNoTracking().ToListAsync(ct);
        var access = new TicketReadAccess(registry, roles);
        if (!access.CanRead(ruleType) && !CanReadCatalogType(registry.Get(ruleType).ClrType, roles))
            return Ok(Array.Empty<RuleTicketDto>());
        var systems = TicketReadAccess.VisibleSystems(db, roles, userId).Select(system => system.Id);
        var links = db.Set<RuleTicketLink>().Where(link => link.RuleType == ruleType && ids.Contains(link.RuleId) &&
            link.Ticket.Status == EnumTicketStatus.Completed && link.Ticket.MainObjectType == SystemModel.OBJECT_TYPE &&
            systems.Contains(link.Ticket.MainObjectKey));
        var result = await links.Select(link => new RuleTicketDto(link.RuleId, link.TicketId, link.Ticket.MainObjectKey,
            access.CanReadOuterKey ? link.Ticket.OuterKey : null, link.Created,
            link.Ticket.Statuses.Where(status => status.Status == EnumTicketStatus.Completed).Max(status => (DateTime?)status.DateTimeUtc)))
            .ToArrayAsync(ct);
        return result.Select(link => link.CompletedUtc is DateTime date
            ? link with { CompletedUtc = DateTime.SpecifyKind(date, DateTimeKind.Utc) } : link).ToArray();
    }

    private Task<Dictionary<string, string[]>> RequiredFieldsAsync(DataContext db, Common.Models.Ticket.Ticket ticket, CancellationToken ct) =>
        RequiredFieldsAsync(db, ticket.Status, ticket.Statuses.MaxBy(s => (s.DateTimeUtc, s.SequenceId))?.RoleId, ct);

    private async Task<Dictionary<string, string[]>> RequiredFieldsAsync(DataContext db, EnumTicketStatus status, Guid? assignedRole, CancellationToken ct)
    {
        Guid? roleId = status switch
        {
            EnumTicketStatus.Project => EnumRole.ManagerItSystem.ToGuid(),
            EnumTicketStatus.Open or EnumTicketStatus.InWork => assignedRole,
            _ => null
        };
        if (roleId is null) return [];
        var grants = await db.Set<RoleAccess>().Where(a => a.RoleId == roleId && a.Level.HasFlag(EnumLevelAccess.TicketRequired))
            .Select(a => a.Access).ToListAsync(ct);
        return TicketRequiredFields.ForRole(registry, grants);
    }

    private static Dictionary<string, string[]> VisibleRequirements(Dictionary<string, string[]> required, TicketReadAccess access) =>
        required.Select(pair => (pair.Key, Fields: pair.Value.Where(field => CanReadRequirement(access, pair.Key, field)).ToArray()))
            .Where(pair => pair.Fields.Length > 0).ToDictionary(pair => pair.Key, pair => pair.Fields);

    private static bool CanReadRequirement(TicketReadAccess access, string type, string field)
    {
        if (field == nameof(Vm.Ips) && type is Vm.OBJECT_TYPE or Cluster.OBJECT_TYPE)
            return access.CanRead(type) && access.CanRead(Ip.OBJECT_TYPE, nameof(Ip.Address)) &&
                access.CanRead(Ip.OBJECT_TYPE, type == Vm.OBJECT_TYPE ? nameof(Ip.VmId) : nameof(Ip.ClusterId));
        return access.CanRead(type, field);
    }

    /// <summary>
    /// История после указанной версии
    /// </summary>
    [HttpGet("{ticketId:guid}/actions")]
    public async Task<ActionResult<HistoryPageDto>> GetActions(Guid ticketId, [FromQuery] long afterSequence = 0, [FromQuery] int take = 200, CancellationToken ct = default, [FromQuery] bool includeRequirements = false)
    {
        var userId = HttpContext.Request.Headers.TryGetValue("cmdb-user-id", out var user) && Guid.TryParse(user.ToString(), out var u) ? u : throw new Exception("Не указан 'cmdb-user-id'.");

        using var db = _dataContextFactory.CreateDbContext();

        if (afterSequence < 0 || take is < 1 or > 1000) return BadRequest("Некорректные параметры страницы.");

        var ticket = await db.Set<Common.Models.Ticket.Ticket>().Where(x => x.Id == ticketId)
            .Select(x => new { x.MainObjectKey, x.LastSequence, x.Status, StatusRevision = x.Statuses.Count,
                RoleId = x.Statuses.OrderByDescending(s => s.DateTimeUtc).ThenByDescending(s => s.SequenceId).Select(s => s.RoleId).FirstOrDefault() })
            .SingleOrDefaultAsync(ct);

        if (ticket is null) return NotFound();
        var access = await ReadAccessAsync(db, userId, ticket.MainObjectKey, ct);
        if (access is null) return Forbid();

        // Ограничиваем выборку уже прочитанной верхней границей.
        var head = ticket.LastSequence;

        if (afterSequence > head) return BadRequest("afterSequence больше версии сессии.");

        var jsonRows = await db.Set<TicketAction>().AsNoTracking().Where(x => x.TicketId == ticketId && x.Sequence > afterSequence && x.Sequence <= head).OrderBy(x => x.Sequence).Take(take).Select(x => x.ActionJson).ToListAsync(ct);

        var actions = jsonRows.Select(DeserializeAction).Select(access.Action).ToList();

        var lastReturned = actions.Count == 0 ? afterSequence : actions[^1].Sequence;
        var required = includeRequirements ? VisibleRequirements(await RequiredFieldsAsync(db, ticket.Status, ticket.RoleId, ct), access) : null;

        return Ok(new HistoryPageDto(
            HeadSequence: head,
            Actions: actions,
            HasMore: lastReturned < head, AccessVersion: access.Version, StatusRevision: ticket.StatusRevision, RequiredFields: required));
    }

    /// <summary>
    /// Схема из снимка заявки, включая завершённые заявки.
    /// </summary>
    [Authorize(Roles = DefaultService.ACCESS, AuthenticationSchemes = Configure.AUTHENTICATE_SCHEME_SERVICE)]
    [HttpGet("{ticketId:guid}/schema/{systemId:guid}")]
    public async Task<IActionResult> GetSchema(Guid ticketId, Guid systemId, CancellationToken ct)
    {
        await using var db = await _dataContextFactory.CreateDbContextAsync(ct);
        var access = await ReadAccessAsync(db, HttpContext.GetUserId(), systemId, ct);
        if (access?.CanRead(SystemModel.OBJECT_TYPE, nameof(SystemModel.Schema)) != true) return Forbid();
        var ticket = await db.Database.SqlQuery<SchemaSnapshot>($"""
            SELECT t.status AS Status, current_schema.Name AS CurrentName,
                (SELECT original.Name
                 FROM OPENJSON(CASE WHEN t.status IN ({(byte)EnumTicketStatus.Completed}, {(byte)EnumTicketStatus.NotCompleted})
                                    AND current_schema.Name IS NULL THEN t.original_json END)
                 WITH (Type nvarchar(50) '$.key.type', Id uniqueidentifier '$.key.id', Name nvarchar(max) '$.properties.Schema') original
                 WHERE original.Type = t.main_object_type AND original.Id = t.main_object_key) AS OriginalName
            FROM [ticket].[tickets] t
            OUTER APPLY (
                SELECT snapshot.Name FROM OPENJSON(t.current_json)
                WITH (Type nvarchar(50) '$.key.type', Id uniqueidentifier '$.key.id', Name nvarchar(max) '$.properties.Schema') snapshot
                WHERE snapshot.Type = t.main_object_type AND snapshot.Id = t.main_object_key
            ) current_schema
            WHERE t.id = {ticketId} AND t.main_object_type = {SystemModel.OBJECT_TYPE} AND t.main_object_key = {systemId}
            """).SingleOrDefaultAsync(ct);
        if (ticket is null) return NotFound();
        var closed = (EnumTicketStatus)ticket.Status is EnumTicketStatus.Completed or EnumTicketStatus.NotCompleted;
        if (closed) await schemaFiles.PruneAsync(systemId);
        if (ticket.OriginalName is { } original && !schemaFiles.Exists(systemId, original))
            return Ok(new PassportSchemaImage(null, null, Deleted: true));
        return Ok(await schemaFiles.ReadAsync(systemId, ticket.CurrentName, closed, ct));
    }

    private sealed record SchemaSnapshot(byte Status, string? CurrentName, string? OriginalName);

    [Authorize(Roles = DefaultService.ACCESS, AuthenticationSchemes = Configure.AUTHENTICATE_SCHEME_SERVICE)]
    [HttpPut("{ticketId:guid}/schema/{systemId:guid}")]
    [RequestSizeLimit(8 * 1024 * 1024)]
    [HttpLogging(HttpLoggingFields.All & ~HttpLoggingFields.RequestBody)]
    public async Task<ActionResult<StoredAction>> ChangeSchema(Guid ticketId, Guid systemId, PassportSchemaChange change)
    {
        string? name;
        try { name = PassportSchemaFiles.FileName(change); }
        catch (ChangeValidationException ex) { return BadRequest(ex.Message); }
        var key = new EntityKey(SystemModel.OBJECT_TYPE, systemId);
        return await SubmitCore(ticketId, new ChangeCommand
        {
            TicketId = ticketId, ActionId = change.ActionId, Entity = key, ExpectedSequence = change.ExpectedSequence,
            Kind = "patch", Title = "Изменение архитектурной схемы", Operations = [Patch.Set(key, nameof(SystemModel.Schema), name)]
        }, change);
    }

    /// <summary>
    /// Сохранить действие
    /// </summary>
    [HttpPost("{ticketId:guid}/actions")]
    [RequestSizeLimit(4 * 1024 * 1024)]
    public Task<ActionResult<StoredAction>> Submit(Guid ticketId, [FromBody] ChangeCommand command) =>
        SubmitCore(ticketId, command, null);

    private async Task<ActionResult<StoredAction>> SubmitCore(Guid ticketId, ChangeCommand command, PassportSchemaChange? schemaChange)
    {
        var userId = HttpContext.Request.Headers.TryGetValue("cmdb-user-id", out var user) && Guid.TryParse(user.ToString(), out var u) ? u : throw new Exception("Не указан 'cmdb-user-id'.");

        if (command.TicketId != ticketId || command.SchemaVersion != 1 || command.ActionId == Guid.Empty || command.ExpectedSequence < 0 || string.IsNullOrWhiteSpace(command.Title) || command.Title.Length > 500 || command.Operations is null || command.Operations.Count > MaxOperations)
            return BadRequest(new ChangeErrorDto("invalid_request", "Некорректный запрос."));
        if (command.Entities is null || command.Entities.Count > 1000) return BadRequest("Недопустимое количество выбранных объектов.");

        var requestJson = JsonSerializer.Serialize(command, ChangeJson.Options);
        using var context = _dataContextFactory.CreateDbContext();

        (Guid ObjectId, EnumTicketStatus Status)? notification = null;
        List<HubOperation> reservations = [];
        async Task<ActionResult<StoredAction>> SubmitAction()
        {
            context.ChangeTracker.Clear();
            reservations.Clear();
            notification = null;
            // Все операции записи/завершения сессии должны брать такую же блокировку.
            var ticket = await context.Set<Common.Models.Ticket.Ticket>().FromSql($"SELECT * FROM [ticket].[Tickets] WITH (UPDLOCK, HOLDLOCK) WHERE Id = {ticketId}").SingleOrDefaultAsync();
            if (ticket is null) return NotFound();
            var roles = await UserRoles(context, userId).Include(r => r.Accesses).AsNoTracking().ToListAsync();
            var access = await ReadAccessAsync(context, userId, ticket.MainObjectKey, HttpContext.RequestAborted, roles);
            if (access is null) return Forbid();
            // Идемпотентность проверяется до проверки версии и до проверки IsCompleted.
            var existing = await context.Set<TicketAction>().AsNoTracking().SingleOrDefaultAsync(x => x.TicketId == ticketId && x.Id == command.ActionId);
            if (existing is not null)
            {
                if (existing.UserId != userId || existing.RequestJson != requestJson) return Conflict(new ChangeErrorDto("action_id_reused", "ActionId уже использован другим запросом."));
                return Ok(access.Action(DeserializeAction(existing.ActionJson)));
            }
            if (ticket.Status == EnumTicketStatus.Completed || ticket.Status == EnumTicketStatus.NotCompleted) return Conflict(new ChangeErrorDto("session_completed", "Сессия завершена."));
            if (ticket.Status == EnumTicketStatus.Open) return Forbid();
            if (ticket.Status == EnumTicketStatus.InWork && await context.Set<TicketStatus>()
                .Where(s => s.TicketId == ticketId).OrderByDescending(s => s.DateTimeUtc).ThenByDescending(s => s.SequenceId).Select(s => s.UserId).FirstAsync() != userId)
                return Forbid();
            if (ticket.LastSequence != command.ExpectedSequence) return Conflict(new ChangeErrorDto("sequence_conflict", "История была изменена другой сессией.", ticket.LastSequence));
            var current = StateJson.Deserialize(ticket.CurrentJson);

            try
            {
                var history = command.Kind is "restore" or "restoreMany" or "rollback" ? await LoadHistoryAsync(context, ticket) : [];
                var original = StateJson.Deserialize(ticket.OriginalJson);
                var planned = planner.Plan(command, original, current, history, ticket.LastSequence);
                var operations = planned.Operations;
                if (operations.Count == 0 || operations.Count > MaxOperations) throw new ChangeValidationException($"Действие должно содержать от 1 до {MaxOperations} операций.");
                var applied = engine.Apply(current, operations);
                var paths = operations.Select(op => Patch.Parse(op.Path)).Distinct().ToArray();
                foreach (var changes in paths.GroupBy(path => path.Key))
                {
                    var key = changes.Key;
                    var row = applied.State.Entities[key];
                    ValidatePassportRow(ticket.MainObjectKey, original, applied.State, row);
                    if (row.IsDeleted) continue;
                    foreach (var (field, value) in row.Properties.Where(p => DeferredRuleIp.Supports(key.Type, p.Key)))
                    {
                        if (DeferredRuleIp.Host(value) is { } host &&
                            changes.Any(path => path.Part == "entity" || path.Property == field) &&
                            (!access.CanRead(host.Type) || !access.CanRead(key.Type, field) ||
                             !access.CanRead(Ip.OBJECT_TYPE, DeferredRuleIp.OwnerField(host)))) return Forbid();
                        DeferredRuleIp.ValidateChoice(original, current, applied.State, row, field, value, command.Kind == "rollback");
                    }
                }
                foreach (var path in paths)
                {
                    if (!access.CanRead(path.Key.Type, path.Property)) return Forbid();
                    var model = registry.Get(path.Key.Type);
                    if (!CanWrite(model.ClrType, roles)) return Forbid();
                    if (path.Property != null && !CanWrite(model.Properties[path.Property], roles)) return Forbid();
                    if (path.Part == "entity" && !CanWriteAddedRow(model, applied.State.Entities[path.Key], roles)) return Forbid();
                }

                var teamChanges = paths.Select(path => path.Key).Distinct().Where(key => key.Type == ItSystemTeam.OBJECT_TYPE && !original.Entities.ContainsKey(key))
                    .Select(key => applied.State.Entities[key]).Where(row => !row.IsDeleted).ToArray();
                if (teamChanges.Length > 0 && !UserRoleAccess.Allows(typeof(Team), roles, EnumLevelAccess.Read)) return Forbid();
                await ValidateTeamAssignmentsAsync(context, ticket.MainObjectKey, teamChanges, HttpContext.RequestAborted);

                var previousSchema = PassportSchemaFiles.SnapshotName(current, ticket.MainObjectKey);
                var nextSchema = PassportSchemaFiles.SnapshotName(applied.State, ticket.MainObjectKey);
                if (schemaChange != null && previousSchema != schemaChange.ExpectedVersion)
                    return Conflict(new ChangeErrorDto("schema_conflict", "Схема уже изменилась."));
                if (previousSchema != nextSchema && schemaChange is null)
                {
                    if (command.Kind != "rollback") return BadRequest("Измените изображение на вкладке «Архитектурная схема».");
                    if (nextSchema != null && !schemaFiles.Exists(ticket.MainObjectKey, nextSchema))
                        return BadRequest("Файл схемы удалён.");
                }

                await TicketIpReservations.ReserveAsync(context, ticketId, original, applied.State, paths.Select(p => p.Key));
                var action = new StoredAction(
                    SchemaVersion: 1,
                    ActionId: command.ActionId,
                    TicketId: ticketId,
                    Sequence: ticket.LastSequence + 1,
                    CreatedAt: DateTime.UtcNow,
                    Title: command.Title,
                    Operations: operations,
                    InverseOperations: applied.InverseOperations,
                    UserId: userId,
                    DeletionGroups: planned.DeletionGroups);

                context.Set<TicketAction>().Add(new TicketAction
                {
                    Id = action.ActionId,
                    TicketId = ticketId,
                    Sequence = action.Sequence,
                    UserId = userId,
                    DateTimeUtc = action.CreatedAt,
                    RequestJson = requestJson,
                    ActionJson = JsonSerializer.Serialize(action, ChangeJson.Options)
                });

                ticket.CurrentJson = StateJson.Serialize(applied.State);
                ticket.LastSequence = action.Sequence;

                if (context.ChangeTracker.Entries<Ip>().Any(e => e.State == EntityState.Added))
                    await Save(new Parameter { Context = context, ReservationTicketId = ticketId }, true, reservations);
                else
                    await context.SaveChangesAsync();
                if (schemaChange?.Image is { } bytes)
                    await schemaFiles.WriteAsync(ticket.MainObjectKey, nextSchema!, bytes, HttpContext.RequestAborted);
                notification = (ticket.MainObjectKey, ticket.Status);
                return Ok(access.Action(action));
            }
            catch (ChangeValidationException ex)
            {
                return BadRequest(new ChangeErrorDto("invalid_change", ex.Message));
            }
            catch (JsonException)
            {
                return BadRequest(new ChangeErrorDto("invalid_json_value", "Некорректное значение JSON в операции."));
            }
            catch (FormatException)
            {
                return BadRequest(new ChangeErrorDto("invalid_value_format", "Некорректный формат значения."));
            }
        }
        ActionResult<StoredAction> result;
        try
        {
            result = await context.TransactionAsync(SubmitAction, IsolationLevel.Serializable);
        }
        catch (Extensions.ValidationException ex)
        {
            return BadRequest(new ChangeErrorDto("invalid_change", string.Join(" ", ex.Errors.Select(error => error.Message))));
        }
        catch (RealDataConflictException ex)
        {
            return Conflict(new ChangeErrorDto("ip_conflict", ex.Message));
        }
        catch (EntityFramework.Exceptions.Common.UniqueConstraintException ex) when (ex.ConstraintName is "ips_ip" or "ips_value" || ex.Entries.Any(e => e.Entity is Ip))
        {
            return Conflict(new ChangeErrorDto("ip_conflict", "IP уже занят."));
        }
        await _hub.SendFrontHub(reservations.Where(op => op.Type == Ip.OBJECT_TYPE).ToList(), HttpContext);
        if (notification is { } change) await _hub.SendTicketHub(ticketId, change.ObjectId, change.Status, HttpContext);
        return result;
    }

    private static void ValidatePassportRow(Guid systemId, EditorState original, EditorState state, TicketEntityState row)
    {
        Guid? Link(string field) => row.Properties.TryGetValue(field, out var value) && value.ValueKind == JsonValueKind.String
            && value.TryGetGuid(out var id) ? id : null;
        bool InSnapshot(string type, string field) => Link(field) is Guid id
            && state.Entities.TryGetValue(new(type, id), out var parent) && !parent.IsDeleted;
        bool LocalEndpoint(string field) => InSnapshot(Ip.OBJECT_TYPE, field) ||
            row.Properties.TryGetValue(field, out var value) && DeferredRuleIp.Host(value) is { } host &&
            state.Entities.TryGetValue(host, out var owner) && !owner.IsDeleted &&
            owner.Properties[nameof(Vm.ItSystemId)].GetGuid() == systemId;

        if (row.Key.Type == Common.Models.ItSystem.ItSystem.OBJECT_TYPE && (row.Key.Id != systemId || row.IsDeleted))
            throw new ChangeValidationException("В заявке можно изменять только поля текущей ИТ-системы.");
        if (row.Key.Type == ItSystemTeam.OBJECT_TYPE)
        {
            if (Link(nameof(ItSystemTeam.ItSystemId)) != systemId)
                throw new ChangeValidationException("Назначение команды должно относиться к текущей ИТ-системе.");
            if (original.Entities.TryGetValue(row.Key, out var assignment) &&
                Link(nameof(ItSystemTeam.TeamId)) != assignment.Properties[nameof(ItSystemTeam.TeamId)].GetGuid())
                throw new ChangeValidationException("Для замены команды снимите текущее назначение и добавьте новое.");
        }
        if (row.IsDeleted) return;
        if (row.Key.Type == ItSystemTeam.OBJECT_TYPE)
        {
            if (Link(nameof(ItSystemTeam.TeamId)) is not Guid teamId || teamId == Guid.Empty)
                throw new ChangeValidationException("Выберите команду.");
            if (state.Entities.Values.Any(other => other.Key.Type == ItSystemTeam.OBJECT_TYPE && other.Key != row.Key &&
                !other.IsDeleted && other.Properties[nameof(ItSystemTeam.TeamId)].GetGuid() == teamId))
                throw new ChangeValidationException("Эта команда уже добавлена в заявку.");
        }
        if (row.Key.Type == RuleUserNet.OBJECT_TYPE)
        {
            if (Link(nameof(RuleUserNet.GroupId)) is not Guid groupId || groupId == Guid.Empty)
                throw new ChangeValidationException("Выберите группу доступа.");
            if (state.Entities.Values.Any(other => other.Key.Type == RuleUserNet.OBJECT_TYPE && other.Key != row.Key && !other.IsDeleted &&
                other.Properties[nameof(RuleUserNet.ItSystemId)].GetGuid() == systemId && other.Properties[nameof(RuleUserNet.GroupId)].GetGuid() == groupId))
                throw new ChangeValidationException("Эта группа уже добавлена в ИТ-систему.");
        }
        if (row.Key.Type == Vm.OBJECT_TYPE && Link(nameof(Vm.ClusterId)) is Guid clusterId &&
            (!state.Entities.TryGetValue(new(Cluster.OBJECT_TYPE, clusterId), out var cluster) || cluster.IsDeleted ||
             !cluster.Properties.TryGetValue(nameof(Cluster.ItSystemId), out var clusterSystem) ||
             clusterSystem.GetGuid() != Link(nameof(Vm.ItSystemId))))
            throw new ChangeValidationException(VmClusterMembership.DifferentSystems);
        var belongs = row.Key.Type switch
        {
            Vm.OBJECT_TYPE or Cluster.OBJECT_TYPE or RuleUserNet.OBJECT_TYPE => Link(nameof(Vm.ItSystemId)) == systemId,
            Ip.OBJECT_TYPE => (Link(nameof(Ip.VmId)).HasValue != Link(nameof(Ip.ClusterId)).HasValue)
                && (InSnapshot(Vm.OBJECT_TYPE, nameof(Ip.VmId)) || InSnapshot(Cluster.OBJECT_TYPE, nameof(Ip.ClusterId))),
            VmAlias.OBJECT_TYPE => (Link(nameof(VmAlias.VmId)).HasValue != Link(nameof(VmAlias.ClusterId)).HasValue)
                && (InSnapshot(Vm.OBJECT_TYPE, nameof(VmAlias.VmId)) || InSnapshot(Cluster.OBJECT_TYPE, nameof(VmAlias.ClusterId))),
            RuleExternalNet.OBJECT_TYPE => LocalEndpoint(nameof(RuleExternalNet.IpId)),
            RuleServerNet.OBJECT_TYPE => LocalEndpoint(nameof(RuleServerNet.SourceId)) || LocalEndpoint(nameof(RuleServerNet.TargetId)),
            RuleUserNetAccess.OBJECT_TYPE =>
                LocalEndpoint(nameof(RuleUserNetAccess.IpId)) && InSnapshot(RuleUserNet.OBJECT_TYPE, nameof(RuleUserNetAccess.UserNetId)),
            _ => true
        };
        if (!belongs) throw new ChangeValidationException(row.Key.Type switch
        {
            RuleUserNetAccess.OBJECT_TYPE => "IP и группа доступа должны относиться к текущей ИТ-системе.",
            RuleServerNet.OBJECT_TYPE => "Источник или назначение должны относиться к текущей ИТ-системе.",
            RuleExternalNet.OBJECT_TYPE => "Источник должен относиться к текущей ИТ-системе.",
            _ => "Объект должен быть связан с текущей ИТ-системой."
        });
    }

    private static async Task ValidateTeamAssignmentsAsync(DataContext db, Guid systemId, IEnumerable<TicketEntityState> rows, CancellationToken ct)
    {
        var teams = rows.Select(row => row.Properties[nameof(ItSystemTeam.TeamId)].GetGuid()).Distinct().ToArray();
        if (teams.Length == 0) return;
        if (await db.Set<Team>().CountAsync(team => teams.Contains(team.Id), ct) != teams.Length)
            throw new ChangeValidationException("Выбранная команда отсутствует в справочнике.");
        if (await db.Set<ItSystemTeam>().AnyAsync(link => link.ItSystemId == systemId && teams.Contains(link.TeamId), ct))
            throw new ChangeValidationException("Команда уже назначена этой ИТ-системе.");
    }

    private async Task<TicketReadAccess?> ReadAccessAsync(DataContext db, Guid userId, Guid systemId, CancellationToken ct, List<Role>? roles = null)
    {
        roles ??= await UserRoles(db, userId).Include(r => r.Accesses).AsNoTracking().ToListAsync(ct);
        var access = new TicketReadAccess(registry, roles);
        if (!access.CanRead(Common.Models.ItSystem.ItSystem.OBJECT_TYPE)) return null;
        if (TicketReadAccess.CanReadAllSystems(roles)) return access;
        var member = await TicketReadAccess.VisibleSystems(db, roles, userId).AnyAsync(s => s.Id == systemId, ct);
        return member ? access : null;
    }

    private static IQueryable<Role> UserRoles(DataContext context, Guid userId) => UserRoleAccess.Roles(context, userId);

    private static bool CanWrite(MemberInfo member, List<Role> roles)
        => UserRoleAccess.Allows(member, roles, EnumLevelAccess.TicketWrite);

    private static bool CanWriteAddedRow(ModelMetadata model, TicketEntityState row, List<Role> roles)
    {
        var defaults = (IModel)Activator.CreateInstance(model.ClrType)!;
        return model.Properties.Values.All(p => Equals(p.GetValue(defaults), ScalarValues.Read(p, row.Properties[p.Name]))
            || CanWrite(p, roles));
    }

    [HttpPost("{ticketId:guid}/status")]
    public async Task<IActionResult> ChangeStatus(Guid ticketId, [FromBody] StatusTicketRequest request)
    {
        var userId = request.UserId.HasValue && IsAdmin() ? request.UserId.Value : (HttpContext.Request.Headers.TryGetValue("cmdb-user-id", out var user) && Guid.TryParse(user.ToString(), out var u) ? u : throw new Exception("Не указан 'cmdb-user-id'."));
        if (request.ExpectedSequence < 0) return BadRequest("Некорректная версия.");
        using var context = _dataContextFactory.CreateDbContext();
        var parameter = new Parameter() { Context = context, ReservationTicketId = ticketId, IsPassportSchemaChange = true };
        Common.Models.Ticket.Ticket? ticket = null;
        List<HubOperation> pendingNotifications = [];
        List<HubOperation> released = [];
        try
        {
            var rejection = await context.TransactionAsync<IActionResult?>(async () =>
            {
                context.ChangeTracker.Clear();
                pendingNotifications.Clear();
                released.Clear();
                ticket = await context.Set<Common.Models.Ticket.Ticket>()
                    .FromSql($"SELECT * FROM [ticket].[tickets] WITH (UPDLOCK, HOLDLOCK) WHERE id = {ticketId}")
                    .Include(x => x.Statuses).SingleOrDefaultAsync();
                if (ticket is null) return NotFound();
                var access = await ReadAccessAsync(context, userId, ticket.MainObjectKey, HttpContext.RequestAborted);
                if (access is null) return Forbid();
                if (ticket.LastSequence != request.ExpectedSequence) throw new SequenceConflictException(ticket.LastSequence);
                var last = ticket.Statuses.MaxBy(s => (s.DateTimeUtc, s.SequenceId));
                if (last is null || (request.ExpectedStatusSequence is long expected && last.SequenceId != expected))
                    return Conflict(new ChangeErrorDto("status_conflict", "Этап согласования заявки изменился."));
                if (ticket.Status is EnumTicketStatus.Completed or EnumTicketStatus.NotCompleted)
                    return Conflict(new ChangeErrorDto("session_completed", "Заявка завершена."));
                if (request.NextStatus is not (EnumNextStatus.Stay or EnumNextStatus.Next or EnumNextStatus.Stop) || (ticket.Status == EnumTicketStatus.Project && request.NextStatus == EnumNextStatus.Stay))
                    return BadRequest(new ChangeErrorDto("invalid_transition", "Переход недоступен."));
                if (ticket.Status is EnumTicketStatus.Open or EnumTicketStatus.InWork)
                {
                    var admin = EnumRole.Administrator.ToGuid();
                    var inRole = await UserRoles(context, userId).AnyAsync(r => r.Id == last.RoleId || r.Id == admin);
                    if (!inRole || (ticket.Status == EnumTicketStatus.InWork && request.NextStatus != EnumNextStatus.Stay && last.UserId != userId))
                        return Forbid();
                }
                var ticketType = await context.Set<TicketType>().Include(x => x.Approvals).ThenInclude(x => x.Role).ThenInclude(x => x.Accesses).AsNoTracking().Where(x => x.Type == ticket.MainObjectType).FirstOrDefaultAsync() ?? throw new Exception("Тип заявки не найден.");
                var original = StateJson.Deserialize(ticket.OriginalJson);
                var final = StateJson.Deserialize(ticket.CurrentJson);
                var difference = stateDiffer.Compare(original, final);
                if (request.NextStatus == EnumNextStatus.Next)
                    foreach (var change in difference) ValidatePassportRow(ticket.MainObjectKey, original, final, change.Current);
                if (ticket.Status == EnumTicketStatus.Project && request.NextStatus == EnumNextStatus.Next)
                {
                    if (difference.Count == 0) return BadRequest(new ChangeErrorDto("empty_project", "План работ пуст. Добавьте изменение перед отправкой заявки."));
                    var roles = await UserRoles(context, userId).Include(r => r.Accesses).AsNoTracking().ToListAsync();
                    foreach (var item in difference)
                    {
                        var model = registry.Get(item.Key.Type);
                        if (!CanWrite(model.ClrType, roles) || item.Properties.Any(p => !CanWrite(model.Properties[p.Property], roles))
                            || (item.Kind == EntityChangeKind.Added && !CanWriteAddedRow(model, item.Current, roles))) return Forbid();
                    }
                }
                if (request.NextStatus == EnumNextStatus.Next && ticket.Status is EnumTicketStatus.Project or EnumTicketStatus.InWork)
                {
                    var required = await RequiredFieldsAsync(context, ticket, HttpContext.RequestAborted);
                    foreach (var (key, field) in TicketRequiredFields.Missing(registry, final, required, ticket.Status))
                    {
                        if (!CanReadRequirement(access, key.Type, field))
                            return BadRequest(new ChangeErrorDto("required_field", "На этом этапе не заполнено обязательное поле с ограниченным доступом."));
                        var type = registry.Get(key.Type).ClrType;
                        var row = final.Entities[key];
                        var label = access.CanRead(key.Type, nameof(Vm.Name)) && row.Properties.TryGetValue(nameof(Vm.Name), out var name) &&
                            !string.IsNullOrWhiteSpace(name.GetString()) ? name.GetString() : key.Id.ToString();
                        var title = type.GetCustomAttribute<DisplayAttribute>()?.Name ?? key.Type;
                        var message = field == nameof(Vm.Ips) ? "Укажите хотя бы один IP-адрес" :
                            $"Заполните поле «{type.GetProperty(field)?.GetCustomAttribute<DisplayAttribute>()?.Name ?? field}»";
                        return BadRequest(new ChangeErrorDto("required_field", $"{title} «{label}». {message}."));
                    }
                }
                var jiraTask = await NextStatus(ticket, ticketType, difference, final, userId, request.Comment, request.NextStatus);

                if (ticket.Status.Equals(EnumTicketStatus.Open))
                {
                    // Open projects saved before IP reservations were introduced can already contain planned addresses.
                    await TicketIpReservations.ReserveAsync(context, ticketId, original, final, difference.Select(d => d.Key));
                    await jiraTask(context); // маршрутизация или создание заявки (присваиваем OuterKey)
                    await Save(parameter, true, pendingNotifications);
                    return null;
                }
                if (ticket.Status.Equals(EnumTicketStatus.InWork))
                {
                    await Save(parameter, true, pendingNotifications);
                    await jiraTask(context); // назначить специалиста
                    return null;
                }
                if (ticket.Status.Equals(EnumTicketStatus.Completed))
                {
                    RequireResolvedRuleIps(final, access);
                    // Проверка внутренних FK и структуры.
                    engine.Validate(final);
                    var finalSchema = PassportSchemaFiles.SnapshotName(final, ticket.MainObjectKey);
                    if (finalSchema != null && finalSchema != PassportSchemaFiles.SnapshotName(original, ticket.MainObjectKey)
                        && !schemaFiles.Exists(ticket.MainObjectKey, finalSchema))
                        throw new ChangeValidationException("Файл схемы удалён. Загрузите изображение ещё раз.");
                    var unused = await TicketIpReservations.GetUnusedAsync(context, ticketId, original, final);
                    if (unused.Count != 0)
                    {
                        context.RemoveRange(unused);
                        // Release unique address values before applying replacements, inside the closing transaction.
                        await Save(parameter, true, released);
                    }
                    await ValidateTeamAssignmentsAsync(context, ticket.MainObjectKey,
                        difference.Where(change => change.Key.Type == ItSystemTeam.OBJECT_TYPE && change.Kind == EntityChangeKind.Added)
                            .Select(change => change.Current), HttpContext.RequestAborted);
                    await realDataApplier.ApplyAsync(context, original, final, ticketId);

                    await Save(parameter, true, pendingNotifications);
                    await ValidateAppliedRuleSystemsAsync(context, ticket.MainObjectKey, difference, HttpContext.RequestAborted);
                    context.AddRange(RuleTicketLink.FromChanges(ticketId, final, difference));
                    await context.SaveChangesAsync(HttpContext.RequestAborted);
                    await jiraTask(context); // закрыть заявку
                    return null;
                }
                if (ticket.Status.Equals(EnumTicketStatus.NotCompleted))
                {
                    // удалить временные IP
                    var ips = await context.Set<Ip>().Where(x => x.TicketId == ticketId).ToArrayAsync();
                    foreach (var ip in ips) context.Set<Ip>().Remove(ip);
                    await Save(parameter, true, pendingNotifications);
                    await jiraTask(context); // закрыть заявку, если была создана
                    return null;
                }
                throw new ChangeValidationException("Неизвестный статус заявки.");
            }, IsolationLevel.Serializable); // Serializable удерживает блокировки прочитанных реальных строк до завершения транзакции.
            if (rejection is not null) return rejection;
        }
        catch (SequenceConflictException ex)
        {
            return Conflict(new ChangeErrorDto("sequence_conflict", ex.Message, ex.ActualSequence));
        }
        catch (RealDataConflictException ex)
        {
            return Conflict(new ChangeErrorDto("real_data_conflict", ex.Message));
        }
        catch (ChangeValidationException ex)
        {
            return BadRequest(new ChangeErrorDto("invalid_final_state", ex.Message));
        }
        catch (Extensions.ValidationException ex)
        {
            return BadRequest(new ChangeErrorDto("invalid_final_state", string.Join(" ", ex.Errors.Select(error => error.Message))));
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict(new ChangeErrorDto("real_data_concurrency_conflict", "Реальные данные были изменены другим процессом."));
        }
        catch (DbUpdateException)
        {
            return Conflict(new ChangeErrorDto("database_constraint_conflict", "Не удалось применить изменения. Проверьте обязательные поля, уникальность и зависимости."));
        }
        if (ticket!.Status is EnumTicketStatus.Completed or EnumTicketStatus.NotCompleted)
            await schemaFiles.PruneAsync(ticket.MainObjectKey);
        await _hub.SendFrontHub(released, HttpContext);
        await _hub.SendFrontHub(pendingNotifications, HttpContext);
        await _hub.SendTicketHub(ticketId, ticket!.MainObjectKey, ticket.Status, HttpContext);
        return Ok(new StatusTicketResponse(ticketId, request.ExpectedSequence));
    }

    private static async Task ValidateAppliedRuleSystemsAsync(DataContext context, Guid systemId, IReadOnlyList<EntityDifference> changes, CancellationToken ct)
    {
        var rules = changes.Where(change => change.Kind != EntityChangeKind.Deleted).ToLookup(change => change.Key.Type, change => change.Key.Id);
        var localIps = context.Set<Ip>().Where(ip => ip.Vm != null && ip.Vm.ItSystemId == systemId ||
            ip.Cluster != null && ip.Cluster.ItSystemId == systemId).Select(ip => ip.Id);

        var accesses = rules[RuleUserNetAccess.OBJECT_TYPE].ToArray();
        if (accesses.Length > 0 && await context.Set<RuleUserNetAccess>().AnyAsync(rule => accesses.Contains(rule.Id) &&
            (rule.UserNet.ItSystemId != systemId || !localIps.Contains(rule.IpId)), ct))
            throw new RealDataConflictException("IP или группа пользовательского доступа больше не относится к текущей ИТ-системе.");

        var serverRules = rules[RuleServerNet.OBJECT_TYPE].ToArray();
        if (serverRules.Length > 0 && await context.Set<RuleServerNet>().AnyAsync(rule => serverRules.Contains(rule.Id) &&
            !localIps.Any(ip => ip == rule.SourceId || ip == rule.TargetId), ct))
            throw new RealDataConflictException("Ни источник, ни назначение сетевого взаимодействия больше не относятся к текущей ИТ-системе.");

        var externalRules = rules[RuleExternalNet.OBJECT_TYPE].ToArray();
        if (externalRules.Length > 0 && await context.Set<RuleExternalNet>().AnyAsync(rule => externalRules.Contains(rule.Id) && !localIps.Contains(rule.IpId), ct))
            throw new RealDataConflictException("Источник внешнего взаимодействия больше не относится к текущей ИТ-системе.");
    }

    private static async Task<List<StoredAction>> LoadHistoryAsync(DataContext context, Common.Models.Ticket.Ticket ticket, CancellationToken ct = default)
    {
        var rows = await context.Set<TicketAction>().AsNoTracking().Where(x => x.TicketId == ticket.Id && x.Sequence <= ticket.LastSequence).OrderBy(x => x.Sequence).Select(x => x.ActionJson).ToListAsync(ct);
        if ((long)rows.Count != ticket.LastSequence) throw new ChangeValidationException("История неполная.");
        return [.. rows.Select(DeserializeAction)];
    }

    private static EntityKey RequiredEntity(ChangeCommand command) => command.Entity ?? throw new ChangeValidationException("Не указан объект.");

    private static StoredAction DeserializeAction(string json) => JsonSerializer.Deserialize<StoredAction>(json, ChangeJson.Options) ?? throw new InvalidOperationException("Повреждённая запись истории.");

    private void RequireResolvedRuleIps(EditorState final, TicketReadAccess access)
    {
        foreach (var (rule, field, host) in DeferredRuleIp.Pending(final))
        {
            if (!access.CanRead(rule.Key.Type, field))
                throw new ChangeValidationException("В правиле с ограниченным доступом остался неназначенный IP.");
            var model = registry.Get(rule.Key.Type);
            var title = model.Properties[field].GetCustomAttribute<DisplayAttribute>()?.GetName() ?? field;
            var name = access.CanRead(host.Type, nameof(Vm.Name)) ? final.Entities[host].Properties[nameof(Vm.Name)].GetString() : null;
            var owner = string.IsNullOrEmpty(name) ? "" : $" для «{name}»";
            throw new ChangeValidationException($"{model.ClrType.GetCustomAttribute<DisplayAttribute>()?.GetName()} {rule.Key.Id}, поле «{title}». Укажите IP{owner}.");
        }
    }

    private async Task<Func<DataContext, Task>> NextStatus(Common.Models.Ticket.Ticket ticket, TicketType ticketType, IReadOnlyList<EntityDifference> differences, EditorState final, Guid userId, string? comment, EnumNextStatus nextStatus)
    {
        var date = DateTime.UtcNow;
        var lastStatus = ticket.Statuses.MaxBy(x => (x.DateTimeUtc, x.SequenceId))!;
        var lastRole = ticketType.Approvals.FirstOrDefault(x => x.RoleId == lastStatus.RoleId);
        lastStatus.Comment = comment;

        if (nextStatus == EnumNextStatus.Stay)
        {
            ticket.Statuses.Add(new TicketStatus { TicketId = ticket.Id, UserId = userId, RoleId = lastStatus.RoleId, Status = EnumTicketStatus.InWork, DateTimeUtc = date });
            ticket.Status = EnumTicketStatus.InWork;
            if (lastRole == null) throw new Exception($"В статусе {lastStatus.Status} роль не может быть пустой.");
            return async context => await AssignIssue(ticket, context, lastRole.GroupKey, userId, comment);
        }
        else if (nextStatus == EnumNextStatus.Next)
        {
            // approved из open - назначить специалиста
            if (lastStatus.Status == EnumTicketStatus.Open)
            {
                ticket.Statuses.Add(new TicketStatus { TicketId = ticket.Id, UserId = userId, RoleId = lastStatus.RoleId, Status = EnumTicketStatus.InWork, DateTimeUtc = date });
                ticket.Status = EnumTicketStatus.InWork;
                if (lastRole == null) throw new Exception($"В статусе {lastStatus.Status} роль не может быть пустой.");
                return async context => await AssignIssue(ticket, context, lastRole.GroupKey, userId, comment);
            }

            // Найти следующую роль по TicketWriteCoordination | TicketAddCoordination | TicketRemoveCoordination
            Dictionary<string, EnumLevelAccess> accesses = [];
            void Include(AccessAttribute grant, EnumLevelAccess flags) =>
                accesses[grant.Access] = accesses.GetValueOrDefault(grant.Access) | (flags & grant.Levels);
            foreach (var entity in differences)
            {
                var model = registry.Get(entity.Key.Type);
                var access = model.ClrType.GetCustomAttribute<AccessAttribute>();
                if (access is null) throw new ChangeValidationException($"Не определены права для {entity.Key.Type}.");
                var level = entity.Kind switch
                {
                    EntityChangeKind.Added => EnumLevelAccess.TicketWriteCoordination | EnumLevelAccess.TicketAddCoordination,
                    EntityChangeKind.Deleted => EnumLevelAccess.TicketRemoveCoordination,
                    _ => EnumLevelAccess.TicketWriteCoordination
                };
                Include(access, level);
                foreach (var field in entity.Properties)
                {
                    var fieldAccess = model.Properties[field.Property].GetCustomAttribute<AccessAttribute>();
                    if (fieldAccess != null)
                        Include(fieldAccess, level);
                }
            }
            // Выделение адреса требует той же роли, что и добавление IP с известным адресом.
            foreach (var (rule, field, host) in DeferredRuleIp.Pending(final))
            {
                var ip = registry.Get(Ip.OBJECT_TYPE);
                Include(ip.ClrType.GetCustomAttribute<AccessAttribute>()!, EnumLevelAccess.TicketAddCoordination | EnumLevelAccess.TicketWriteCoordination);
                Include(ip.Properties[nameof(Ip.Address)].GetCustomAttribute<AccessAttribute>()!, EnumLevelAccess.TicketWriteCoordination);
                Include(ip.Properties[nameof(Ip.TypeId)].GetCustomAttribute<AccessAttribute>()!, EnumLevelAccess.TicketWriteCoordination);
                Include(ip.Properties[DeferredRuleIp.OwnerField(host)].GetCustomAttribute<AccessAttribute>()!, EnumLevelAccess.TicketWriteCoordination);
                Include(registry.Get(rule.Key.Type).Properties[field].GetCustomAttribute<AccessAttribute>()!, EnumLevelAccess.TicketWriteCoordination);
            }
            var role = ticketType.Approvals.Where(x => (lastRole == null || x.Order > lastRole.Order) && (x.Always || x.Role.Accesses.Any(ra => accesses.Any(a => a.Key.StartsWith(ra.Access) && IsCoordination(ra.Level, a.Value))))).OrderBy(x => x.Order).FirstOrDefault();
            if (role != null)
            {
                ticket.Statuses.Add(new TicketStatus { TicketId = ticket.Id, RoleId = role.RoleId, Status = EnumTicketStatus.Open, DateTimeUtc = date });
                ticket.Status = EnumTicketStatus.Open;
                // approved из project - create issue и поиск первой группы и маршрутизация
                if (lastStatus.Status == EnumTicketStatus.Project && !string.IsNullOrWhiteSpace(_token))
                    return async context => ticket.OuterKey = await CreateIssue(ticket, context);
                // approved из inWork - поиск следующей группы и маршрутизация
                if (lastStatus.Status == EnumTicketStatus.InWork) return async context => await UpdateIssue(ticket, context, role.GroupKey, userId, comment);
            }
            else
            {
                // approved из inWork и группы закончились - закрыть ticket и issue
                ticket.Statuses.Add(new TicketStatus { TicketId = ticket.Id, UserId = userId, Status = EnumTicketStatus.Completed, DateTimeUtc = date });
                ticket.Status = EnumTicketStatus.Completed;
                if (lastStatus.Status == EnumTicketStatus.Project) return context => Task.CompletedTask;
                if (lastRole == null) throw new Exception($"В статусе {lastStatus.Status} роль не может быть пустой.");
                return async context => await CloseIssue(ticket, context, lastRole.GroupKey, userId, comment);
            }
        }
        else if (nextStatus == EnumNextStatus.Stop)
        {
            // not approved из project - просто закрыть ticket
            if (lastStatus.Status == EnumTicketStatus.Project)
            {
                ticket.Statuses.Add(new TicketStatus { TicketId = ticket.Id, UserId = userId, Status = EnumTicketStatus.NotCompleted, DateTimeUtc = date });
                ticket.Status = EnumTicketStatus.NotCompleted;
                return context => Task.CompletedTask;
            }

            // not approved из inWork - закрыть ticket и issue
            if (lastStatus.Status == EnumTicketStatus.Open || lastStatus.Status == EnumTicketStatus.InWork)
            {
                ticket.Statuses.Add(new TicketStatus { TicketId = ticket.Id, UserId = userId, Status = EnumTicketStatus.NotCompleted, DateTimeUtc = date });
                ticket.Status = EnumTicketStatus.NotCompleted;
                if (lastRole == null) throw new Exception($"В статусе {lastStatus.Status} роль не может быть пустой.");
                return async context => await CloseIssue(ticket, context, lastRole.GroupKey, userId, comment);
            }
        }

        return context => Task.CompletedTask;
    }
    private static bool IsCoordination(EnumLevelAccess levelFromRole, EnumLevelAccess levelFromTicket)
    => (levelFromRole.HasFlag(EnumLevelAccess.TicketWriteCoordination) && levelFromTicket.HasFlag(EnumLevelAccess.TicketWriteCoordination))
    || (levelFromRole.HasFlag(EnumLevelAccess.TicketAddCoordination) && levelFromTicket.HasFlag(EnumLevelAccess.TicketAddCoordination))
    || (levelFromRole.HasFlag(EnumLevelAccess.TicketRemoveCoordination) && levelFromTicket.HasFlag(EnumLevelAccess.TicketRemoveCoordination));



    private async Task<string> CreateIssue(Common.Models.Ticket.Ticket ticket, DataContext context)
    {
        var serviceDeskId = await defaultService.GetValue("ISSUE_SERVICE_DESK_ID");
        var requestTypeId = await defaultService.GetValue("ISSUE_REQUEST_TYPE_ID");
        var service = await defaultService.GetValue("ISSUE_SERVICE");
        var turn = await defaultService.GetValue("ISSUE_TURN");
        var login = await context.Set<User>().Where(x => x.Id.Equals(ticket.UserId)).Select(x => x.Login).FirstAsync();
        var url = string.Format("{0}/{1}?ticket={2}&tab=1", _ticketUrl, ticket.MainObjectKey, ticket.Id);
        using var jira = new JiraService(clientFactory, _url, _token);
        var issue = await jira.CreateIssue(login, url, serviceDeskId, requestTypeId, service, turn);
        var comment = ticket.Statuses.Count > 1 ? ticket.Statuses.OrderByDescending(x => x.Id).Skip(1).First().Comment : ticket.Statuses.OrderBy(x => x.Id).First().Comment;
        if (!string.IsNullOrWhiteSpace(comment)) await jira.AddComment(issue, string.Format("[~{0}]: {1}", login, comment));
        return issue;
    }

    private async Task UpdateIssue(Common.Models.Ticket.Ticket ticket, DataContext context, string groupKey, Guid userId, string? comment)
    {
        if (!string.IsNullOrWhiteSpace(_token) && ticket.OuterKey != null)
        {
            using var jira = new JiraService(clientFactory, _url, _token);
            // заявка не должна быть закрыта, иначе переоткрыть
            var status = await jira.GetStatusIssue(ticket.OuterKey);
            if (status.Id == await defaultService.GetValue("ISSUE_CLOSE_STATUS")) await jira.ReOpenIssue(ticket.OuterKey, await defaultService.GetValue("ISSUE_REOPEN_TRANSITION"));
            // назначить группу
            var login = await context.Set<User>().Where(x => x.Id.Equals(userId)).Select(x => x.Login).FirstAsync();
            await jira.AssignIssue(ticket.OuterKey, groupKey, null, string.IsNullOrWhiteSpace(comment) ? null : string.Format("[~{0}]: {1}", login, comment));
        }
    }
    private async Task AssignIssue(Common.Models.Ticket.Ticket ticket, DataContext context, string groupKey, Guid userId, string? comment)
    {
        if (!string.IsNullOrWhiteSpace(_token) && ticket.OuterKey != null)
        {
            using var jira = new JiraService(clientFactory, _url, _token);
            // заявка не должна быть закрыта, иначе переоткрыть
            var status = await jira.GetStatusIssue(ticket.OuterKey);
            if (status.Id == await defaultService.GetValue("ISSUE_CLOSE_STATUS")) await jira.ReOpenIssue(ticket.OuterKey, await defaultService.GetValue("ISSUE_REOPEN_TRANSITION"));
            // назначить группу
            var login = await context.Set<User>().Where(x => x.Id.Equals(userId)).Select(x => x.Login).FirstAsync();
            await jira.AssignIssue(ticket.OuterKey, groupKey, login, string.IsNullOrWhiteSpace(comment) ? null : string.Format("[~{0}]: {1}", login, comment));
        }
    }

    private async Task CloseIssue(Common.Models.Ticket.Ticket ticket, DataContext context, string groupKey, Guid userId, string? comment)
    {
        if (!string.IsNullOrWhiteSpace(_token) && ticket.OuterKey != null)
        {
            var closeStatus = await defaultService.GetValue("ISSUE_CLOSE_STATUS");
            using var jira = new JiraService(clientFactory, _url, _token);
            // заявка не должна быть закрыта, иначе переоткрыть
            var status = await jira.GetStatusIssue(ticket.OuterKey);
            if (status.Id == closeStatus) await jira.ReOpenIssue(ticket.OuterKey, await defaultService.GetValue("ISSUE_REOPEN_TRANSITION"));
            // назначить группу и исполнителя
            var login = await context.Set<User>().Where(x => x.Id.Equals(userId)).Select(x => x.Login).FirstAsync();
            await jira.AssignIssue(ticket.OuterKey, groupKey, login, null);
            // закрыть
            var closeTransition = (await jira.GetTransitionsIssue(ticket.OuterKey)).FirstOrDefault(x => x.To.Id == closeStatus)?.Id;
            if (string.IsNullOrWhiteSpace(closeTransition)) throw new Exception("Не удалось найти переход для закрытия заявки в JIRA.");
            await jira.CloseIssue(ticket.OuterKey, string.IsNullOrWhiteSpace(comment) ? null : string.Format("[~{0}]: {1}", login, comment), closeTransition);
        }
    }
}
