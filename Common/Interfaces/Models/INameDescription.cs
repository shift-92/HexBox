namespace Common.Interfaces.Models;

public interface INameDescription : IName
{
    public string? Description { get; set; }
}