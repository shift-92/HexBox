using Microsoft.AspNetCore.Mvc;
using System.Linq.Dynamic.Core;
using System.Linq.Expressions;
using System.Text.Json;

namespace Back.Controllers;

public partial class CmdbControllerBase<T>
{
    private static bool IsFilterValueType(Type type)
    {
        var scalar = Nullable.GetUnderlyingType(type) ?? type;
        return scalar == typeof(string) || scalar == typeof(Guid) || scalar == typeof(int) || scalar == typeof(long) ||
            scalar == typeof(decimal) || scalar == typeof(bool) || scalar == typeof(DateTime) || scalar == typeof(DateOnly);
    }

    private static IQueryable FilterSelectedValues(IQueryable rows, Dictionary<string, JsonElement> filters)
    {
        foreach (var (field, values) in filters)
        {
            var selector = DynamicExpressionParser.ParseLambda(rows.ElementType, null, field);
            if (!IsFilterValueType(selector.ReturnType) || values.ValueKind != JsonValueKind.Array)
                throw new JsonException();
            var arrayType = selector.ReturnType.MakeArrayType();
            var selected = Expression.Constant(values.Deserialize(arrayType), arrayType);
            var contains = Expression.Call(typeof(Enumerable), nameof(Enumerable.Contains), [selector.ReturnType], selected, selector.Body);
            rows = rows.Where(Expression.Lambda(contains, selector.Parameters));
        }
        return rows;
    }

    private async Task<ActionResult<Result<T>>> ReadFilterValues(IQueryable finalQueryable, QueryParameters query, int size, CancellationToken ct)
    {
        if (!IsFilterValueType(finalQueryable.ElementType) || size <= 0 || query.Cursor is not null)
            return BadRequest(new { message = "Для выборки значений укажите скалярное поле и положительный размер страницы." });
        if (query.GroupDateOffsetMinutes is { } offset)
        {
            if (finalQueryable is IQueryable<DateTime?> optionalDates)
                finalQueryable = optionalDates.Select(d => d.HasValue ? DateOnly.FromDateTime(d.Value.AddMinutes(offset)) : (DateOnly?)null);
            else if (finalQueryable is IQueryable<DateTime> dates)
                finalQueryable = dates.Select(d => DateOnly.FromDateTime(d.AddMinutes(offset)));
            else return BadRequest(new { message = "Для группировки по дням требуется поле даты." });
        }
        var groups = finalQueryable.GroupBy("it").Select("new(Key as Value, LongCount() as Count)").OrderBy("Value");
        var page = query.Page.GetValueOrDefault();
        var content = await groups.Skip(page * size).Take(size + 1).ToDynamicListAsync(ct);
        var more = content.Count > size;
        if (more) content.RemoveAt(size);
        return Ok(new Result<T>(page, size, null, null, content) { HasMore = more });
    }
}
