using System.ComponentModel.DataAnnotations;

namespace Common.Enums;

public enum EnumSubnetStatus : byte
{
    [Display(Name = "Контейнер")]
    Container,
    [Display(Name = "Активная")]
    Active,
    [Display(Name = "Зарезервированная")]
    Reserved,
    [Display(Name = "Выведенная")]
    Deprecated
}