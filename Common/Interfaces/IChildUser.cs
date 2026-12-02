namespace Common.Interfaces;

public interface IChildUser
{
    public Guid UserId { get; set; }
    public User User { get; set; }
}