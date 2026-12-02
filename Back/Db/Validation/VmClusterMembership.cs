using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace Back.Db.Validation;

internal static class VmClusterMembership
{
    internal const string DifferentSystems = "ВМ и кластер должны принадлежать одной ИТ-системе.";

    public static bool AffectsMembership(EntityEntry entry) => entry.Entity switch
    {
        Vm => entry.State == EntityState.Added || entry.State == EntityState.Modified &&
            (entry.Property(nameof(Vm.ItSystemId)).IsModified || entry.Property(nameof(Vm.ClusterId)).IsModified),
        Cluster => entry.State == EntityState.Added || entry.State == EntityState.Modified && entry.Property(nameof(Cluster.ItSystemId)).IsModified,
        _ => false
    };

    // Вызывается в транзакции Serializable: назначение ВМ и перенос пустого кластера должны видеть друг друга.
    public static async Task ValidateAsync(DataContext db, IReadOnlyList<EntityEntry> changes)
    {
        var clusterChanges = changes.Where(e => e.Entity is Cluster).ToDictionary(e => ((Cluster)e.Entity).Id);
        var vmChanges = changes.Where(e => e.Entity is Vm).ToArray();
        var editedVmIds = vmChanges.Where(e => e.State == EntityState.Modified).Select(e => ((Vm)e.Entity).Id).ToArray();
        var storedVms = await db.Set<Vm>().Where(vm => editedVmIds.Contains(vm.Id))
            .Select(vm => new { vm.Id, vm.ItSystemId, vm.ClusterId }).ToDictionaryAsync(vm => vm.Id);

        var assignments = new List<(Guid ClusterId, Guid ItSystemId)>();
        foreach (var entry in vmChanges)
        {
            var vm = (Vm)entry.Entity;
            var clusterId = vm.ClusterId;
            var systemId = vm.ItSystemId;
            if (storedVms.TryGetValue(vm.Id, out var stored))
            {
                if (!entry.Property(nameof(Vm.ClusterId)).IsModified) clusterId = stored.ClusterId;
                if (!entry.Property(nameof(Vm.ItSystemId)).IsModified) systemId = stored.ItSystemId;
                if (stored.ClusterId.HasValue && systemId != stored.ItSystemId)
                    throw Invalid(Vm.OBJECT_TYPE, nameof(Vm.ItSystemId), "Перед сменой ИТ-системы отвяжите ВМ от кластера.");
            }
            if (clusterId.HasValue) assignments.Add((clusterId.Value, systemId));
        }

        var clusterIds = assignments.Select(a => a.ClusterId).Union(clusterChanges.Keys).ToArray();
        var systems = await db.Set<Cluster>().Where(c => clusterIds.Contains(c.Id))
            .Select(c => new { c.Id, c.ItSystemId }).ToDictionaryAsync(c => c.Id, c => c.ItSystemId);
        var movedClusters = new List<Guid>();
        foreach (var (id, entry) in clusterChanges)
        {
            var systemId = ((Cluster)entry.Entity).ItSystemId;
            if (systems.TryGetValue(id, out var stored) && stored != systemId) movedClusters.Add(id);
            systems[id] = systemId;
        }
        if (movedClusters.Count > 0 && await db.Set<Vm>().AnyAsync(vm => vm.ClusterId.HasValue && movedClusters.Contains(vm.ClusterId.Value)))
            throw Invalid(Cluster.OBJECT_TYPE, nameof(Cluster.ItSystemId), "Нельзя сменить ИТ-систему кластера, пока к нему привязаны ВМ.");
        if (assignments.Any(a => !systems.TryGetValue(a.ClusterId, out var systemId) || systemId != a.ItSystemId))
            throw Invalid(Vm.OBJECT_TYPE, nameof(Vm.ClusterId), DifferentSystems);
    }

    private static Extensions.ValidationException Invalid(string type, string field, string message) =>
        new([new ValidationError { Field = $"{type}.{field}", Message = message }]);
}
