using System.Net;

namespace Back.Db;

internal static class TicketIpReservations
{
    // A reserved value belongs to the ticket until it closes, including after delete or rollback.
    public static async Task ReserveAsync(DataContext db, Guid ticketId, EditorState original, EditorState final, IEnumerable<EntityKey> changed)
    {
        var keys = changed.Where(k => k.Type == Ip.OBJECT_TYPE && !final.Entities[k].IsDeleted).Distinct().ToArray();
        if (keys.Length == 0) return;
        var addresses = final.Entities.Values.Where(r => r.Key.Type == Ip.OBJECT_TYPE && !r.IsDeleted)
            .ToLookup(r => r.Properties[nameof(Ip.Address)].GetString());
        foreach (var key in keys)
        {
            var row = final.Entities[key];
            var address = row.Properties[nameof(Ip.Address)].GetString();
            if (!IPAddress.TryParse(address, out var parsed) || parsed.AddressFamily != System.Net.Sockets.AddressFamily.InterNetwork || parsed.ToString() != address)
                throw new ChangeValidationException("Укажите IPv4-адрес в формате 192.168.1.1.");
            if (addresses[address].Count() > 1) throw new RealDataConflictException($"Адрес {address} уже выбран в заявке.");
            var existingRow = original.Entities.ContainsKey(key);
            var primary = await db.Set<Ip>().FindAsync(key.Id);
            if (!existingRow && primary != null && primary.TicketId != ticketId)
                throw new RealDataConflictException("Строка IP с этим идентификатором уже существует.");
            var value = parsed.ConvertFromIpAddressToLong();
            var occupied = await db.Set<Ip>().SingleOrDefaultAsync(ip => ip.Value == value);
            if (occupied != null)
            {
                if (occupied.TicketId == ticketId && (occupied.Id == key.Id || !final.Entities.ContainsKey(new(Ip.OBJECT_TYPE, occupied.Id)))) continue;
                if (existingRow && occupied.TicketId == null && occupied.Id == key.Id) continue;
                throw new RealDataConflictException($"Адрес {address} уже занят.");
            }
            // For a replacement keep the original entity Id and all rule references in the snapshot.
            if (!await db.Set<Subnet>().AnyAsync(s => s.Start < value && value < s.End && s.Status == EnumSubnetStatus.Active))
                throw new ChangeValidationException($"Адрес {address} не входит в активную подсеть.");
            var typeId = row.Properties[nameof(Ip.TypeId)].GetGuid();
            if (!await db.Set<IpType>().AnyAsync(t => t.Id == typeId))
                throw new ChangeValidationException("Тип IP не найден.");
            var reservationId = !existingRow && primary == null ? key.Id : Guid.NewGuid();
            db.Add(new Ip { Id = reservationId, Address = address, Value = value, TypeId = typeId, TicketId = ticketId });
        }
    }

    public static async Task<List<Ip>> GetUnusedAsync(DataContext db, Guid ticketId, EditorState original, EditorState final)
    {
        var reservations = await db.Set<Ip>().Where(ip => ip.TicketId == ticketId).ToListAsync();
        return reservations.Where(ip =>
        {
            var key = new EntityKey(Ip.OBJECT_TYPE, ip.Id);
            return original.Entities.ContainsKey(key) || !final.Entities.TryGetValue(key, out var row)
                || row.IsDeleted;
        }).ToList();
    }
}
