using Microsoft.AspNetCore.JsonPatch.SystemTextJson;
using System.ComponentModel.DataAnnotations;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Back.Extensions;

public static class Helper
{
    /// <summary>
    /// Десериализовать json
    /// </summary>
    /// <param name="json">Строка json</param>
    /// <param name="defaultValue">Значение по умолчанию</param>
    [return: NotNullIfNotNull(nameof(defaultValue))]
    public static T? JsonDeserialize<T>(this string? json, T? defaultValue = default)
    {
        try
        {
            if (json == null) return defaultValue;
            return JsonSerializer.Deserialize<T>(json, _jsonNameCaseOptions) ?? defaultValue;
        }
        catch
        {
            return defaultValue;
        }
    }

    /// <summary>
    /// Сериализовать объект
    /// </summary>
    /// <param name="value">Объект</param>
    public static string JsonSerialize(this object? value) => JsonSerializer.Serialize(value);

    /// <summary>
    /// Сериализовать объект, игнорировать null и значение по умолчанию
    /// </summary>
    /// <param name="value">Объект</param>
    public static string JsonSerializeIgnore(this object? value) => JsonSerializer.Serialize(value, _jsonOptions);

    private static readonly JsonSerializerOptions _jsonOptions = new()
    {
        ReferenceHandler = ReferenceHandler.IgnoreCycles,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingDefault
    };

    private static readonly JsonSerializerOptions _jsonNameCaseOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        NumberHandling = JsonNumberHandling.AllowReadingFromString
    };

    /// <summary>
    /// Скопировать все свойства из одного объекта в другой одного и того же типа
    /// </summary>
    /// <typeparam name="T"></typeparam>
    /// <param name="target">Куда скопировать</param>
    /// <param name="source">Откуда скопировать</param>
    /// <param name="condition">Дополнительное условие</param>
    public static void CopyProperties<T>(this T target, T source, Func<PropertyInfo, bool>? condition = null)
    {
        condition ??= x => true;
        foreach (var property in typeof(T).GetProperties().Where(p => p.CanWrite && condition(p)))
            property.SetValue(target, property.GetValue(source, null), null);
    }

    /// <summary>
    /// Очистить навигации у виртуальных свойств
    /// </summary>
    /// <typeparam name="T"></typeparam>
    /// <param name="item"></param>
    /// <param name="condition"></param>
    public static void ClearNavigation<T>(this T item, Func<PropertyInfo, bool>? condition = null)
    {
        condition ??= x => true;
        foreach (var property in typeof(T).GetProperties().Where(p => p.CanWrite && p.SetMethod != null && p.SetMethod.IsVirtual && condition(p)))
            property.SetValue(item, null, null);
    }

    public static Guid GetUserId(this HttpContext context) => context.Request.Headers.TryGetValue("cmdb-user-id", out var user) ? Guid.TryParse(user.ToString(), out var userId) ? userId : default : default;

    public static Guid? GetServiceId(this HttpContext context) => context.Request.Headers.TryGetValue("cmdb-service-id", out var service) ? Guid.TryParse(service.ToString(), out var serviceId) ? serviceId : null : null;

    public static bool SequenceEqual(this IEnumerable<string> first, IEnumerable<string> second)
    {
        var sequence = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (string element in first)
        {
            if (sequence.TryGetValue(element, out int value)) sequence[element] = ++value;
            else sequence.Add(element, 1);
        }
        foreach (string element in second)
        {
            if (sequence.TryGetValue(element, out int value)) sequence[element] = --value;
            else return false;
        }
        return sequence.Values.All(c => c == 0);
    }

    public static string? GetDisplayName<T>() => typeof(T).GetCustomAttribute<DisplayAttribute>()?.Name;

    public static List<string> GetIncludes<T>(this JsonPatchDocument<T> document) where T : class
    {
        HashSet<string> includes = [];
        var entityType = typeof(T);
        foreach (var operation in document.Operations)
        {
            var segments = operation.path.TrimStart('/').Split('/');
            if (segments.Length == 0 || string.IsNullOrEmpty(segments[0])) continue;

            var currentType = entityType;
            List<string> currentPath = [];

            foreach (var segment in segments)
            {
                if (typeof(System.Collections.IEnumerable).IsAssignableFrom(currentType) && currentType != typeof(string))
                {
                    currentType = GetUnderlyingType(currentType);
                    continue;
                }
                var property = currentType.GetProperties(BindingFlags.Public | BindingFlags.Instance).FirstOrDefault(p => string.Equals(p.Name, segment, StringComparison.OrdinalIgnoreCase));
                if (property == null) break;
                if (IsNavigationProperty(property.PropertyType))
                {
                    currentPath.Add(property.Name);
                    currentType = GetUnderlyingType(property.PropertyType);
                }
                else break;
            }

            if (currentPath.Count > 0) includes.Add(string.Join(".", currentPath));
        }
        return [.. includes];
    }

    private static bool IsNavigationProperty(Type type)
    {
        if (type == typeof(string)) return false;
        if (type.IsValueType || type.IsPrimitive) return false;
        return type.IsClass || type.IsInterface || typeof(System.Collections.IEnumerable).IsAssignableFrom(type);
    }

    private static Type GetUnderlyingType(Type type)
    {
        //if (type.IsArray) return type.GetElementType();
        if (type.IsGenericType && typeof(System.Collections.IEnumerable).IsAssignableFrom(type)) return type.GetGenericArguments()[0];
        return type;
    }

    extension(Task task)
    {
        /// <summary>
        /// Обработчик ошибок
        /// </summary>
        /// <param name="onError"></param>
        /// <returns></returns>
        public async Task TryAsync(Action<Exception>? onError = null)
        {
            try { await task; }
            catch (Exception ex) { onError?.Invoke(ex); }
        }

        /// <summary>
        /// Задержка перед выполнением задачи
        /// </summary>
        /// <param name="millisecondsDelay"></param>
        /// <returns></returns>
        public async Task BeforeDelay(int millisecondsDelay)
        {
            await Task.Delay(millisecondsDelay);
            await task;
        }

        /// <summary>
        /// Задержка после выполнения задачи
        /// </summary>
        /// <param name="millisecondsDelay"></param>
        /// <returns></returns>
        public async Task AfterDelay(int millisecondsDelay)
        {
            await task;
            await Task.Delay(millisecondsDelay);
        }
    }

    extension<T>(Task<T> task)
    {
        /// <summary>
        /// Обработчик ошибок
        /// </summary>
        /// <param name="onError"></param>
        /// <returns></returns>
        public async Task<T?> TryAsync(Action<Exception>? onError = null)
        {
            try { return await task; }
            catch (Exception ex)
            {
                onError?.Invoke(ex);
                return default;
            }
        }

        /// <summary>
        /// Задержка перед выполнением задачи
        /// </summary>
        /// <param name="millisecondsDelay"></param>
        /// <returns></returns>
        public async Task<T> BeforeDelay(int millisecondsDelay)
        {
            await Task.Delay(millisecondsDelay);
            return await task;
        }
    }

    /// <summary>
    /// Собрать объект из перечисления значений
    /// </summary>
    public static async Task BuildObject<T>(this T item, Dictionary<string, string?> fields) where T : class
    {
        List<ValidationError> errors = [];
        foreach (var field in fields)
        {
            try
            {
                var property = typeof(T).GetProperty(field.Key);
                if (property == null) continue;
                var propertyValue = DataExtension.GetValue(field.Key, property.PropertyType, field.Value?.Trim());
                property.SetValue(item, propertyValue);
            }
            catch
            {
                errors.Add(new ValidationError { Field = field.Key, Message = $"Не удалось конвертировать свойство '{field.Key}' со значением '{field.Value}'." });
            }
        }
        if (errors.Count > 0) throw new ValidationException(errors);
    }
}