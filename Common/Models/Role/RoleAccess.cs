using Common.Interfaces.Models;
using System.Reflection;

namespace Common.Models.Role;

[Display(Name = OBJECT_NAME)]
[Access(OBJECT_ACCESS, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.Add | EnumLevelAccess.Remove | EnumLevelAccess.History)]
public class RoleAccess : IModel, IAuditable, ISequence
{
    public const string OBJECT_TYPE = ACCESS_ROLE;

    public const string OBJECT_NAME = ACCESS_ROLE_NAME;
    public const string TITLE = "Доступы ролей";

    private const string OBJECT_ACCESS = ACCESS_ROLE_ACCESS;

    [Display(Name = "Ключ")]
    [Access(OBJECT_ACCESS + "0" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History)]
    [Key]
    [Select(nameof(Id))]
    public Guid Id { get; set; }

    [Display(Name = "Роль")]
    [Access(OBJECT_ACCESS + "1" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History)]
    [NotDefault]
    [Select(nameof(RoleId))]
    [MainObject(nameof(Role))]
    public Guid RoleId { get; set; }

    [Display(Name = "Доступ")]
    [Access(OBJECT_ACCESS + "2" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History)]
    [StringLength(50, ErrorMessage = Errors.STRING_LENGTH_FIELD)]
    [Select(nameof(Access))]
    public string Access { get; set; } = string.Empty;

    [Display(Name = "Уровень доступа")]
    [Access(OBJECT_ACCESS + "3" + DOT, EnumLevelAccess.Read | EnumLevelAccess.Write | EnumLevelAccess.History)]
    [Select(nameof(Level))]
    public EnumLevelAccess Level { get; set; }

    [Display(Name = "Начало периода")]
    [Access(OBJECT_ACCESS + "99" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History)]
    [Select(nameof(PeriodStart))]
    [HistoryIgnore]
    [JsonInclude]
    public DateTime PeriodStart { get; private set; }

    [Display(Name = "Конец периода")]
    [Access(OBJECT_ACCESS + "100" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History)]
    [Select(nameof(PeriodEnd))]
    [HistoryIgnore]
    [JsonInclude]
    public DateTime PeriodEnd { get; private set; }

    [Display(Name = "Автор")]
    [Access(OBJECT_ACCESS + "101" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History)]
    [Select(nameof(UserBy))]
    public Guid UserBy { get; set; }

    [Display(Name = "Сервис")]
    [Access(OBJECT_ACCESS + "102" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History)]
    [Select(nameof(ServiceBy))]
    public Guid? ServiceBy { get; set; }

    [Display(Name = "Последовательность")]
    [Access(OBJECT_ACCESS + "103" + DOT, EnumLevelAccess.Read | EnumLevelAccess.History)]
    [Select(nameof(SequenceId))]
    public long SequenceId { get; set; }

    public virtual Role Role { get; set; } = null!;

    public string GetObjectType() => OBJECT_TYPE;
    public string GetTitle() => TITLE;
    public string GetObjectName() => OBJECT_NAME;
    public override string ToString() => ModelDescription.Join(ModelDescription.NameOrId(Role?.Name, RoleId), Access);
    public string ToDescription() => ModelDescription.Join(ToString(), FormatLevel(Level));

    public static string FormatLevel(EnumLevelAccess flags)
    {
        if (flags == EnumLevelAccess.None) return "Нет прав";
        var labels = new List<string>();
        foreach (var level in Enum.GetValues<EnumLevelAccess>())
        {
            if (level == EnumLevelAccess.None || !flags.HasFlag(level)) continue;
            var name = typeof(EnumLevelAccess).GetField(level.ToString())?.GetCustomAttribute<DisplayAttribute>()?.Name ?? level.ToString();
            labels.Add(level >= EnumLevelAccess.TicketRead ? $"Заявки · {name}" : name);
            flags &= ~level;
        }
        if (flags != EnumLevelAccess.None) labels.Add($"Неизвестный уровень ({(int)flags})");
        return string.Join(", ", labels);
    }
}
