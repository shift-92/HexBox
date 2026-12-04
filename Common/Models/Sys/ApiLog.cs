using Common.Interfaces.Models;

namespace Common.Models.Sys;

[Display(Name = OBJECT_NAME)]
[Access(API_LOG_ACCESS, EnumLevelAccess.Read)]
public class ApiLog : IModel, ISequence
{
    public const string OBJECT_TYPE = API_LOG;
    public const string OBJECT_NAME = API_LOG_NAME;
    public const string TITLE = "Журнал API";

    [Display(Name = "Ключ")]
    [Access(API_LOG_ACCESS + "0" + DOT, EnumLevelAccess.Read)]
    [Key]
    public Guid Id { get; set; }

    [Display(Name = "Идентификатор запроса")]
    [Access(API_LOG_ACCESS + "1" + DOT, EnumLevelAccess.Read)]
    public string TraceId { get; set; } = string.Empty;

    [Display(Name = "Дата")]
    [Access(API_LOG_ACCESS + "2" + DOT, EnumLevelAccess.Read)]
    public DateTime DateTimeUtc { get; set; }

    [Display(Name = "Метод")]
    [Access(API_LOG_ACCESS + "3" + DOT, EnumLevelAccess.Read)]
    public string Method { get; set; } = string.Empty;

    [Display(Name = "Путь")]
    [Access(API_LOG_ACCESS + "4" + DOT, EnumLevelAccess.Read)]
    public string Path { get; set; } = string.Empty;

    [Display(Name = "Параметры запроса")]
    [Access(API_LOG_ACCESS + "5" + DOT, EnumLevelAccess.Read)]
    public string? Query { get; set; }

    [Display(Name = "IP сервиса")]
    [Access(API_LOG_ACCESS + "6" + DOT, EnumLevelAccess.Read)]
    public string? IpService { get; set; }

    [Display(Name = "Сервис")]
    [Access(API_LOG_ACCESS + "7" + DOT, EnumLevelAccess.Read)]
    public string? Service { get; set; }

    [Display(Name = "IP пользователя")]
    [Access(API_LOG_ACCESS + "8" + DOT, EnumLevelAccess.Read)]
    public string? Ip { get; set; }

    [Display(Name = "Пользователь")]
    [Access(API_LOG_ACCESS + "9" + DOT, EnumLevelAccess.Read)]
    public string? User { get; set; }

    [Display(Name = "Тело запроса")]
    [Access(API_LOG_ACCESS + "10" + DOT, EnumLevelAccess.Read)]
    public string? Request { get; set; }

    [Display(Name = "Тело ответа")]
    [Access(API_LOG_ACCESS + "11" + DOT, EnumLevelAccess.Read)]
    public string? Response { get; set; }

    [Display(Name = "Статус HTTP")]
    [Access(API_LOG_ACCESS + "12" + DOT, EnumLevelAccess.Read)]
    public int Status { get; set; }

    [Display(Name = "Время, мс")]
    [Access(API_LOG_ACCESS + "13" + DOT, EnumLevelAccess.Read)]
    public decimal Duration { get; set; }

    [Display(Name = "Исключение")]
    [Access(API_LOG_ACCESS + "14" + DOT, EnumLevelAccess.Read)]
    public string? Exception { get; set; }

    [Display(Name = "Последовательность")]
    [Access(API_LOG_ACCESS + "103" + DOT, EnumLevelAccess.Read)]
    public long SequenceId { get; set; }

    public string GetObjectType() => OBJECT_TYPE;
    public string GetObjectName() => OBJECT_NAME;
    public string GetTitle() => TITLE;
    public override string ToString() => TraceId;
    public string ToDescription() => ModelDescription.Join(TraceId, $"{Method} {Path}".Trim(), Status.ToString());
}
