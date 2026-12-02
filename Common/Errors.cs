namespace Common;

public static class Errors
{
    public const string STRING_LENGTH_FIELD = "Поле '{0}' не может быть больше {1} символа(ов).";
    public const string NOT_EMPTY_FIELD = "Поле '{0}' не может быть пустым.";
    public const string NOT_DEFAULT_FIELD = "Поле '{0}' не указано.";
    public const string NOT_KEY_FIELD = "У объекта '{0}' нет ключа. Обратитесь к Администратору.";
    public const string DUPLICATE_FIELD = "{0}.{1}: Объект '{2}' уже содержит поле '{3}' с таким же значением '{4}'.";
    public const string INCORRECT_FIELD = "Некорректно заполнено поле '{0}'.";
    public const string NOT_SUPPORT_TYPE_FIELD = "Тип '{0}' для поля '{1}' не поддерживается. Обратитесь к администратору.";
    public const string RANGE_FIELD = "Поле '{0}' не может быть меньше {1} и больше {2}.";
    public const string LATIN_FIELD = "Поле '{0}' должно содержать только латинские буквы.";
    public const string HOST_NAME_FIELD = "Поле '{0}' должно соблюдать правила именования хоста.";
    public const string NETWORK_NAME_FIELD = "Поле '{0}' должно соблюдать правила сетевого именования.";
    public const string URL_NAME_FIELD = "Поле '{0}' не является ссылкой.";
    public const string IPV4_FIELD = "Поле '{0}' не является IP адресом.";
    public const string SUBNET_FIELD = "Поле '{0}' не является подсетью.";
    public const string NOT_EMPTY_COLLECTION = "Не указаны '{0}'.";
    public const string INCORRECT_OBJECT = "Некорректно указан объект '{0}'.";
    public const string NOT_CONVERT_VALUE = "Не удалось конвертировать поле '{0}' со значением '{1}' в тип '{2}'.";
    public const string NOT_EXIST_FIELD = "Поле '{0}' не существует.";
    public const string NOT_ACCESS_FIELD = "Нет доступа к полю '{0}'.";
    public const string NOT_CONFIG_ACCESS_TYPE = "Не указан доступ для типа '{0}'.";
    public const string NOT_CONFIG_ACCESS_FIELD = "Не указан доступ для поля '{0}.{1}'.";
    public const string NOT_FOUND_TYPE = "Тип '{0}' не найден.";
    public const string NOT_CHANGE_FIELD = "Нельзя изменить '{0}' если '{1}' уже используется.";
    public const string ENUM_FIELD = "Значение '{0}' не входит в диапазон перечисления '{1}'.";
    public const string NOT_FOUND = "Не удалось найти объект '{0}'.";
    public const string NEVER_DELETE_USED = "Невозможно удалить. '{0}' используется в типе '{1}'.";
    public const string NOT_SUPPORT = "Не поддерживается.";
}