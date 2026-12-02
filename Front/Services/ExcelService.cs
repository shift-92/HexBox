using ClosedXML.Excel;
using Front.Models;
using Common.Interfaces.Models;
using Front.UniversalTables.Models;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.JSInterop;
using System.Reflection;

namespace Front.Services;

public class ExcelService(WebDataService webData, LayoutService layout, BackService back, IJSRuntime js)
{
    public const string CONTENT_TYPE_EXCEL = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    public delegate void CurrentExcelItemHandler(string name);

    public event CurrentExcelItemHandler? CurrentExcelItem;

    /// <summary>
    /// Импортировать как в Базе данных
    /// </summary>
    /// <param name="file"></param>
    /// <param name="webTypes"></param>
    /// <returns></returns>
    public async Task<bool> ImportDb(IBrowserFile file, params string[] webTypes)
    {
        if (!file.ContentType.Equals(CONTENT_TYPE_EXCEL)) throw new Exception("Формат для импорта не поддерживается.");
        using var ms = new MemoryStream();
        await file.OpenReadStream(file.Size).CopyToAsync(ms);
        using var workbook = new XLWorkbook(ms);
        try
        {
            foreach (var data in webData.GetData().Where(x => (webTypes.Length == 0 || webTypes.Contains(x.Key)) && !x.Value.DisabledExport).OrderBy(x => x.Value.Order))
            {
                if (workbook.TryGetWorksheet(data.Key, out var worksheet))
                {
                    var properties = data.Value.ProjectedProperties;
                    var titles = worksheet.Row(1).Cells();
                    Dictionary<string, int> columns = [];
                    foreach (var property in properties)
                    {
                        var cells = titles.Where(x => property.Name.Equals(x.Value.ToString())).ToArray();
                        if (cells.Length == 0) throw new Exception(string.Format("Не найдена колонка '{0}'.", property.Name));
                        if (cells.Length > 1) throw new Exception(string.Format("Несколько колонок с одним именем '{0}'.", property.Name));
                        columns.Add(property.Name, cells.First().Address.ColumnNumber);
                    }
                    var title = columns[nameof(IModel.Id)];
                    var rowCount = worksheet.LastRowUsed()!.RowNumber();
                    var row = 2;
                    while (row <= rowCount)
                    {
                        try
                        {
                            CurrentExcelItem?.Invoke(string.Format("{0} {1}", data.Value.DisplayName, worksheet.Cell(row, title).Value.ToString().Trim()));
                            Dictionary<string, object?> item = [];
                            foreach (var property in properties)
                            {
                                var value = GetCellValue(worksheet.Cell(row, columns[property.Name]).Value.ToString().Trim(), property);
                                item.Add(property.Name, value);
                            }
                            await back.AddOrUpdate(data.Key, item.JsonSerialize());
                            worksheet.Row(row).Delete();
                            rowCount--;
                        }
                        catch (Exception ex)
                        {
                            worksheet.Row(row).Style.Fill.BackgroundColor = XLColor.NoColor;
                            worksheet.Row(row).DeleteComments();
                            var error = ResultError.Parse(ex.Message);
                            var showRowError = error.Errors.Length == 0;
                            foreach (var field in error.Errors)
                            {
                                if (string.IsNullOrEmpty(field.Field) || !columns.TryGetValue(field.Field, out var column))
                                {
                                    showRowError = true;
                                    continue;
                                }
                                var cell = worksheet.Cell(row, column);
                                cell.Style.Fill.BackgroundColor = XLColor.Yellow;
                                cell.GetComment().AddText(field.Message);
                                cell.GetComment().Style.Size.SetAutomaticSize();
                            }
                            if (showRowError)
                            {
                                worksheet.Row(row).Style.Fill.BackgroundColor = XLColor.Yellow;
                                worksheet.Cell(row, 1).GetComment().AddText(error.Message);
                                worksheet.Cell(row, 1).GetComment().Style.Size.SetAutomaticSize();
                            }
                            row++;
                        }
                    }
                    if (row == 2) worksheet.Delete();
                }
            }
            return workbook.Worksheets.Count == 0;
        }
        finally
        {
            if (workbook.Worksheets.Count > 0) await DownloadAsync(workbook, "cmdb.xlsx");
        }
    }

    /// <summary>
    /// Экспортировать как в Базе данных
    /// </summary>
    /// <param name="webTypes"></param>
    /// <returns></returns>
    public async Task ExportDb(params string[] webTypes)
    {
        using var workbook = new XLWorkbook();
        foreach (var data in webData.GetData().Where(x => (webTypes.Length == 0 || webTypes.Contains(x.Key)) && !x.Value.DisabledExport).OrderBy(x => x.Value.Order))
        {
            CurrentExcelItem?.Invoke(string.Format("{0}", data.Value.DisplayName));
            var worksheet = workbook.AddWorksheet(data.Key, 0);
            var items = data.Value.Rows;
            var properties = data.Value.ProjectedProperties;
            var column = 1;
            var row = 2;
            foreach (var item in items)
            {
                column = 1;
                foreach (var property in properties)
                {
                    worksheet.Cell(row, column).SetValue(SetCellValue(item, property));
                    column++;
                }
                row++;
            }
            column = 1;
            foreach (var property in properties)
            {
                worksheet.Cell(1, column).SetValue(property.Name);
                worksheet.Column(column).AdjustToContents(5d, 50d);
                column++;
            }
            var range = worksheet.Range(worksheet.FirstCellUsed().Address, worksheet.LastCellUsed().Address);
            var table = range.CreateTable();
            table.Theme = layout.CurrentPaletteScheme == "#0989c2" ? XLTableTheme.TableStyleMedium2 : layout.CurrentPaletteScheme == "#c7e0b8" ? XLTableTheme.TableStyleMedium4 : XLTableTheme.TableStyleLight1;
        }
        await DownloadAsync(workbook, "cmdb.xlsx");
    }

    public async Task ExportTableAsync(TableExport export)
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.AddWorksheet(export.ObjectType);
        var headers = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < export.Columns.Count; i++)
        {
            // Excel requires unique table field names of at most 255 characters.
            var title = export.Columns[i].Title;
            if (string.IsNullOrWhiteSpace(title)) title = $"Столбец {i + 1}";
            var header = title[..Math.Min(title.Length, 255)];
            for (var n = 2; !headers.Add(header); n++)
            {
                var suffix = $" ({n})";
                header = title[..Math.Min(title.Length, 255 - suffix.Length)] + suffix;
            }
            sheet.Cell(1, i + 1).Value = header;
        }
        sheet.SheetView.FreezeRows(1);

        var rowNumber = 1;
        foreach (var row in export.Rows)
        {
            rowNumber++;
            for (var i = 0; i < row.Length; i++)
            {
                var cell = sheet.Cell(rowNumber, i + 1);
                var value = row[i];
                if (value is DateOnly date)
                {
                    cell.Value = date.ToDateTime(TimeOnly.MinValue);
                    cell.Style.DateFormat.Format = "yyyy-mm-dd";
                }
                else
                {
                    cell.Value = XLCellValue.FromObject(value);
                    if (value is DateTime) cell.Style.DateFormat.Format = "yyyy-mm-dd hh:mm";
                }
            }
        }
        var lastRow = Math.Max(2, rowNumber);
        sheet.Range(1, 1, lastRow, export.Columns.Count).CreateTable();
        sheet.Columns(1, export.Columns.Count).AdjustToContents(5d, 100d);

        IXLWorksheet? lists = null;
        for (var i = 0; i < export.Columns.Count; i++)
        {
            if (export.Columns[i].Choices is not { Count: > 0 } choices) continue;
            lists ??= workbook.AddWorksheet(sheet.Name.Equals("Справочники", StringComparison.OrdinalIgnoreCase) ? "Списки" : "Справочники");
            var column = i + 1;
            for (var j = 0; j < choices.Count; j++)
                lists.Cell(j + 1, column).Value = choices[j];
            var name = $"Choices_{column}";
            workbook.DefinedNames.Add(name, lists.Range(1, column, choices.Count, column));
            sheet.Range(2, column, lastRow, column).CreateDataValidation().List(name, true);
        }
        lists?.Hide();
        await DownloadAsync(workbook, export.ObjectType + ".xlsx");
    }

    private async Task DownloadAsync(XLWorkbook workbook, string fileName)
    {
        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        try { await js.InvokeVoidAsync("saveAsFile", fileName, Convert.ToBase64String(stream.ToArray())); }
        catch (JSException ex) { throw new InvalidOperationException($"Не удалось передать файл «{fileName}» в браузер.", ex); }
    }

    private static XLCellValue SetCellValue(object item, PropertyInfo property)
    {
        return property.PropertyType switch
        {
            Type t when t.IsEnum => property?.GetValue(item)?.ToString(),
            Type t when t == typeof(string) => (string?)property?.GetValue(item),
            Type t when t == typeof(int) => (int)property?.GetValue(item)!,
            Type t when t == typeof(int?) => (int?)property?.GetValue(item),
            Type t when t == typeof(long) => (long)property?.GetValue(item)!,
            Type t when t == typeof(long?) => (long?)property?.GetValue(item),
            Type t when t == typeof(decimal) => (decimal)property?.GetValue(item)!,
            Type t when t == typeof(decimal?) => (decimal?)property?.GetValue(item),
            Type t when t == typeof(Guid) => ((Guid)property?.GetValue(item)!).ToString(),
            Type t when t == typeof(Guid?) => ((Guid?)property?.GetValue(item))?.ToString(),
            Type t when t == typeof(DateTime) => (DateTime)property?.GetValue(item)!,
            Type t when t == typeof(DateTime?) => (DateTime?)property?.GetValue(item),
            Type t when t == typeof(DateOnly) => ((DateOnly)property?.GetValue(item)!).ToDateTime(new()),
            Type t when t == typeof(DateOnly?) => ((DateOnly?)property?.GetValue(item))?.ToDateTime(new()),
            Type t when t == typeof(bool) => (bool)property?.GetValue(item)! ? "Да" : "Нет",
            Type t when t == typeof(bool?) => property?.GetValue(item) == null ? string.Empty : (bool)property?.GetValue(item)! ? "Да" : "Нет",
            _ => throw new Exception(string.Format("Данный тип не поддерживается: {0}", property.PropertyType))
        };
    }

    public object? GetCellValue(string cellValue, PropertyInfo property)
    {
        return property.PropertyType switch
        {
            Type t when t.IsEnum => Enum.Parse(t, cellValue, true),
            Type t when t == typeof(int) => int.Parse(cellValue),
            Type t when t == typeof(int?) => string.IsNullOrWhiteSpace(cellValue) ? null : int.Parse(cellValue),
            Type t when t == typeof(long) => long.Parse(cellValue),
            Type t when t == typeof(long?) => string.IsNullOrWhiteSpace(cellValue) ? null : long.Parse(cellValue),
            Type t when t == typeof(decimal) => decimal.Parse(cellValue),
            Type t when t == typeof(decimal?) => string.IsNullOrWhiteSpace(cellValue) ? null : decimal.Parse(cellValue),
            Type t when t == typeof(Guid) => Guid.Parse(cellValue),
            Type t when t == typeof(Guid?) => string.IsNullOrWhiteSpace(cellValue) ? null : Guid.Parse(cellValue),
            Type t when t == typeof(DateTime) => DateTime.Parse(cellValue),
            Type t when t == typeof(DateTime?) => string.IsNullOrWhiteSpace(cellValue) ? null : DateTime.Parse(cellValue),
            Type t when t == typeof(DateOnly) => DateOnly.FromDateTime(DateTime.Parse(cellValue)),
            Type t when t == typeof(DateOnly?) => string.IsNullOrWhiteSpace(cellValue) ? null : DateOnly.FromDateTime(DateTime.Parse(cellValue)),
            Type t when t == typeof(bool) => cellValue.Equals("Да"),
            Type t when t == typeof(bool?) => string.IsNullOrWhiteSpace(cellValue) ? null : cellValue.Equals("Да"),
            Type t when t == typeof(string) => string.IsNullOrWhiteSpace(cellValue) && IsStringNullable(property) ? null : cellValue,
            _ => throw new Exception(new ResultError { Errors = [new(property.Name, $"Не удалось конвертировать в тип '{property.PropertyType.Name}'.")] }.JsonSerialize()),
        };
    }

    private static bool IsStringNullable(PropertyInfo property)
    {
        var context = new NullabilityInfoContext();
        var nullabilityInfo = context.Create(property);
        if (nullabilityInfo.WriteState == NullabilityState.Nullable) return true;
        return false;
    }
}
