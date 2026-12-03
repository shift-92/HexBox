using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using System.Security.Cryptography;
using System.Linq.Dynamic.Core;
using System.Linq.Expressions;
using System.Text.Json;

namespace Back.Controllers;

public partial class CmdbControllerBase<T>
{
    private async Task<ActionResult<Result<T>>> ReadPage(IOrderedQueryable<T> ordered, IQueryable projection,
        QueryParameters query, int size, CancellationToken ct)
    {
        var select = (MethodCallExpression)projection.Expression;
        IQueryable Project(IQueryable<T> rows) =>
            projection.Provider.CreateQuery(select.Update(select.Object, [rows.Expression, select.Arguments[1]]));
        if (size == -1)
        {
            var all = await Project(ordered).ToDynamicListAsync(ct);
            return Ok(new Result<T>(0, all.Count, 1, all.Count, all));
        }

        var cursorOrder = GetCursorOrder(ordered);
        IQueryable<T> pageRows = ordered;
        if (query.Cursor != null)
        {
            if (cursorOrder == null) return BadRequest(new { message = "Для этой сортировки укажите номер страницы." });
            try
            {
                var position = CursorPosition.Decode(CursorProtector(query), query.Cursor);
                pageRows = cursorOrder.After(ordered, position);
            }
            catch (CryptographicException)
            {
                return BadRequest(new { message = "Курсор недействителен для этого запроса." });
            }
        }
        else if (query.Page is > 0) pageRows = ordered.Skip(query.Page.Value * size);

        var page = query.Page ?? (cursorOrder == null || size == 0 ? 0 : (int?)null);
        long? total = page.HasValue ? await ordered.LongCountAsync(ct) : null;
        long? pageCount = size == 0 ? 0 : total / size + (total % size > 0 ? 1 : 0);
        if (size == 0) return Ok(new Result<T>(page, 0, pageCount, total, []));
        if (cursorOrder == null)
        {
            var content = await Project(pageRows.Take(size)).ToDynamicListAsync(ct);
            return Ok(new Result<T>(page, size, pageCount, total, content) { HasMore = page + 1L < pageCount });
        }

        var selector = (LambdaExpression)((UnaryExpression)select.Arguments[1]).Operand;
        var rows = await cursorOrder.SelectRows(pageRows.Take(size + 1), selector).ToListAsync(ct);
        var hasMore = rows.Count > size;
        if (hasMore) rows.RemoveAt(size);
        var next = hasMore ? new CursorPosition(rows[^1].SequenceId, rows[^1].Date).Encode(CursorProtector(query)) : null;
        return Ok(new Result<T>(page, size, pageCount, total, rows.Select(row => row.Value!).ToList())
            { HasMore = hasMore, NextCursor = next });
    }

    private IDataProtector CursorProtector(QueryParameters query)
    {
        var protector = HttpContext.RequestServices.GetRequiredService<IDataProtectionProvider>().CreateProtector(
            "HexBox.Cmdb.Get.Cursor.v1", JsonSerializer.Serialize(new { Type = typeof(T).FullName, query.Order, query.Where, query.History }));
        if (query.SelectedValues is { Count: > 0 } selected)
            protector = protector.CreateProtector(JsonSerializer.Serialize(selected));
        return query.WhereValues is { Length: > 0 } values ? protector.CreateProtector(JsonSerializer.Serialize(values)) : protector;
    }

    private sealed record CursorPosition(long SequenceId, DateTime? Date)
    {
        public string Encode(IDataProtector protector) => protector.Protect(JsonSerializer.Serialize(this));
        public static CursorPosition Decode(IDataProtector protector, string cursor) =>
            JsonSerializer.Deserialize<CursorPosition>(protector.Unprotect(cursor))!;
    }

    private static CursorOrder? GetCursorOrder(IOrderedQueryable<T> ordered)
    {
        var keys = GetOrderKeys(ordered).Reverse().ToArray();
        var (key, descending) = keys[^1];
        if (key.Body is not MemberExpression { Member.Name: nameof(ISequence.SequenceId) } sequence ||
            sequence.Expression != key.Parameters[0]) return null;
        if (keys.Length == 1) return new(descending, null, false);
        if (keys.Length != 2) return null;

        var (first, dateDescending) = keys[0];
        if (first.Body is not MemberExpression date || date.Type != typeof(DateTime)) return null;
        if (date.Expression == first.Parameters[0]) return new(descending, date.Member.Name, dateDescending);
        if (typeof(T) == typeof(HistoryValue) && date.Member.Name == nameof(History.DateTimeUtc) &&
            date.Expression is MemberExpression { Member.Name: nameof(HistoryValue.History) } history && history.Expression == first.Parameters[0])
            return new(descending, $"{nameof(HistoryValue.History)}.{nameof(History.DateTimeUtc)}", dateDescending);
        return null;
    }

    private sealed record CursorRow(object? Value, long SequenceId, DateTime? Date);

    private sealed record CursorOrder(bool SequenceDescending, string? DatePath, bool DateDescending)
    {
        private static readonly ParsingConfig Parameters = new() { UseParameterizedNamesInDynamicQuery = true };

        public IQueryable<T> After(IQueryable<T> rows, CursorPosition cursor)
        {
            var sequence = $"{nameof(ISequence.SequenceId)} {(SequenceDescending ? "<" : ">")} @0";
            if (DatePath == null) return rows.Where(Parameters, sequence, cursor.SequenceId);
            return rows.Where(Parameters, $"{DatePath} {(DateDescending ? "<" : ">")} @1 or ({DatePath} == @1 and {sequence})",
                cursor.SequenceId, cursor.Date!.Value);
        }

        public IQueryable<CursorRow> SelectRows(IQueryable<T> rows, LambdaExpression selector)
        {
            var parameter = selector.Parameters[0];
            Expression date = Expression.Constant(null, typeof(DateTime?));
            if (DatePath != null)
            {
                Expression property = parameter;
                foreach (var name in DatePath.Split('.')) property = Expression.Property(property, name);
                date = Expression.Convert(property, typeof(DateTime?));
            }
            var body = Expression.New(typeof(CursorRow).GetConstructors().Single(), Expression.Convert(selector.Body, typeof(object)),
                Expression.Property(parameter, nameof(ISequence.SequenceId)), date);
            return rows.Select(Expression.Lambda<Func<T, CursorRow>>(body, parameter));
        }
    }
}
