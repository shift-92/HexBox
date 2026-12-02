using Front.UniversalTables.Models;

namespace Front.Models;

public class ResultError
{
    public FieldError[] Errors { get; set; } = [];
    public string Message { get; set; } = string.Empty;

    private sealed record LegacyError(string? Message, Dictionary<string, string> Errors);

    public static ResultError Parse(string body)
    {
        var text = body.AsSpan().TrimStart();
        if (text.StartsWith("{"))
        {
            var error = body.JsonDeserialize<ResultError>();
            if (error is null && body.JsonDeserialize<LegacyError>() is { Errors: { } fields } legacy)
                error = new() { Message = legacy.Message ?? "", Errors = [.. fields.Select(f => new FieldError(f.Key, f.Value))] };

            if (error is not null)
            {
                error.Errors = [.. (error.Errors ?? []).Where(e => !string.IsNullOrWhiteSpace(e?.Message))];
                if (error.Errors.Length > 0)
                    error.Message = string.Join(Environment.NewLine, error.Errors.Select(e => string.IsNullOrEmpty(e.Field) ? e.Message : $"{e.Field}: {e.Message}"));
                if (!string.IsNullOrWhiteSpace(error.Message)) return error;
            }
        }
        return new() { Message = text is ['"', ..] ? body.JsonDeserialize<string>() ?? body : body };
    }
}
