using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Query;
using System.ComponentModel.DataAnnotations;
using System.Diagnostics.Contracts;
using System.Globalization;
using System.Linq.Dynamic.Core;
using System.Linq.Expressions;
using System.Net;
using System.Reflection;

namespace Back.Db;

public static class DataExtension
{
    /// <summary>
    /// Добавить изменение полей в историю изменений
    /// </summary>
    /// <param name="context"></param>
    /// <param name="serviceId"></param>
    /// <param name="author"></param>
    /// <param name="action"></param>
    /// <param name="mainType"></param>
    /// <param name="mainKey"></param>
    /// <param name="type"></param>
    /// <param name="key"></param>
    /// <param name="changes"></param>
    /// <returns></returns>
    public static async Task AddChangeHistory(this DataContext context, Guid? serviceId, Guid author, EnumHistoryType action, string? mainType, string? mainKey, string type, string key, Dictionary<string, (string? Value, string? Comment)> changes)
    {
        var date = DateTime.UtcNow;
        context.Add(new History
        {
            DateTimeUtc = date,
            ServiceId = serviceId,
            UserId = author,
            MainType = mainType,
            MainKey = mainKey?.ToUpper(),
            Type = type,
            Key = key.ToUpper(),
            Action = action,
            Values = [.. changes.Select(x => new HistoryValue
            {
                Field = x.Key,
                Value = x.Value.Value,
                Comment = x.Value.Comment
            })]
        });
        await context.SaveChangesAsync();
    }

    /// <summary>
    /// Получить метаданные
    /// </summary>
    public static Data.Meta GetMetaData(this DbContext context, Type t, string type, HttpContext httpContext)
    {
        var method = typeof(DataExtension).GetMethod(nameof(GetMetaData), 1, [typeof(DataContext), typeof(string), typeof(HttpContext)])!.MakeGenericMethod(t);
        return (Data.Meta)method?.Invoke(null, [context, type, httpContext])!;
    }

    /// <summary>
    /// Получить метаданные
    /// </summary>
    /// <typeparam name="T"></typeparam>
    /// <param name="context"></param>
    /// <param name="type"></param>
    /// <param name="httpContext"></param>
    /// <returns></returns>
    /// <exception cref="Exception"></exception>
    public static Data.Meta GetMetaData<T>(this DataContext context, string type, HttpContext httpContext)
    {
        var isAdmin = httpContext.User.HasClaim(x => x.Type.Equals(Configure.ROLE_TYPE) && x.Value.Equals(DefaultService.ADMINISTRATOR));
        var myAccesses = isAdmin ? [] : httpContext.User.FindAll(Configure.ROLE_FIELD_TYPE).GroupBy(x => x.Value).ToDictionary(x => x.Key, x =>
        {
            var temp = EnumLevelAccess.None;
            foreach (var d in x.Select(l => (EnumLevelAccess)int.Parse(l.ValueType))) temp |= d;
            return temp;
        });
        var access = typeof(T).GetCustomAttribute<AccessAttribute>() ?? throw new Exception(string.Format(Errors.NOT_CONFIG_ACCESS_TYPE, type));
        var myAccess = isAdmin ? access.Levels : myAccesses.TryGetValue(access.Access, out var m) ? (access.Levels & m) : EnumLevelAccess.None;

        List<Dictionary<string, object?>> fields = [];
        var entityType = context.GetService<IDesignTimeModel>().Model.FindEntityType(typeof(T));
        var dbProperties = (entityType?.GetProperties() ?? []).ToArray();
        var properties = typeof(T).GetProperties();
        foreach (var property in properties)
        {
            var dbProperty = dbProperties.FirstOrDefault(x => x.Name.Equals(property.Name));
            if (dbProperty == null) continue;

            Dictionary<string, object?> meatProperty = [];
            meatProperty.Add("name", property.Name);
            meatProperty.Add("displayName", property.GetCustomAttribute<DisplayAttribute>()?.Name ?? property.Name);
            if (property.PropertyType.IsGenericType && property.PropertyType.GetGenericTypeDefinition().Equals(typeof(Nullable<>)))
            {
                meatProperty.Add("type", Nullable.GetUnderlyingType(property.PropertyType)?.Name);
                meatProperty.Add("nullable", true);
            }
            else if (dbProperty != null && dbProperty.IsNullable)
            {
                meatProperty.Add("type", property.PropertyType.Name);
                meatProperty.Add("nullable", true);
            }
            else meatProperty.Add("type", property.PropertyType.Name);
            if (property.GetCustomAttribute<KeyAttribute>() != null) meatProperty.Add("key", true);
            var accessProperty = property.GetCustomAttribute<AccessAttribute>();
            if (accessProperty != null)
            {
                meatProperty.Add("access", accessProperty.Access);
                meatProperty.Add("accessLevels", accessProperty.Levels);
                meatProperty.Add("accessLevelsString", accessProperty.Levels.ToString());
                var mf = isAdmin ? accessProperty.Levels : myAccesses.TryGetValue(accessProperty.Access, out var myAccessField) ? (accessProperty.Levels & myAccessField) : (accessProperty.Levels & myAccess);
                meatProperty.Add("myAccess", mf);
                meatProperty.Add("myAccessString", mf.ToString());
            }
            if (dbProperty != null && (dbProperty.IsKey() || dbProperty.IsForeignKey() || dbProperty.GetContainingIndexes().Any(i => i.Properties[0].Name.Equals(dbProperty.Name)))) meatProperty.Add("index", true);
            var stringLengthAttribute = property.GetCustomAttribute<StringLengthAttribute>();
            if (stringLengthAttribute != null)
            {
                meatProperty.Add("minimumLength", stringLengthAttribute.MinimumLength);
                meatProperty.Add("maximumLength", stringLengthAttribute.MaximumLength);
            }
            var rangeAttribute = property.GetCustomAttribute<RangeAttribute>();
            if (rangeAttribute != null)
            {
                meatProperty.Add("min", rangeAttribute.Minimum);
                meatProperty.Add("max", rangeAttribute.Maximum);
            }
            if (property.GetCustomAttribute<LatinAttribute>() != null) meatProperty.Add("latin", true);
            if (property.GetCustomAttribute<NotEmptyAttribute>() != null) meatProperty.Add("notEmpty", true);
            if (property.GetCustomAttribute<IpAddressAttribute>() != null) meatProperty.Add("ipAddress", true);
            if (property.GetCustomAttribute<SubnetAttribute>() != null) meatProperty.Add("subnet", true);
            //if (property.GetCustomAttribute<UriAttribute>() != null) meatProperty.Add("isUrl", true);

            fields.Add(meatProperty);
        }

        return new Data.Meta
        {
            DisplayName = typeof(T).GetCustomAttribute<DisplayAttribute>()?.Name ?? type,
            IsTemporal = entityType?.IsTemporal() ?? false,
            Access = access.Access,
            AccessLevels = access.Levels,
            AccessLevelsString = access.Levels.ToString(),
            MyAccess = myAccess,
            MyAccessString = myAccess.ToString(),
            Fields = fields
        };
    }

    /// <summary>
    /// Получить значение указанного типа из строки
    /// </summary>
    /// <param name="name"></param>
    /// <param name="type"></param>
    /// <param name="value"></param>
    /// <returns></returns>
    /// <exception cref="Exception"></exception>
    public static object? GetValue(string name, Type type, string? value)
    {
        try
        {
            if (value == null) return null;

            return type switch
            {
                Type t when t == typeof(EnumSubnetStatus) => Enum.Parse<EnumSubnetStatus>(value, true),
                Type t when t == typeof(EnumHardwareType) => Enum.Parse<EnumHardwareType>(value, true),
                Type t when t == typeof(EnumVmType) => Enum.Parse<EnumVmType>(value, true),
                Type t when t == typeof(EnumLevelAccess) => Enum.Parse<EnumLevelAccess>(value, true),
                Type t when t == typeof(EnumOsType) => Enum.Parse<EnumOsType>(value, true),
                Type t when t == typeof(EnumPortType) => Enum.Parse<EnumPortType>(value, true),
                Type t when t == typeof(int) => Convert.ToInt32(value),
                Type t when t == typeof(int?) => Convert.ToInt32(value),
                Type t when t == typeof(long) => Convert.ToInt64(value),
                Type t when t == typeof(long?) => Convert.ToInt64(value),
                Type t when t == typeof(decimal) => Convert.ToDecimal(value.Replace(',', '.'), CultureInfo.InvariantCulture),
                Type t when t == typeof(decimal?) => Convert.ToDecimal(value?.Replace(',', '.'), CultureInfo.InvariantCulture),
                Type t when t == typeof(double) => Convert.ToDouble(value.Replace(',', '.'), CultureInfo.InvariantCulture),
                Type t when t == typeof(double?) => Convert.ToDouble(value?.Replace(',', '.'), CultureInfo.InvariantCulture),
                Type t when t == typeof(Guid) => new Guid(value),
                Type t when t == typeof(Guid?) => new Guid(value),
                Type t when t == typeof(bool) => bool.Parse(value),
                Type t when t == typeof(bool?) => bool.Parse(value),
                Type t when t == typeof(DateOnly) => DateOnly.Parse(value),
                Type t when t == typeof(DateOnly?) => DateOnly.Parse(value),
                Type t when t == typeof(DateTime) => DateTime.Parse(value),
                Type t when t == typeof(DateTime?) => DateTime.Parse(value),
                Type t when t == typeof(string) => value,
                _ => throw new NotSupportedException(string.Format(Errors.NOT_SUPPORT_TYPE_FIELD, type, name)),
            };
        }
        catch (NotSupportedException)
        {
            throw;
        }
        catch
        {
            throw new Exception(string.Format(Errors.NOT_CONVERT_VALUE, name, value, type));
        }
    }

    private static Dictionary<string, object?> CovertDictionaryProperty<T>(Dictionary<string, string?> fieldValues)
    {
        Dictionary<string, object?> result = [];
        foreach (var fieldValue in fieldValues)
        {
            var propertyType = typeof(T).GetProperty(fieldValue.Key)?.PropertyType;
            if (propertyType == null) continue;
            result.Add(fieldValue.Key, GetValue(fieldValue.Key, propertyType, fieldValue.Value));
        }
        return result;
    }

    public static Task<int> ExecuteUpdateAsync<T>(this IQueryable<T> source, Dictionary<string, string?> values, CancellationToken cancellationToken = default)
    {
        var fieldValues = CovertDictionaryProperty<T>(values);
        var updateAsyncMethodInfo = typeof(EntityFrameworkQueryableExtensions).GetMethod(nameof(EntityFrameworkQueryableExtensions.ExecuteUpdateAsync)) ??
            throw new Exception("EntityFrameworkQueryableExtensions.ExecuteUpdateAsync method is not found");
        var entityType = typeof(T);
        var propertyParam = Expression.Parameter(entityType, "p");
        var setPropertyBuilder = typeof(UpdateSettersBuilder<>).MakeGenericType(entityType);
        Action<object> builderAction = r => { };
        foreach (KeyValuePair<string, object?> fieldValue in fieldValues)
        {
            var propertyExp = Expression.PropertyOrField(propertyParam, fieldValue.Key);
            var setPropertyMethodInfo = (setPropertyBuilder.GetMethods()
                .FirstOrDefault(r => r.Name == nameof(UpdateSettersBuilder<>.SetProperty) && r.GetParameters().Any(p => p.ParameterType.BaseType == typeof(object)))?
                .MakeGenericMethod(propertyExp.Type)) ?? throw new Exception("SetPropertyBuilder.SetProperty method is not found");
            builderAction += r => setPropertyMethodInfo.Invoke(r, [Expression.Lambda(propertyExp, propertyParam), fieldValue.Value]);
        }
        return (Task<int>)updateAsyncMethodInfo.MakeGenericMethod(source.ElementType).Invoke(null, [source, builderAction, cancellationToken])!;
    }

    /// <summary>
    /// Конвертировать IP адрес в целое число
    /// </summary>
    public static long ConvertFromIpAddressToLong(this IPAddress ipAddress)
    {
        byte[] bytes = ipAddress.GetAddressBytes();
        if (BitConverter.IsLittleEndian) Array.Reverse(bytes);
        return BitConverter.ToUInt32(bytes, 0);
    }

    /// <summary>
    /// Конвертировать целое число в IP адрес
    /// </summary>
    public static IPAddress ConvertFromLongToIpAddress(this long ipAddress)
    {
        byte[] bytes = BitConverter.GetBytes((uint)ipAddress);
        if (BitConverter.IsLittleEndian) Array.Reverse(bytes);
        return new IPAddress(bytes);
    }
}
