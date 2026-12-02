using System.ComponentModel.DataAnnotations;

namespace Common.Enums;

[Flags]
public enum EnumLevelAccess
{
    None = 0,
    [Display(Name = "Чтение")]
    Read = 1,
    [Display(Name = "Запись")]
    Write = 2,
    [Display(Name = "Добавление")]
    Add = 4,
    [Display(Name = "Удаление")]
    Remove = 8,
    [Display(Name = "История")]
    History = 16,

    [Display(Name = "Чтение")]
    TicketRead = 32,
    [Display(Name = "Запись")]
    TicketWrite = 64,
    [Display(Name = "К заполнению")]
    TicketRequired = 128,
    [Display(Name = "Согласование изменений")]
    TicketWriteCoordination = 256,
    [Display(Name = "Согласование добавлений")]
    TicketAddCoordination = 512,
    [Display(Name = "Согласование удалений")]
    TicketRemoveCoordination = 1024
}