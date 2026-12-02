using Common.Models.Ip;
using Common;
using Common.Interfaces;
using Common.Interfaces.Models;
using Front.Components.Shared;
using Front.Models;
using Front.Models.Cmdb.Ip;
using Front.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using MudBlazor;
using System.ComponentModel.DataAnnotations;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Net;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Web;

namespace Front;

public static class Helper
{
    public static readonly DialogOptions DialogOptions = new() { BackdropClick = false, CloseOnEscapeKey = true };
    public const string FORMAT_MINUTE = "yyyy-MM-dd HH:mm";
    private const string FORMAT_DATE = "yyyy-MM-dd";
    private const string FORMAT_DECIMAL = "0.###";

    public static string ToDescription(this object? obj)
    {
        if (obj is null) return string.Empty;
        if (obj is IModel describable) return describable.ToDescription();
        return obj.ToString() ?? string.Empty;
    }

    public static void AddOrUpdate<TKey, TValue>(this Dictionary<TKey, TValue> dictionary, TKey key, TValue value) where TKey : notnull
    {
        if (!dictionary.TryAdd(key, value)) dictionary[key] = value;
    }

    public static TAttribute? GetAttribute<TAttribute>(this Enum enumValue) where TAttribute : Attribute
    {
        return enumValue.GetType().GetMember(enumValue.ToString()).FirstOrDefault()?.GetCustomAttribute<TAttribute>();
    }

    public static Dictionary<string, string?> CreateDictionary(string key, string? value) => new() { [key] = value };

    /// <summary>
    /// Кодировать строку в Base64
    /// </summary>
    /// <param name="value"></param>
    public static string? Base64Encode(string? value)
    {
        try
        {
            return string.IsNullOrWhiteSpace(value) ? null : Convert.ToBase64String(Encoding.UTF8.GetBytes(value));
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Декодировать Base64 в строку
    /// </summary>
    /// <param name="value"></param>
    public static string? Base64Decode(string? value)
    {
        try
        {
            return string.IsNullOrWhiteSpace(value) ? null : Encoding.UTF8.GetString(Convert.FromBase64String(value));
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Создать ссылку на страницу с фильтром
    /// </summary>
    /// <param name="page">Страница</param>
    /// <param name="column">Колонка для фильтрации</param>
    /// <param name="operation">Операция фильтра</param>
    /// <param name="values">Значения фильтра</param>
    /// <returns></returns>
    public static string BuildUrlToNavigate(string page, string column, string operation, string[] values) => BuildUrlToNavigate(page, new() { { column, new FilterValue { Operation = operation, Values = values } } });

    /// <summary>
    /// Создать ссылку на страницу с фильтрами
    /// </summary>
    /// <param name="page">Страница</param>
    /// <param name="filters">Фильтры</param>
    /// <returns></returns>
    public static string BuildUrlToNavigate(string page, Dictionary<string, FilterValue> filters) => string.Format("{0}?where={1}", page, Base64Encode(filters.JsonSerialize()));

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
            return JsonSerializer.Deserialize<T>(json, _jsonDeserializeOptions) ?? defaultValue;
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
    /// Сериализовать объект, игнорировать null и значения по умолчанию
    /// </summary>
    /// <param name="value">Объект</param>
    public static string JsonSerializeIgnore(this object? value) => JsonSerializer.Serialize(value, _jsonOptions);

    private static readonly JsonSerializerOptions _jsonOptions = new()
    {
        ReferenceHandler = ReferenceHandler.IgnoreCycles,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingDefault
    };

    private static readonly JsonSerializerOptions _jsonDeserializeOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        NumberHandling = JsonNumberHandling.AllowReadingFromString,
        Converters =
        {
            new JsonStringEnumConverter(),
            new JsonHelper.BooleanConverter(),
            new JsonHelper.DateOnlyConverter(),
            new JsonHelper.DateTimeConverter(),
            new JsonHelper.DecimalConverter()
        }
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
    /// Сравнить две последовательности
    /// </summary>
    /// <param name="first"></param>
    /// <param name="second"></param>
    public static bool SequenceEqual(this IEnumerable<string> first, IEnumerable<string> second)
    {
        var sequence = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (string element in first)
            if (sequence.TryGetValue(element, out int value)) sequence[element] = ++value;
            else sequence.Add(element, 1);
        foreach (string element in second)
            if (sequence.TryGetValue(element, out int value)) sequence[element] = --value;
            else return false;
        return sequence.Values.All(c => c == 0);
    }

    /// <summary>
    /// Сравнить две последовательности
    /// </summary>
    /// <param name="first"></param>
    /// <param name="second"></param>
    public static bool SequenceEqual(this IEnumerable<Guid> first, IEnumerable<Guid> second)
    {
        var sequence = new Dictionary<Guid, int>();
        foreach (var element in first)
            if (sequence.TryGetValue(element, out int value)) sequence[element] = ++value;
            else sequence.Add(element, 1);
        foreach (var element in second)
            if (sequence.TryGetValue(element, out int value)) sequence[element] = --value;
            else return false;
        return sequence.Values.All(c => c == 0);
    }

    /// <summary>
    /// Добавить флаг
    /// </summary>
    /// <typeparam name="T"></typeparam>
    /// <param name="flags"></param>
    /// <param name="flag"></param>
    public static T AddFlag<T>(this T flags, T flag) where T : struct
    {
        var flagsValue = (int)(object)flags;
        var flagValue = (int)(object)flag;
        return (T)(object)(flagsValue | flagValue);
    }

    /// <summary>
    /// Удалить флаг
    /// </summary>
    /// <typeparam name="T"></typeparam>
    /// <param name="flags"></param>
    /// <param name="flag"></param>
    public static T RemoveFlag<T>(this T flags, T flag) where T : struct
    {
        var flagsValue = (int)(object)flags;
        var flagValue = (int)(object)flag;
        return (T)(object)(flagsValue & (~flagValue));
    }

    /// <summary>
    /// Конвертировать строку в разметку с экранированием
    /// </summary>
    public static MarkupString ToMarkupString(this string format, params string?[] args) => new(string.Format(format, args.Select(HttpUtility.HtmlEncode).ToArray()));

    /// <summary>
    /// Конвертировать строку в разметку с экранированием
    /// </summary>
    public static MarkupString? ToMarkupValue(this string? value) => value == null ? null : new MarkupString(HttpUtility.HtmlEncode(value).Replace("\r\n", "<br />").Replace("\n", "<br />"));

    /// <summary>
    /// Конвертировать строку в разметку с экранированием
    /// </summary>
    public static MarkupString ToMarkupMessage(this string message) => new(HttpUtility.HtmlEncode(message).Replace("\r\n", "<br />").Replace("\n", "<br />"));

    /// <summary>
    /// Удалить из html скрипты, ссылки и on[события]
    /// </summary>
    public static async Task<string?> TryClearHtmlAsync(this string html, IJSRuntime js)
    {
        try { return await js.InvokeAsync<string>("clearHtml", html); }
        catch (JSDisconnectedException) { return null; }
    }

    /// <summary>
    /// Конвертировать строку в RenderFragment: &lt;text&gt;@value&lt;/text&gt;
    /// </summary>
    public static RenderFragment StringToRender(this string? value) => (builder) =>
    {
        builder.OpenElement(0, "text");
        builder.AddContent(1, value);
        builder.CloseElement();
    };

    /// <summary>
    /// Конвертировать дату в RenderFragment: &lt;text&gt;yyyy.MM.dd&lt;/text&gt;
    /// </summary>
    public static RenderFragment DateToRender(this DateOnly value) => (builder) =>
    {
        builder.OpenElement(0, "text");
        builder.AddContent(1, value.ToString(FORMAT_DATE));
        builder.CloseElement();
    };

    /// <summary>
    /// Конвертировать дату в RenderFragment: &lt;text&gt;yyyy.MM.dd&lt;/text&gt;
    /// </summary>
    public static RenderFragment DateToRender(this DateOnly? value) => (builder) =>
    {
        builder.OpenElement(0, "text");
        if (value.HasValue) builder.AddContent(1, value.Value.ToString(FORMAT_DATE));
        builder.CloseElement();
    };

    /// <summary>
    /// Конвертировать дату в RenderFragment: &lt;text&gt;yyyy.MM.dd&lt;/text&gt;
    /// </summary>
    public static RenderFragment DateTimeToRender(this DateTime value) => (builder) =>
    {
        builder.OpenElement(0, "text");
        builder.AddContent(1, value.ToString(FORMAT_MINUTE));
        builder.CloseElement();
    };

    /// <summary>
    /// Конвертировать дату в RenderFragment: &lt;text&gt;yyyy.MM.dd&lt;/text&gt;
    /// </summary>
    public static RenderFragment DateTimeToRender(this DateTime? value) => (builder) =>
    {
        builder.OpenElement(0, "text");
        if (value.HasValue) builder.AddContent(1, value.Value.ToString(FORMAT_MINUTE));
        builder.CloseElement();
    };

    /// <summary>
    /// Конвертировать дату в RenderFragment: &lt;text&gt;yyyy.MM.dd&lt;/text&gt;
    /// </summary>
    public static RenderFragment DecimalToRender(this decimal value) => (builder) =>
    {
        builder.OpenElement(0, "text");
        builder.AddContent(1, value.ToString(FORMAT_DECIMAL, CultureInfo.InvariantCulture));
        builder.CloseElement();
    };

    /// <summary>
    /// Конвертировать дату в RenderFragment: &lt;text&gt;yyyy.MM.dd&lt;/text&gt;
    /// </summary>
    public static RenderFragment DecimalToRender(this decimal? value) => (builder) =>
    {
        builder.OpenElement(0, "text");
        if (value.HasValue) builder.AddContent(1, value.Value.ToString(FORMAT_DECIMAL, CultureInfo.InvariantCulture));
        builder.CloseElement();
    };

    /// <summary>
    /// Конвертировать строку в RenderFragment
    /// </summary>
    public static RenderFragment DescriptionToRender(this string? value) => (builder) =>
    {
        builder.OpenComponent<Description>(0);
        builder.AddComponentParameter(1, nameof(Description.Value), value);
        builder.CloseComponent();
    };

    public static RenderFragment BoolToRender(this bool value) => (builder) =>
    {
        builder.OpenComponent<MudIcon>(0);
        builder.AddComponentParameter(1, nameof(MudIcon.Icon), value ? Icons.Material.Filled.Done : Icons.Material.Filled.Close);
        builder.AddComponentParameter(2, nameof(MudIcon.Size), Size.Small);
        builder.AddComponentParameter(3, nameof(MudIcon.Color), value ? Color.Success : Color.Error);
        builder.CloseComponent();
    };

    public static RenderFragment BoolNullableToRender(this bool? value) => (builder) =>
    {
        builder.OpenComponent<MudIcon>(0);
        builder.AddComponentParameter(1, nameof(MudIcon.Icon), !value.HasValue ? Icons.Material.Filled.QuestionMark : value.Value ? Icons.Material.Filled.Done : Icons.Material.Filled.Close);
        builder.AddComponentParameter(2, nameof(MudIcon.Size), Size.Small);
        builder.AddComponentParameter(3, nameof(MudIcon.Color), !value.HasValue ? Color.Default : value.Value ? Color.Success : Color.Error);
        builder.CloseComponent();
    };

    public static RenderFragment SubnetStatusToRender(this EnumSubnetStatus value) => (builder) =>
    {
        builder.OpenComponent<MudChip<string>>(0);
        builder.AddComponentParameter(1, nameof(MudChip<>.Size), Size.Small);
        builder.AddComponentParameter(2, nameof(MudChip<>.Variant), Variant.Filled);
        builder.AddComponentParameter(3, nameof(MudChip<>.Text), value.GetAttribute<DisplayAttribute>()?.Name);
        switch (value)
        {
            case EnumSubnetStatus.Container:
                builder.AddComponentParameter(4, nameof(MudChip<>.Color), Color.Default);
                break;
            case EnumSubnetStatus.Active:
                builder.AddComponentParameter(4, nameof(MudChip<>.Color), Color.Primary);
                break;
            case EnumSubnetStatus.Reserved:
                builder.AddComponentParameter(4, nameof(MudChip<>.Color), Color.Warning);
                break;
            case EnumSubnetStatus.Deprecated:
                builder.AddComponentParameter(4, nameof(MudChip<>.Color), Color.Error);
                break;
        }
        builder.CloseComponent();
    };

    public static RenderFragment ContentMenu(Dictionary<string, WebModelMenu.MenuItem> items) => (builder) =>
    {
        builder.OpenComponent<WebModelMenu>(0);
        builder.AddComponentParameter(1, nameof(WebModelMenu.MenuItems), items);
        builder.CloseComponent();
    };

    public static string SwitcherENRU(this string str)
    {
        var s = "";
        for (var i = 0; i < str.Length; i++)
        {
            s += str[i] switch
            {
                'q' => "й",
                'w' => "ц",
                'e' => "у",
                'r' => "к",
                't' => "е",
                'y' => "н",
                'u' => "г",
                'i' => "ш",
                'o' => "щ",
                'p' => "з",
                '[' => "х",
                ']' => "ъ",
                'a' => "ф",
                's' => "ы",
                'd' => "в",
                'f' => "а",
                'g' => "п",
                'h' => "р",
                'j' => "о",
                'k' => "л",
                'l' => "д",
                ';' => "ж",
                '\'' => "э",
                'z' => "я",
                'x' => "ч",
                'c' => "с",
                'v' => "м",
                'b' => "и",
                'n' => "т",
                'm' => "ь",
                ',' => "б",
                '.' => "ю",
                '/' => ".",
                '`' => "ё",
                '@' => "\"",
                '#' => "№",
                '$' => ";",
                '^' => ":",
                '&' => "?",
                '|' => "/",
                'Q' => "Й",
                'W' => "Ц",
                'E' => "У",
                'R' => "К",
                'T' => "Е",
                'Y' => "Н",
                'U' => "Г",
                'I' => "Ш",
                'O' => "Щ",
                'P' => "З",
                '{' => "Х",
                '}' => "Ъ",
                'A' => "Ф",
                'S' => "Ы",
                'D' => "В",
                'F' => "А",
                'G' => "П",
                'H' => "Р",
                'J' => "О",
                'K' => "Л",
                'L' => "Д",
                ':' => "Ж",
                '"' => "Э",
                'Z' => "Я",
                'X' => "Ч",
                'C' => "С",
                'V' => "М",
                'B' => "И",
                'N' => "Т",
                'M' => "Ь",
                '<' => "Б",
                '>' => "Ю",
                _ => str[i],
            };
        }
        return s;
    }

    public static IEnumerable<long> Range(this (long start, long end) range)
    {
        var start = range.start;
        while (start <= range.end)
        {
            yield return start;
            start++;
        }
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

    /// <summary>
    /// Конвертировать IP адрес(строка) в целое число
    /// </summary>
    public static long? ConvertFromIpAddressStringToLong(this string? ipAddressString)
    {
        if (!IPAddress.TryParse(ipAddressString, out var ipAddress)) return null;
        byte[] bytes = ipAddress.GetAddressBytes();
        if (BitConverter.IsLittleEndian) Array.Reverse(bytes);
        return BitConverter.ToUInt32(bytes, 0);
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
    /// Получить свободные IP адреса из подсети
    /// </summary>
    public static IEnumerable<string> GetFreeIpAddresses(this Subnet subnet, WebDataService webData)
    {
        var occupied = webData.Ips.Select(ip => ip.Value).ToHashSet();
        var start = subnet.Start + 1;
        while (start < subnet.End)
        {
            if ((start % 256) == 0 || (start % 256) == 255)
            {
                start++;
                continue;
            }
            if (occupied.Contains(start))
            {
                start++;
                continue;
            }
            yield return start.ConvertFromLongToIpAddress().ToString();
            start++;
        }
    }

    public static async Task<bool> TryCopyToClipboardAsync(IJSRuntime js, string text)
    {
        try
        {
            await js.InvokeVoidAsync("clipboardCopy.copyText", text);
            return true;
        }
        catch (JSDisconnectedException) { return false; }
    }

    public static async Task ClipboardCopy(ISnackbar snack, IJSRuntime js, string text)
    {
        try
        {
            if (await TryCopyToClipboardAsync(js, text)) snack.Add(string.Format("Скопировано '{0}'.", text), Severity.Info);
        }
        catch (JSException ex) { snack.AddError(ex); }
    }

    public static Action NonRenderingEvent(Action callback) => new SyncReceiver(callback).Invoke;

    public static Action<T> NonRenderingEvent<T>(Action<T> callback) => new SyncReceiver<T>(callback).Invoke;

    public static Func<Task> NonRenderingEvent(Func<Task> callback) => new AsyncReceiver(callback).Invoke;

    public static Func<T, Task> NonRenderingEvent<T>(Func<T, Task> callback) => new AsyncReceiver<T>(callback).Invoke;

    private record SyncReceiver(Action Callback) : ReceiverBase { public void Invoke() => Callback(); }

    private record SyncReceiver<T>(Action<T> Callback) : ReceiverBase { public void Invoke(T arg) => Callback(arg); }

    private record AsyncReceiver(Func<Task> Callback) : ReceiverBase { public Task Invoke() => Callback(); }

    private record AsyncReceiver<T>(Func<T, Task> Callback) : ReceiverBase { public Task Invoke(T arg) => Callback(arg); }

    private record ReceiverBase : IHandleEvent { public Task HandleEventAsync(EventCallbackWorkItem item, object? arg) => item.InvokeAsync(arg); }

    public static string GetStatus(EnumTicketStatus status) => status switch
    {
        EnumTicketStatus.Create => "Создано",
        EnumTicketStatus.Project => "Проект",
        EnumTicketStatus.Open => "Открыто",
        EnumTicketStatus.InWork => "В работе",
        EnumTicketStatus.Completed => "Выполнено",
        EnumTicketStatus.NotCompleted => "Не выполнено",
        _ => "Неизвестно"
    };


    public static bool TryGetFirst<T>(this IEnumerable<T> sequence, Func<T, bool> predict, out T value)
    {
        value = sequence.FirstOrDefault(predict)!;
        return value != null;
    }

    public static void UpdateKey<TKey, TValue>(this Dictionary<TKey, TValue> dictionary, TKey oldKey, TKey newKey) where TKey : notnull
    {
        var value = dictionary[oldKey];
        dictionary.Remove(oldKey);
        dictionary.Add(newKey, value);
    }

    public static void AddError(this ISnackbar snack, Exception ex, Action<string>? action = null)
    {
        var message = ResultError.Parse(ex.Message).Message;
        snack.Add(message.ToMarkupMessage(), Severity.Error);
        action?.Invoke(message);
    }
}
