using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Back.Extensions;

public static class SecurityExtensions
{
    public static IQueryable SecurityValidation(this IQueryable source, EnumLevelAccess level, Dictionary<string, EnumLevelAccess> permissions)
    {
        List<ValidationError> errors = [];
        foreach (var item in TerminalMemberVisitor.Collect(source.Expression))
        {
            var type = Data.DataNameTypes.TryGetValue(item.ClassType, out var name) ? name : item.ClassType.Name;
            var attribute = item.ClassType.GetCustomAttribute<AccessAttribute>();
            if (attribute == null)
            {
                errors.Add(new ValidationError { Field = type, Message = $"Нет доступа {level}." });
                continue;
            }
            var accessClass = attribute.Access;
            var levelClass = attribute.Levels;
            if (permissions.TryGetValue(accessClass, out var permission) && levelClass.HasFlag(permission)) continue;

            if (item.Property != null)
            {
                var attributeProperty = item.Property.GetCustomAttribute<AccessAttribute>();
                if (attributeProperty == null)
                {
                    errors.Add(new ValidationError { Field = $"{type}.{item.Property.Name}", Message = $"Нет доступа {level}." });
                    continue;
                }
                var accessProperty = attributeProperty.Access;
                var levelProperty = attributeProperty.Levels;
                if (permissions.TryGetValue(accessProperty, out var permissionProperty) && levelProperty.HasFlag(permissionProperty)) continue;
                errors.Add(new ValidationError { Field = $"{type}.{item.Property.Name}", Message = $"Нет доступа {level}." });
            }
            else
            {
                errors.Add(new ValidationError { Field = type, Message = $"Нет доступа {level}." });
            }
        }
        if (errors.Count > 0) throw new AccessDeniedException(errors);

        return new CollectionLimitVisitor(100).RewriteQuery(source);
    }
}

public class AccessDeniedException(List<ValidationError> errors) : Exception("Доступ запрещен к одному или нескольким свойствам/объектам.")
{
    public List<ValidationError> Errors { get; } = errors;
}

public class ValidationException(List<ValidationError> errors) : Exception("Данные не прошли проверку.")
{
    public ValidationException(string field, string message) : this([new ValidationError { Field = field, Message = message }]) { }

    public List<ValidationError> Errors { get; } = errors;
}

public class ValidationError
{
    public string Field { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
}

public class QueryParameters
{
    public string? Where { get; set; }
    public string[]? WhereValues { get; set; }
    public Dictionary<string, JsonElement>? SelectedValues { get; set; }
    public bool GroupValues { get; set; }
    public int? GroupDateOffsetMinutes { get; set; }
    public string? Order { get; set; }
    public string Select { get; set; } = string.Empty;
    /// <summary>Номер страницы для прямого перехода с подсчётом общего количества.</summary>
    public int? Page { get; set; }
    /// <summary>NextCursor из предыдущего ответа при тех же фильтре и порядке.</summary>
    public string? Cursor { get; set; }
    /// <summary>По умолчанию 100, максимум 5000. Администратор может указать -1 для полной выгрузки.</summary>
    public int? Size
    {
        get;
        set => field = value.HasValue ? Math.Min(value.Value, 5000) : 100;
    } = 100;
    public DateTime? History { get; set; }

}

/// <summary>
/// Вариация получения параметров из тела запроса или из строки
/// </summary>
public sealed class ParametersModelBuilder : IModelBinder
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public async Task BindModelAsync(ModelBindingContext context)
    {
        var request = context.HttpContext.Request;
        var fields = new JsonObject(new JsonNodeOptions { PropertyNameCaseInsensitive = true });
        try
        {
            if (context.HttpContext.Features.Get<IHttpRequestBodyDetectionFeature>()?.CanHaveBody == true)
            {
                if (!request.HasJsonContentType())
                {
                    context.ModelState.AddModelError(context.ModelName, new UnsupportedContentTypeException("Ожидается JSON."), context.ModelMetadata);
                    context.Result = ModelBindingResult.Failed();
                    return;
                }

                using var body = await JsonDocument.ParseAsync(request.Body, cancellationToken: context.HttpContext.RequestAborted);
                if (body.RootElement.ValueKind != JsonValueKind.Object) throw new JsonException("Тело запроса должно быть JSON-объектом.");

                foreach (var p in body.RootElement.EnumerateObject()) fields[p.Name] = p.Value.Deserialize<JsonNode>();
            }

            foreach (var (key, values) in request.Query)
            {
                if (fields.ContainsKey(key)) continue;
                fields[key] = values.FirstOrDefault();
            }

            var model = fields.Deserialize<QueryParameters>(Json)!;
            context.Result = ModelBindingResult.Success(model);
        }
        catch (JsonException ex)
        {
            context.ModelState.TryAddModelError(ex.Path ?? context.ModelName, ex.Message);
            context.Result = ModelBindingResult.Failed();
        }
    }
}

public class Result<T>(int? currentPage, long pageSize, long? pageCount, long? total, List<dynamic> content)
{
    /// <summary>
    /// Номер страницы
    /// </summary>
    public int? CurrentPage { get; } = currentPage;
    /// <summary>
    /// Размер страницы
    /// </summary>
    public long PageSize { get; } = pageSize;
    /// <summary>
    /// Количество страниц при запросе по номеру
    /// </summary>
    public long? PageCount { get; } = pageCount;
    /// <summary>
    /// Общее количество при запросе по номеру или полной выгрузке
    /// </summary>
    public long? Total { get; } = total;
    public bool HasMore { get; init; }
    /// <summary>Курсор продолжения для сортировки по SequenceId или по дате и SequenceId.</summary>
    public string? NextCursor { get; init; }
    /// <summary>
    /// Контент
    /// </summary>
    public List<dynamic> Content { get; } = content;
}
