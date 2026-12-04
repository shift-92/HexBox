using Back.Models.Meta;
using EntityFramework.Exceptions.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.JsonPatch.SystemTextJson;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using System.ComponentModel.DataAnnotations;
using System.Linq.Dynamic.Core;
using System.Linq.Dynamic.Core.Exceptions;
using System.Linq.Expressions;
using System.Reflection;
using System.Text.RegularExpressions;

namespace Back.Controllers;

[ApiController]
[Authorize]
public partial class CmdbControllerBase<T>(IDbContextFactory<DataContext> dataContextFactory, ConnectionHub hub) : ControllerBase, IController<T> where T : class, IModel, new()
{
    [Authorize(Roles = DefaultService.ACCESS_ALL, AuthenticationSchemes = Configure.AUTHENTICATE_SCHEME_ALL)]
    [HttpGet, Route("meta")]
    [ProducesResponseType<MetaObject>(StatusCodes.Status200OK)]
    public virtual IActionResult Meta()
    {
        using var context = dataContextFactory.CreateDbContext();
        var item = new T();
        return Ok(context.GetMetaData<T>(item.GetObjectType(), HttpContext));
    }

    [Authorize(Roles = DefaultService.ACCESS_ALL, AuthenticationSchemes = Configure.AUTHENTICATE_SCHEME_ALL)]
    [HttpGet, Route("")]
    public virtual async Task<ActionResult<Result<T>>> Get([ModelBinder(typeof(ParametersModelBuilder))] QueryParameters query, CancellationToken ct = default)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);
        if (string.IsNullOrWhiteSpace(query.Select)) return BadRequest(new { message = "Параметр 'select' является обязательным." });
        var isAdmin = IsAdmin();
        var permissions = HttpContext.User.FindAll(Configure.ROLE_FIELD_TYPE).ToDictionary(x => x.Value, x => (EnumLevelAccess)int.Parse(x.ValueType));
        var level = query.History.HasValue ? EnumLevelAccess.History : EnumLevelAccess.Read;
        var size = query.Size.GetValueOrDefault(100);
        if (size < -1) return BadRequest(new { message = "Допустимый размер — от 0 до 5000 или -1 для полной выгрузки." });
        if (size == -1 && !isAdmin) return BadRequest(new { message = "Размер -1 доступен только для полной выгрузки администратором." });
        if (query.Page < 0 || (long)query.Page.GetValueOrDefault() * size > int.MaxValue)
            return BadRequest(new { message = "Номер страницы вне допустимого диапазона." });
        if (query.Cursor != null && (query.Page.HasValue || size <= 0))
            return BadRequest(new { message = "Для запроса с курсором укажите положительный размер и опустите номер страницы." });
        using var context = dataContextFactory.CreateDbContext();
        if (query.History.HasValue && context.Model.FindEntityType(typeof(T))?.IsTemporal() == false) return BadRequest(new { message = "Не поддерживается работа с историческими данными." });
        IQueryable<T> queryable = query.History.HasValue ? context.Set<T>().TemporalAsOf(query.History.Value) : context.Set<T>();
        // Фильтр
        try
        {
            if (!string.IsNullOrEmpty(query.Where)) queryable = queryable.Where(query.Where, query.WhereValues ?? []);
            if (query.SelectedValues is { } filters) queryable = (IQueryable<T>)FilterSelectedValues(queryable, filters);
        }
        catch (System.Text.Json.JsonException)
        {
            return BadRequest(new { message = "Значение фильтра не соответствует типу поля." });
        }
        catch (ParseException ex)
        {
            return BadRequest(GetErrorParseMessage(ex, nameof(QueryParameters.Where)));
        }
        // Сортировка
        IOrderedQueryable<T>? requestedOrder = null;
        var hasSequenceOrder = false;
        try
        {
            if (!string.IsNullOrWhiteSpace(query.Order))
            {
                requestedOrder = queryable.OrderBy(query.Order);
                foreach (var (key, _) in GetOrderKeys(requestedOrder))
                {
                    if (TerminalMemberVisitor.Collect(key).Any(member => member.Property?.Name == nameof(IModel.Id)))
                        return BadRequest(new { message = "Сортировка по Id запрещена. Используйте SequenceId." });
                    if (key.Body is MemberExpression { Member.Name: nameof(ISequence.SequenceId) } member && member.Expression == key.Parameters[0])
                        hasSequenceOrder = true;
                }
                queryable = requestedOrder;
            }
        }
        catch (ParseException ex)
        {
            return BadRequest(GetErrorParseMessage(ex, nameof(QueryParameters.Order)));
        }
        // Выборка
        IQueryable finalQueryable;
        try
        {
            finalQueryable = queryable.Select(query.Select);
        }
        catch (ParseException ex)
        {
            return BadRequest(GetErrorParseMessage(ex, nameof(QueryParameters.Select)));
        }
        // Валидация
        if (TicketPayloadProjection.ReadsPayload(finalQueryable.Expression)) return Forbid();
        if (!isAdmin)
        {
            try
            {
                finalQueryable = finalQueryable.SecurityValidation(level, permissions);
            }
            catch (AccessDeniedException ex)
            {
                return StatusCode(StatusCodes.Status403Forbidden, new { ex.Message, ex.Errors });
            }
            catch (Exception ex)
            {
                return BadRequest(new { ex.Message });
            }
        }
        if (query.GroupValues) return await ReadFilterValues(finalQueryable, query, size, ct);
        // Служебный порядок добавляем после проверки полей, запрошенных клиентом.
        var ordered = requestedOrder is null ? queryable.OrderBy(nameof(ISequence.SequenceId))
            : hasSequenceOrder ? requestedOrder : requestedOrder.ThenBy(nameof(ISequence.SequenceId));
        return await ReadPage(ordered, finalQueryable, query, size, ct);
    }

    private static IEnumerable<(LambdaExpression Key, bool Descending)> GetOrderKeys(IOrderedQueryable<T> ordered)
    {
        var expression = ordered.Expression;
        while (expression is MethodCallExpression call && call.Method.DeclaringType == typeof(Queryable) &&
            call.Method.Name is nameof(Queryable.OrderBy) or nameof(Queryable.OrderByDescending) or nameof(Queryable.ThenBy) or nameof(Queryable.ThenByDescending))
        {
            yield return ((LambdaExpression)((UnaryExpression)call.Arguments[1]).Operand,
                call.Method.Name is nameof(Queryable.OrderByDescending) or nameof(Queryable.ThenByDescending));
            expression = call.Arguments[0];
        }
    }

    [ApiExplorerSettings(IgnoreApi = true)]
    [Authorize(Roles = DefaultService.ACCESS, AuthenticationSchemes = Configure.AUTHENTICATE_SCHEME_SERVICE)]
    [HttpPost, Route("[action]")]
    public virtual async Task<IActionResult> Add([FromBody] T item)
    {
        var parameter = new Parameter { HttpContext = HttpContext };
        return await Add(item, parameter);
    }

    [NonAction]
    public async Task<IActionResult> Add([FromBody] T item, Parameter parameter)
    {
        using var context = dataContextFactory.CreateDbContext();
        parameter.Context ??= context;
        parameter.Context.Add(item);
        return await SaveResult(parameter) ?? Ok(item.Id);
    }

    [ApiExplorerSettings(IgnoreApi = true)]
    [Authorize(Roles = DefaultService.ACCESS, AuthenticationSchemes = Configure.AUTHENTICATE_SCHEME_SERVICE)]
    [HttpPut, Route("[action]")]
    public virtual async Task<IActionResult> Update([FromBody] T item)
    {
        var parameter = new Parameter { HttpContext = HttpContext };
        return await Update(item, parameter);
    }

    [NonAction]
    public async Task<IActionResult> Update([FromBody] T item, Parameter parameter)
    {
        using var context = dataContextFactory.CreateDbContext();
        parameter.Context ??= context;
        var entity = await parameter.Context.Set<T>().FindAsync(item.Id);
        if (entity == null) return BadRequest();
        SetModelValues(parameter.Context.Entry(entity), item);
        return await SaveResult(parameter) ?? Ok(entity.Id);
    }

    [ApiExplorerSettings(IgnoreApi = true)]
    [Authorize(Roles = DefaultService.ACCESS, AuthenticationSchemes = Configure.AUTHENTICATE_SCHEME_SERVICE)]
    [HttpPost, Route("[action]")]
    public virtual async Task<IActionResult> AddOrUpdate([FromBody] T item)
    {
        var parameter = new Parameter { HttpContext = HttpContext };
        return await AddOrUpdate(item, parameter);
    }

    [NonAction]
    public async Task<IActionResult> AddOrUpdate([FromBody] T item, Parameter parameter)
    {
        using var context = dataContextFactory.CreateDbContext();
        parameter.Context ??= context;
        var entity = await parameter.Context.Set<T>().FindAsync(item.Id);
        if (entity == null) parameter.Context.Add(item);
        else SetModelValues(parameter.Context.Entry(entity), item);
        return await SaveResult(parameter) ?? Ok(item.Id);
    }

    protected static void SetModelValues(EntityEntry<T> entry, T source)
    {
        if (entry.Entity is not IAuditable audit)
        {
            entry.CurrentValues.SetValues(source);
            return;
        }

        var values = entry.CurrentValues.Clone();
        values.SetValues(source);
        values[nameof(IAuditable.PeriodStart)] = audit.PeriodStart;
        values[nameof(IAuditable.PeriodEnd)] = audit.PeriodEnd;
        entry.CurrentValues.SetValues(values);
    }

    [ApiExplorerSettings(IgnoreApi = true)]
    [Authorize(Roles = DefaultService.ACCESS, AuthenticationSchemes = Configure.AUTHENTICATE_SCHEME_SERVICE)]
    [HttpDelete, Route("[action]/{id}")]
    public virtual async Task<IActionResult> Delete(Guid id)
    {
        var parameter = new Parameter { HttpContext = HttpContext };
        return await Delete(id, parameter);
    }

    [NonAction]
    public async Task<IActionResult> Delete(Guid id, Parameter parameter)
    {
        using var context = dataContextFactory.CreateDbContext();
        parameter.Context ??= context;
        var item = await parameter.Context.Set<T>().SingleOrDefaultAsync(x => x.Id == id);
        if (item != null) parameter.Context.Remove(item);
        return await SaveResult(parameter) ?? Ok(id);
    }

    [Authorize(Roles = DefaultService.ACCESS_ALL, AuthenticationSchemes = Configure.AUTHENTICATE_SCHEME_ALL)]
    [HttpPost, Route("[action]/{id?}")]
    public virtual async Task<IActionResult> Action(Guid? id, [FromBody] JsonPatchDocument<T> document)
    {
        var parameter = new Parameter { HttpContext = HttpContext };
        return await Action(id, document, parameter);
    }

    [NonAction]
    public async Task<IActionResult> Action(Guid? id, JsonPatchDocument<T> document, Parameter parameter)
    {
        if (Request.Headers.TryGetValue("cmdb-action-id", out var command))
        {
            if (!Guid.TryParse(command, out var actionId) || actionId == Guid.Empty || !id.HasValue || id == Guid.Empty || id == DefaultGuid.ND)
                return BadRequest("Некорректный идентификатор команды или объекта.");
            return await ApplyCatalogCommand([new() { Id = id, Document = document }], parameter, actionId, false, HttpContext.RequestAborted);
        }
        if (document == null) throw new Exception("Документ патча пустой.");
        using var context = dataContextFactory.CreateDbContext();
        parameter.Context ??= context;

        // удаление основного объекта
        var rootRemove = document.Operations.FirstOrDefault(o => string.Equals(o.op, "remove", StringComparison.OrdinalIgnoreCase) && (string.IsNullOrEmpty(o.path) || o.path == "/"));
        if (rootRemove != null)
        {
            if (id == null || id.Equals(default(Guid))) return BadRequest("Нельзя удалить объект без указания его Id.");
            var entityToDelete = await parameter.Context.Set<T>().FirstOrDefaultAsync(x => x.Id.Equals(id));
            if (entityToDelete != null)
            {
                parameter.Context.Set<T>().Remove(entityToDelete);
                return await SaveResult(parameter) ?? Ok(id);
            }
            return Ok(id);
        }

        // добавление и обновление
        T? entity;
        var isNeqEntity = false;
        if (id == null || id.Equals(default(Guid)))
        {
            isNeqEntity = true;
            entity = new T();
        }
        else
        {
            var includes = document.GetIncludes();
            IQueryable<T> query = parameter.Context.Set<T>();
            foreach (var include in includes) query = query.Include(include);
            entity = await query.FirstOrDefaultAsync(x => x.Id.Equals(id));
            if (entity == null)
            {
                isNeqEntity = true;
                entity = new T() { Id = id.Value };
            }
        }
        Translate(entity, document);
        document.ApplyTo(entity, error => ModelState.AddModelError(error.AffectedObject?.ToString() ?? string.Empty, error.ErrorMessage));
        if (!ModelState.IsValid) return BadRequest(ModelState);
        if (isNeqEntity) parameter.Context.Set<T>().Add(entity);
        return await SaveResult(parameter) ?? Ok(entity.Id);
    }

    [Authorize(Roles = DefaultService.ACCESS_ALL, AuthenticationSchemes = Configure.AUTHENTICATE_SCHEME_ALL)]
    [HttpPost, Route("[action]")]
    public virtual async Task<IActionResult> BulkAction([FromBody] List<BulkPatchItem> items)
    {
        if (!ModelState.IsValid) return BadRequest(ModelState);
        var parameter = new Parameter { HttpContext = HttpContext };
        return await BulkAction(items, parameter);
    }

    [NonAction]
    public async Task<IActionResult> BulkAction(List<BulkPatchItem> items, Parameter parameter)
    {
        if (Request.Headers.TryGetValue("cmdb-action-id", out var command))
        {
            if (!Guid.TryParse(command, out var actionId) || actionId == Guid.Empty) return BadRequest("Некорректный идентификатор команды.");
            return await ApplyCatalogCommand(items, parameter, actionId, true, HttpContext.RequestAborted);
        }
        if (items == null || items.Count == 0) throw new Exception("Документ патча пустой.");
        using var context = dataContextFactory.CreateDbContext();
        parameter.Context ??= context;

        foreach (var item in items)
        {
            // удаление основного объекта
            var rootRemove = item.Document.Operations.FirstOrDefault(o => string.Equals(o.op, "remove", StringComparison.OrdinalIgnoreCase) && (string.IsNullOrEmpty(o.path) || o.path == "/"));
            if (rootRemove != null)
            {
                if (item.Id == null || item.Id.Equals(default(Guid))) return BadRequest("Нельзя удалить объект без указания его Id.");
                var entityToDelete = await parameter.Context.Set<T>().FirstOrDefaultAsync(x => x.Id.Equals(item.Id));
                if (entityToDelete != null) parameter.Context.Set<T>().Remove(entityToDelete);
                continue;
            }

            T? entity;
            var isNeqEntity = false;
            if (item.Id == null || item.Id.Equals(default(Guid)))
            {
                isNeqEntity = true;
                entity = new T();
            }
            else
            {
                var includes = item.Document.GetIncludes();
                IQueryable<T> query = parameter.Context.Set<T>();
                foreach (var include in includes) query = query.Include(include);
                entity = await query.FirstOrDefaultAsync(x => x.Id.Equals(item.Id));
                if (entity == null)
                {
                    isNeqEntity = true;
                    entity = new T() { Id = item.Id.Value };
                }
            }
            Translate(entity, item.Document);
            item.Document.ApplyTo(entity, error => ModelState.AddModelError(error.AffectedObject?.ToString() ?? string.Empty, error.ErrorMessage));
            if (!ModelState.IsValid) return BadRequest(ModelState);
            if (isNeqEntity) parameter.Context.Set<T>().Add(entity);
        }
        return await SaveResult(parameter) ?? Ok();
    }

    [NonAction]
    public async Task<IActionResult?> SaveResult(Parameter parameter, List<HubOperation>? pendingNotifications = null)
    {
        try
        {
            await Save(parameter, pendingNotifications: pendingNotifications);
            return null;
        }
        // валидация
        catch (Extensions.ValidationException ex)
        {
            return BadRequest(new
            {
                ex.Message,
                ex.Errors
            });
        }
        // доступы
        catch (AccessDeniedException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new
            {
                ex.Message,
                ex.Errors
            });
        }
        // уникальный индекс
        catch (UniqueConstraintException ex)
        {
            return BadRequest(new
            {
                message = "Нарушение уникальности данных.",
                errors = ex.ConstraintProperties.Select(x => new ValidationError
                {
                    Field = x,
                    Message = "Уже есть с таким значением."
                })
            });
        }
        catch (DbUpdateConcurrencyException ex) when (ex.Entries.Any(e => e.Entity is VmAlias))
        {
            return Conflict("Родитель алиаса изменился. Обновите данные и повторите операцию.");
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException sql &&
            sql.Errors.Cast<SqlError>().Any(error => error.Number == 51001 ||
                error.Number == 547 && error.Message.Contains("CK_dependencies_different_systems", StringComparison.Ordinal)))
        {
            return BadRequest(new
            {
                message = "Эта зависимость создаёт цикл.",
                errors = new[] { new ValidationError { Field = nameof(ItSystemDependency.ChildId), Message = "ИТ-система не может зависеть от самой себя напрямую или через другие системы." } }
            });
        }
        // необработанные ошибки базы
        catch (DbUpdateException ex) when (ex.InnerException is SqlException sqlEx)
        {
            return BadRequest(new
            {
                message = "Ошибка при изменении в базе данных.",
            });
        }
    }

    [NonAction]
    public bool IsUserScheme() => Configure.AUTHENTICATE_SCHEME_USER.Equals(HttpContext.User.FindFirst(claim => claim.Type == Configure.AUTHENTICATE_SCHEME)?.Value);

    [NonAction]
    public bool IsAdmin() => HttpContext.User.HasClaim(x => x.Type.Equals(Configure.ROLE_TYPE) && x.Value.Equals(DefaultService.ADMINISTRATOR));

    [NonAction]
    public (string Access, EnumLevelAccess Level)[] GetAccesses() => [.. HttpContext.User.FindAll(Configure.ROLE_FIELD_TYPE).Select(x => (x.Value, (EnumLevelAccess)int.Parse(x.ValueType)))];

    //[NonAction]
    //public async Task SaveAndSendEvent(Parameter parameter, bool system = false)
    //{
    //    var hubs = await Save(parameter, system);

    //}

    [NonAction]
    public async Task Save(Parameter parameter, bool system = false, List<HubOperation>? pendingNotifications = null)
    {
        var trackedEntries = parameter.Context.ChangeTracker.Entries().ToList();

        // валидация
        List<ValidationError> validationErrors = [];
        foreach (var entry in trackedEntries)
        {
            if (entry.State == EntityState.Added || entry.State == EntityState.Modified)
            {
                var entity = entry.Entity;
                var validationContext = new ValidationContext(entity);
                List<ValidationResult> validationResults = [];
                if (!Validator.TryValidateObject(entity, validationContext, validationResults, true))
                {
                    var type = entity.GetType();
                    var typeName = Data.DataNameTypes.TryGetValue(type, out var v) ? v : type.Name;
                    foreach (var validationResult in validationResults)
                    {
                        validationErrors.Add(new ValidationError { Field = $"{typeName}.{validationResult.MemberNames.FirstOrDefault()}", Message = validationResult.ErrorMessage ?? "Неизвестная ошибка валидации." });
                    }
                }
            }
        }
        if (validationErrors.Count > 0) throw new Extensions.ValidationException(validationErrors);

        var requiredOwnership = new HashSet<Guid>();
        // проверка доступов
        if (!system)
        {
            var permissions = HttpContext.User.FindAll(Configure.ROLE_FIELD_TYPE).GroupBy(c => c.Value)
                .ToDictionary(g => g.Key, g => g.Aggregate(EnumLevelAccess.None, (level, c) => level | (EnumLevelAccess)int.Parse(c.ValueType)));
            List<ValidationError> accessErrors = [];
            List<Role>? ownerRoles = null;
            bool RequireOwner(Guid teamId)
            {
                if (!User.HasClaim(Configure.AUTHENTICATE_SCHEME, Configure.AUTHENTICATE_SCHEME_USER)) return false;
                requiredOwnership.Add(teamId);
                return true;
            }
            foreach (var entry in trackedEntries)
            {
                // Прямой пользовательский PATCH, в том числе через навигацию Team.Owners.
                if (entry.Entity is TeamOwner && entry.State is EntityState.Added or EntityState.Deleted &&
                    User.HasClaim(Configure.AUTHENTICATE_SCHEME, Configure.AUTHENTICATE_SCHEME_USER))
                {
                    ownerRoles ??= await UserRoleAccess.Roles(parameter.Context, HttpContext.GetUserId())
                        .Include(role => role.Accesses).AsNoTracking().ToListAsync();
                    var adding = entry.State == EntityState.Added;
                    var level = adding ? EnumLevelAccess.Add : EnumLevelAccess.Remove;
                    if (!UserRoleAccess.Allows(typeof(TeamOwner), ownerRoles, level) || !CanReadCatalogType(typeof(TeamOwner), ownerRoles) ||
                        adding && (!CanReadCatalogType(typeof(Team), ownerRoles) || !CanReadCatalogType(typeof(User), ownerRoles) ||
                            new[] { nameof(TeamOwner.TeamId), nameof(TeamOwner.UserId) }.Any(name =>
                                !UserRoleAccess.Allows(typeof(TeamOwner).GetProperty(name)!, ownerRoles, EnumLevelAccess.Read) ||
                                !UserRoleAccess.Allows(typeof(TeamOwner).GetProperty(name)!, ownerRoles, EnumLevelAccess.Add))))
                        accessErrors.Add(new ValidationError { Field = TeamOwner.OBJECT_NAME, Message = $"Нет доступа {level}" });
                    continue;
                }
                var entityType = entry.Entity.GetType();
                var entityAccessAttribute = entityType.GetCustomAttribute<AccessAttribute>();
                var entityAccess = entityAccessAttribute?.Access;
                if (entry.State == EntityState.Added)
                {
                    if (string.IsNullOrEmpty(entityAccess) || entityAccessAttribute == null || !entityAccessAttribute.Levels.HasFlag(EnumLevelAccess.Add)) accessErrors.Add(new ValidationError { Field = entityType.Name, Message = $"Нет доступа {EnumLevelAccess.Add}" });
                    if (!IsAdmin() && (string.IsNullOrEmpty(entityAccess) || !HasPermission(entityAccess, EnumLevelAccess.Add, permissions)) &&
                        !(entry.Entity is TeamUser { Groups: null } member && RequireOwner(member.TeamId)))
                        accessErrors.Add(new ValidationError { Field = entityType.Name, Message = $"Нет доступа {EnumLevelAccess.Add}" });
                }
                if (entry.State == EntityState.Deleted)
                {
                    if (string.IsNullOrEmpty(entityAccess) || entityAccessAttribute == null || !entityAccessAttribute.Levels.HasFlag(EnumLevelAccess.Remove)) accessErrors.Add(new ValidationError { Field = entityType.Name, Message = $"Нет доступа {EnumLevelAccess.Remove}" });
                    if (!IsAdmin() && (string.IsNullOrEmpty(entityAccess) || !HasPermission(entityAccess, EnumLevelAccess.Remove, permissions)) &&
                        !(entry.Entity is TeamUser && RequireOwner((Guid)entry.Property(nameof(TeamUser.TeamId)).OriginalValue!)))
                        accessErrors.Add(new ValidationError { Field = entityType.Name, Message = $"Нет доступа {EnumLevelAccess.Remove}" });
                }
                if (entry.State == EntityState.Modified)
                {
                    foreach (var property in entry.Properties.Where(p => p.IsModified))
                    {
                        var propertyInfo = entityType.GetProperty(property.Metadata.Name);
                        var propertyAccessAttribute = propertyInfo?.GetCustomAttribute<AccessAttribute>();
                        var finalPropertyPath = propertyAccessAttribute?.Access ?? entityAccess;
                        if (propertyAccessAttribute != null && !propertyAccessAttribute.Levels.HasFlag(EnumLevelAccess.Write)) accessErrors.Add(new ValidationError { Field = property.Metadata.Name, Message = $"Нет доступа {EnumLevelAccess.Write}" });
                        if (string.IsNullOrEmpty(finalPropertyPath)) continue;
                        if (!IsAdmin() && !HasPermission(finalPropertyPath, EnumLevelAccess.Write, permissions) &&
                            !(entry.Entity is Team team && property.Metadata.Name == nameof(Team.GroupId) && RequireOwner(team.Id))) accessErrors.Add(new ValidationError { Field = property.Metadata.Name, Message = $"Нет доступа {EnumLevelAccess.Write}" });
                    }
                }
            }
            if (accessErrors.Count > 0) throw new AccessDeniedException(accessErrors);
        }

        async Task ValidateOwnership()
        {
            var userId = HttpContext.GetUserId();
            if (await parameter.Context.Set<TeamOwner>().CountAsync(owner => owner.UserId == userId && requiredOwnership.Contains(owner.TeamId)) != requiredOwnership.Count)
                throw new AccessDeniedException([new ValidationError { Field = nameof(Team.Owners), Message = "Нет доступа к управлению командой." }]);
        }
        // Проверяем до обращения к AD и повторно в транзакции записи, если назначение отозвали.
        if (requiredOwnership.Count > 0) await ValidateOwnership();

        // Для прямого удаления проверяем связи в одной транзакции с записью, до обработчиков удаления.
        var liveDeletes = trackedEntries.Where(entry => !system && entry.State == EntityState.Deleted).ToArray();
        // Запоминаем только ручные изменения до того, как обработчик Team обновит состав из AD.
        var manualTeamIds = trackedEntries.Where(e => !system && e.Entity is TeamUser &&
                e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
            .SelectMany(e => new[] { (Guid)e.Property(nameof(TeamUser.TeamId)).OriginalValue!, ((TeamUser)e.Entity).TeamId })
            .Distinct().ToArray();
        foreach (var entry in trackedEntries)
            if (entry.Entity is IModel model && entry.State != EntityState.Unchanged && (system || entry.State != EntityState.Deleted))
                await BeforeOrAfterConfig.InvokeBeforeSave(model, entry.State, parameter);

        // Сбор для шины и after
        List<(EntityEntry Entry, HubOperation Operation)> operations = [];
        List<(IModel Model, EntityState State)> afterModels = [];
        var membershipChanges = parameter.Context.ChangeTracker.Entries().Where(VmClusterMembership.AffectsMembership).ToArray();
        async Task Persist()
        {
            if (requiredOwnership.Count > 0) await ValidateOwnership();
            if (manualTeamIds.Length > 0 && await parameter.Context.Set<Team>().AnyAsync(team => manualTeamIds.Contains(team.Id) && team.GroupId.HasValue))
                throw new Extensions.ValidationException([new ValidationError { Field = nameof(TeamUser.TeamId), Message = "Состав команды определяется группой AD. Для ручного изменения сначала снимите группу с команды." }]);
            foreach (var entry in liveDeletes)
            {
                await Validation.RequireNoDependentsAsync(entry, parameter.IsCatalogCommand);
                await BeforeOrAfterConfig.InvokeBeforeSave((IModel)entry.Entity, EntityState.Deleted, parameter);
            }
            if (membershipChanges.Length > 0) await VmClusterMembership.ValidateAsync(parameter.Context, membershipChanges);
            operations.Clear();
            afterModels.Clear();
            foreach (var entry in parameter.Context.ChangeTracker.Entries())
            {
                operations.Add(ConnectionHub.Build(entry));
                if (entry.Entity is IModel model && entry.State != EntityState.Unchanged) afterModels.Add((model, entry.State));
            }
            await parameter.Context.SaveChangesAsync();
        }
        if (parameter.Context.Database.CurrentTransaction is null && System.Transactions.Transaction.Current is null)
            await parameter.Context.TransactionAsync(Persist, liveDeletes.Length > 0 || membershipChanges.Length > 0 || manualTeamIds.Length > 0 || requiredOwnership.Count > 0
                ? System.Data.IsolationLevel.Serializable : System.Data.IsolationLevel.ReadUncommitted);
        else
            await Persist();

        // Отправка на шину
        foreach (var operation in operations)
        {
            if (operation.Operation.Operation == Operation.Add)
                operation.Operation.Id = operation.Entry.Properties.FirstOrDefault(p => p.Metadata.IsPrimaryKey())?.CurrentValue!;
        }
        if (pendingNotifications is null)
            await hub.SendFrontHub([.. operations.Select(x => x.Operation)], HttpContext);
        else
            pendingNotifications.AddRange(operations.Select(x => x.Operation));

        // метод after
        foreach (var (model, state) in afterModels) await BeforeOrAfterConfig.InvokeAfterSave(model, state, parameter);
    }

    private static void Translate(T entity, JsonPatchDocument<T> document)
    {
        foreach (var operation in document.Operations)
        {
            var segments = operation.path.TrimStart('/').Split('/');
            if (segments.Length < 2) continue;

            List<string> currentPathSegments = [];
            object? currentObject = entity;

            for (var i = 0; i < segments.Length; i++)
            {
                var segment = segments[i];
                if (currentObject == null) break;
                var currentType = currentObject.GetType();
                if (typeof(System.Collections.IEnumerable).IsAssignableFrom(currentType) && currentType != typeof(string))
                {
                    var list = (System.Collections.IList)currentObject;
                    var targetIndex = -1;
                    for (var j = 0; j < list.Count; j++)
                    {
                        var item = list[j];
                        var idProperty = item?.GetType().GetProperty("Id");
                        if (idProperty != null && string.Equals(idProperty.GetValue(item)?.ToString(), segment, StringComparison.OrdinalIgnoreCase))
                        {
                            targetIndex = j;
                            break;
                        }
                    }

                    if (targetIndex != -1)
                    {
                        currentPathSegments.Add(targetIndex.ToString());
                        currentObject = list[targetIndex];
                    }
                    else currentPathSegments.Add(segment);
                }
                else
                {
                    var property = currentType.GetProperties(BindingFlags.Public | BindingFlags.Instance).FirstOrDefault(p => string.Equals(p.Name, segment, StringComparison.OrdinalIgnoreCase));
                    if (property != null)
                    {
                        currentPathSegments.Add(property.Name);
                        if (i < segments.Length - 1)
                        {
                            var nextObject = property.GetValue(currentObject);
                            if (nextObject == null && property.PropertyType.IsClass && property.PropertyType != typeof(string))
                            {
                                nextObject = Activator.CreateInstance(property.PropertyType);
                                property.SetValue(currentObject, nextObject);
                            }
                            currentObject = nextObject;
                        }
                    }
                    else currentPathSegments.Add(segment);
                }
            }

            operation.path = "/" + string.Join("/", currentPathSegments);
        }
    }

    private static bool HasPermission(string accessPath, EnumLevelAccess requiredAccess, Dictionary<string, EnumLevelAccess> permissions)
    {
        var currentPath = accessPath;
        while (!string.IsNullOrEmpty(currentPath))
        {
            if (permissions.TryGetValue(currentPath, out var userMask))
            {
                if ((userMask & requiredAccess) == requiredAccess) return true;
                return false;
            }
            currentPath = GetParentPath(currentPath);
        }
        return false;
    }

    private static string GetParentPath(string path)
    {
        var trimmed = path.TrimEnd('.');
        var lastDotIndex = trimmed.LastIndexOf('.');
        if (lastDotIndex != -1) return string.Empty;
        return trimmed[..(lastDotIndex + 1)];
    }

    private static object GetErrorParseMessage(ParseException ex, string parameter)
    {
        var message = $"Ошибка разбора параметра '{parameter}': {ex.Message}.";
        var pattern = @"type '([^']+)'";
        var match = Regex.Match(ex.Message, pattern);
        if (match.Success)
        {
            var typeName = match.Groups[1].Value;
            if (!Data.DataNameTypeNames.TryGetValue(typeName, out var type)) type = typeName;
            message = $"Ошибка разбора параметра '{parameter}': {ex.Message.Replace(match.Value, $"type '{type}'")}.";
        }
        return new
        {
            message,
            errors = new[]
            {
            new
            {
                position = ex.Position
            }
        }
        };
    }

    public class BulkPatchItem
    {
        public Guid? Id { get; set; }
        public required JsonPatchDocument<T> Document { get; set; }
    }
}
