namespace Back.Models;

public class Parameter
{
    public HttpContext HttpContext { get; set; } = null!;
    public DataContext Context { get; set; } = null!;
    public ActiveDirectoryService ActiveDirectory { get; set; } = null!;

    public Guid? UserId { get; set; }
    public Guid? ReservationTicketId { get; init; }
    public bool IsCatalogCommand { get; set; }
    public bool IsPassportSchemaChange { get; init; }
}
