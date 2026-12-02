using System.Data;
using System.Security.Cryptography;

namespace Back.Services;

public sealed class PassportSchemaFiles(IConfiguration configuration, IDbContextFactory<DataContext> contexts, ILogger<PassportSchemaFiles> logger)
{
    private readonly string _root = Path.Combine(configuration.GetValue<string>("FileStorage")
        ?? throw new InvalidOperationException("Не найден FileStorage."), "it_systems");

    internal static string? FileName(PassportSchemaChange change)
    {
        if (change.ActionId == Guid.Empty) throw new ChangeValidationException("Не указан идентификатор изменения схемы.");
        if (change.Image is not { } bytes) return null;
        var type = PassportSchemaImage.MediaType(bytes);
        if (type is null || bytes.Length > PassportSchemaImage.MaxBytes)
            throw new ChangeValidationException("Выберите изображение PNG или JPEG размером до 5 МиБ.");
        return $"{change.ActionId:N}-{Convert.ToHexString(SHA256.HashData(bytes))}.{(type == "image/png" ? "png" : "jpg")}";
    }

    internal static string? SnapshotName(EditorState state, Guid id) =>
        state.Entities.TryGetValue(new(ItSystem.OBJECT_TYPE, id), out var row) &&
        row.Properties.TryGetValue(nameof(ItSystem.Schema), out var value) ? value.GetString() : null;

    private static bool SafeName(string? name) => !string.IsNullOrEmpty(name) && name.IndexOfAny(Path.GetInvalidFileNameChars()) < 0 &&
        Path.GetExtension(name).ToLowerInvariant() is ".png" or ".jpg" or ".jpeg";

    private static bool Managed(string name) => SafeName(name) && Path.GetFileNameWithoutExtension(name) is { Length: 97 } stem &&
        stem[32] == '-' && Guid.TryParseExact(stem[..32], "N", out _) && stem[33..].All(Uri.IsHexDigit);

    private string Folder(Guid id) => Path.Combine(_root, id.ToString("N"));
    private string FilePath(Guid id, string name) => Path.Combine(Managed(name) ? Folder(id) : _root, name);

    internal bool Exists(Guid id, string name) => SafeName(name) && File.Exists(FilePath(id, name));

    internal async Task<PassportSchemaImage> ReadAsync(Guid id, string? name, bool closed, CancellationToken ct)
    {
        if (!SafeName(name)) return new(name, null);
        try
        {
            await using var stream = new FileStream(FilePath(id, name!), FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
            if (stream.Length > PassportSchemaImage.MaxBytes) return new(name, null);
            var bytes = new byte[(int)stream.Length];
            await stream.ReadExactlyAsync(bytes, ct);
            var type = PassportSchemaImage.MediaType(bytes);
            return new(name, type is null ? null : $"data:{type};base64,{Convert.ToBase64String(bytes)}");
        }
        catch (FileNotFoundException) { return new(name, null, Deleted: closed); }
        catch (DirectoryNotFoundException) { return new(name, null, Deleted: closed); }
    }

    // Вызывается под блокировкой строки паспорта или активной заявки до фиксации ссылки в БД.
    internal async Task WriteAsync(Guid id, string name, byte[] bytes, CancellationToken ct)
    {
        var folder = Directory.CreateDirectory(Folder(id)).FullName;
        var target = Path.Combine(folder, name);
        if (File.Exists(target)) return;
        var temporary = Path.Combine(folder, $"{Guid.NewGuid():N}.tmp");
        try
        {
            await File.WriteAllBytesAsync(temporary, bytes, ct);
            try { File.Move(temporary, target); }
            catch (IOException) when (File.Exists(target)) { /* Та же команда уже записала этот файл. */ }
        }
        finally { File.Delete(temporary); }
    }

    internal void PruneFolder(Guid id, string? current)
    {
        if (!Directory.Exists(Folder(id))) return;
        foreach (var file in Directory.EnumerateFiles(Folder(id)))
        {
            var name = Path.GetFileName(file);
            if (string.Equals(name, current, StringComparison.OrdinalIgnoreCase)) continue;
            if (Managed(name) || Path.GetExtension(name) == ".tmp" && Guid.TryParseExact(Path.GetFileNameWithoutExtension(name), "N", out _))
                File.Delete(file);
        }
    }

    // После commit заново читаем реальный паспорт: отказ, отмена и успешное закрытие
    // могут оставить в нём разные файлы. Новая заявка могла уже открыться.
    internal async Task PruneAsync(Guid id)
    {
        try
        {
            if (!Directory.Exists(_root)) return;
            await using var db = await contexts.CreateDbContextAsync();
            await db.TransactionAsync(async () =>
            {
                var active = db.Set<Ticket>().Where(t => t.MainObjectType == ItSystem.OBJECT_TYPE &&
                    t.Status != EnumTicketStatus.Completed && t.Status != EnumTicketStatus.NotCompleted);
                if (await active.AnyAsync(t => t.MainObjectKey == id)) return;
                var current = await db.Set<ItSystem>().FromSql(
                    $"SELECT * FROM [it_system].[it_systems] WITH (UPDLOCK, HOLDLOCK) WHERE [id] = {id}")
                    .Select(s => s.Schema).SingleOrDefaultAsync();
                PruneFolder(id, current);

                // Старые схемы лежали прямо в it_systems и могли использоваться несколькими паспортами.
                if (!Directory.EnumerateFiles(_root).Any()) return;
                var previous = await db.Set<ItSystem>().TemporalAll().Where(s => s.Id == id && s.Schema != null)
                    .Select(s => s.Schema!).Distinct().ToListAsync();
                var legacy = previous.Concat(Directory.EnumerateFiles(_root, $"*{id:D}.*").Select(path => Path.GetFileName(path)))
                    .Where(name => SafeName(name) && !Managed(name) && File.Exists(Path.Combine(_root, name)))
                    .ToHashSet(StringComparer.OrdinalIgnoreCase);
                legacy.Remove(current ?? "");
                if (legacy.Count == 0) return;
                var names = legacy.ToArray();
                legacy.ExceptWith(await db.Set<ItSystem>().Where(s => s.Schema != null && names.Contains(s.Schema))
                    .Select(s => s.Schema!).ToListAsync());
                if (legacy.Count == 0) return;
                foreach (var ticket in await active.Select(t => new { t.MainObjectKey, t.OriginalJson, t.CurrentJson }).ToListAsync())
                {
                    legacy.Remove(SnapshotName(StateJson.Deserialize(ticket.OriginalJson), ticket.MainObjectKey) ?? "");
                    legacy.Remove(SnapshotName(StateJson.Deserialize(ticket.CurrentJson), ticket.MainObjectKey) ?? "");
                }
                foreach (var name in legacy) File.Delete(Path.Combine(_root, name));
            }, IsolationLevel.Serializable);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Не удалось очистить файлы схемы ИТ-системы {SystemId}", id);
        }
    }
}
