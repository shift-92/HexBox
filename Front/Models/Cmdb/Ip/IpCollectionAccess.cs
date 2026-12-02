using IpModel = Common.Models.Ip.Ip;
using Common.Models.Ip;
using Front.Services;
using Front.UniversalTables.Models;
using Front.UniversalTables.Services;

namespace Front.Models.Cmdb.Ip;

internal readonly struct IpCollectionAccess(ITableDataSource data, CurrentUserService user, MetaDataService.Meta? meta, string parentField)
{
    private bool Ticket => data.Context.Mode == TableMode.Ticket;
    internal bool CanRead(string field) => Ticket ? data.CanReadField(typeof(IpModel), field) :
        user.IsAccess(meta?.Fields.FirstOrDefault(f => f.Name == field), EnumLevelAccess.Read);
    private bool CanWrite(string field) => CanRead(field) && user.IsAccess(meta?.Fields.FirstOrDefault(f => f.Name == field),
        Ticket ? EnumLevelAccess.TicketWrite : EnumLevelAccess.Write);
    private bool Allows(EnumLevelAccess level) => user.IsAccess(meta, Ticket ? EnumLevelAccess.TicketWrite : level);
    private bool CanReadAssignment => CanRead(parentField) && CanRead(nameof(IpModel.Address));
    private bool CanReadSubnets => !data.Context.IsCatalog || (data.CanReadField(typeof(Subnet), nameof(Subnet.Mask)) &&
        data.CanReadField(typeof(Subnet), nameof(Subnet.Start)) && data.CanReadField(typeof(Subnet), nameof(Subnet.End)) &&
        data.CanReadField(typeof(Subnet), nameof(Subnet.Status)));

    internal bool CanAdd => CanReadAssignment && Allows(EnumLevelAccess.Add) && CanWrite(parentField) && CanWrite(nameof(IpModel.TypeId)) &&
        CanWrite(nameof(IpModel.Address)) && CanReadSubnets && data.CanReadCollectionField(typeof(IpType), nameof(IpType.Name));
    internal bool CanReplace => CanReadAssignment && Allows(EnumLevelAccess.Write) && CanWrite(nameof(IpModel.Address)) &&
        (data.Context.IsCatalog ? CanReadSubnets : CanWrite(nameof(IpModel.TypeId)) && data.CanReadCollectionField(typeof(IpType), nameof(IpType.Name)));
    internal bool CanRemove => CanReadAssignment && Allows(EnumLevelAccess.Remove);
    internal bool CanChange(IEnumerable<IpModel> assigned)
    {
        if (CanAdd) return true;
        if (CanRemove) return assigned.Any(); // В заявке удалённый IP можно восстановить.
        if (!CanReplace) return false;
        foreach (var ip in assigned)
            if (!Ticket || !data.GetRowState(new(IpModel.OBJECT_TYPE, ip.Id)).IsDeleted) return true;
        return false;
    }
}
