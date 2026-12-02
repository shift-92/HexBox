namespace Common.Interfaces;

public interface IChildItSystem
{
    public Guid ItSystemId { get; set; }
    public ItSystem ItSystem { get; set; }
}