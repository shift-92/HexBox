namespace Common.Models.Sys;

public class CatalogCommand
{
    public Guid ActionId { get; set; }
    public Guid UserId { get; set; }
    public Guid RowId { get; set; }
    public required string ObjectType { get; set; }
    public EnumHistoryType Operation { get; set; }
    public required byte[] RequestHash { get; set; }
}
