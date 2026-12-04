namespace Front.UniversalTables.Models;

public static class TooltipText
{
    public const string RequiredForStage = "Заполните обязательное поле для этого этапа заявки.";

    public static string Format(string? description) => string.IsNullOrEmpty(description) ? "не указано" : description.Replace(" / ", "\n", StringComparison.Ordinal);
}
