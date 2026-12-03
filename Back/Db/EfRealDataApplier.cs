using Common.Ticket.Metadata;
using System.Text.Json;

namespace Back.Db;

public sealed class EfRealDataApplier(ModelRegistry registry)
{
    public async Task ApplyAsync(DataContext db, EditorState original, EditorState final, Guid ticketId, CancellationToken ct = default)
    {
        foreach (var key in original.Entities.Keys)
            if (!final.Entities.ContainsKey(key)) throw new InvalidOperationException($"В итоговом состоянии отсутствует строка {key}.");

        foreach (var finalRow in final.Entities.Values.OrderBy(x => x.Key.Type, StringComparer.Ordinal).ThenBy(x => x.Key.Id))
        {
            var key = finalRow.Key;
            var metadata = registry.Get(key.Type);

            original.Entities.TryGetValue(key, out var originalRow);

            // Добавили и затем удалили в сессии: с реальной БД ничего не делаем.
            if (originalRow is null && finalRow.IsDeleted) continue;

            EnsureMapped(db, metadata);

            var entity = await db.FindAsync(metadata.ClrType, [key.Id], ct);
            if (entity is Ip { TicketId: Guid owner } reserved)
            {
                if (owner != ticketId || originalRow != null || finalRow.IsDeleted)
                    throw new RealDataConflictException($"IP {reserved.Address} занят.");
                SetScalarProperties(metadata, finalRow, reserved);
                reserved.TicketId = null;
                continue;
            }

            // Удаление сессии имеет приоритет.
            if (finalRow.IsDeleted)
            {
                if (entity is ItSystemTeam link && originalRow is not null &&
                    (link.ItSystemId != originalRow.Properties[nameof(link.ItSystemId)].GetGuid() ||
                     link.TeamId != originalRow.Properties[nameof(link.TeamId)].GetGuid()))
                    throw new RealDataConflictException("Назначение команды изменилось после создания проекта.");
                if (entity is not null) db.Remove(entity);
                // Если кто-то уже удалил строку — желаемый результат достигнут.
                continue;
            }

            // Объект добавлен в сессии.
            if (originalRow is null)
            {
                if (entity is not null)
                {
                    // Коллизия идентичности — не обычный конфликт значения. Нельзя молча присвоить чужой объект с тем же Id.
                    throw new RealDataConflictException($"Добавляемый объект {key} уже существует в БД.");
                }

                AddNewEntity(db, metadata, finalRow);
                continue;
            }

            var changedProperties = metadata.Properties.Where(x => !PropertyValuesEqual(x.Value.PropertyType, originalRow.Properties[x.Key], finalRow.Properties[x.Key])).Select(x => x.Key).ToArray();

            // В сессии объект не меняли.
            if (changedProperties.Length == 0)
            {
                // Даже если его удалили из реальной БД: сессия его не меняла, значит не воскрешаем.
                continue;
            }

            // В сессии объект меняли, но реально его удалили.
            if (entity is null)
            {
                // Политика session-wins: воссоздать из final.
                AddNewEntity(db, metadata, finalRow);
                continue;
            }

            // Объект существует: меняем только поля дельты.
            foreach (var propertyName in changedProperties)
            {
                var property = metadata.Properties[propertyName];

                var value = JsonSerializer.Deserialize(finalRow.Properties[propertyName].GetRawText(), property.PropertyType, ChangeJson.Options);

                property.SetValue(entity, value);
            }
        }
    }

    private static bool PropertyValuesEqual(Type propertyType, JsonElement original, JsonElement final)
    {
        var originalValue = JsonSerializer.Deserialize(original.GetRawText(), propertyType, ChangeJson.Options);

        var finalValue = JsonSerializer.Deserialize(final.GetRawText(), propertyType, ChangeJson.Options);

        return Equals(originalValue, finalValue);
    }

    private static void AddNewEntity(DataContext db, ModelMetadata metadata, TicketEntityState row)
    {
        var entity = Activator.CreateInstance(metadata.ClrType) as IModel ?? throw new InvalidOperationException($"Не удалось создать {metadata.ClrType.FullName}.");

        entity.Id = row.Key.Id;

        ResetNavigations(db, metadata.ClrType, entity);
        SetScalarProperties(metadata, row, entity);

        db.Entry(entity).State = EntityState.Added;
    }

    private static void EnsureMapped(DataContext db, ModelMetadata metadata)
    {
        var efType = db.Model.FindEntityType(metadata.ClrType) ?? throw new InvalidOperationException($"{metadata.ClrType.Name} не является EF-сущностью. Для DTO требуется отдельный маппер.");

        var primaryKey = efType.FindPrimaryKey();

        if (primaryKey is null || primaryKey.Properties.Count != 1 || primaryKey.Properties[0].Name != nameof(IModel.Id) || primaryKey.Properties[0].ClrType != typeof(Guid)) throw new InvalidOperationException($"{metadata.ClrType.Name}: ожидается PK Guid Id.");

        foreach (var property in metadata.Properties.Values)
        {
            var efProperty = efType.FindProperty(property.Name) ?? throw new InvalidOperationException($"{metadata.ClrType.Name}.{property.Name} не является скалярным EF-свойством.");

            if (efProperty.ValueGenerated != Microsoft.EntityFrameworkCore.Metadata.ValueGenerated.Never) throw new InvalidOperationException($"{metadata.ClrType.Name}.{property.Name} генерируется БД. Исключите его из редактируемой истории.");
        }
    }

    private static void SetScalarProperties(ModelMetadata metadata, TicketEntityState source, object target)
    {
        foreach (var (name, property) in metadata.Properties)
        {
            var value = JsonSerializer.Deserialize(source.Properties[name].GetRawText(), property.PropertyType, ChangeJson.Options);

            property.SetValue(target, value);
        }
    }

    private static void ResetNavigations(DataContext db, Type clrType, object entity)
    {
        var efType = db.Model.FindEntityType(clrType)!;

        foreach (var navigation in efType.GetNavigations()) Reset(navigation.Name, navigation.PropertyInfo, navigation.IsCollection, entity);

        foreach (var navigation in efType.GetSkipNavigations()) Reset(navigation.Name, navigation.PropertyInfo, navigation.IsCollection, entity);
    }

    private static void Reset(string name, System.Reflection.PropertyInfo? property, bool isCollection, object entity)
    {
        if (property is null) throw new InvalidOperationException($"Навигация {name}: в этой реализации требуется CLR-свойство.");

        if (isCollection)
        {
            if (property.GetValue(entity) is System.Collections.IList list)
            {
                list.Clear();
                return;
            }

            if (property.GetValue(entity) is not null) throw new InvalidOperationException($"Коллекция {name} должна реализовывать IList.");

            return;
        }

        if (property.SetMethod is null)
        {
            if (property.GetValue(entity) is not null) throw new InvalidOperationException($"Навигация {name} должна иметь setter.");

            return;
        }

        property.SetValue(entity, null);
    }
}
