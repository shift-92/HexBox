namespace Common.Interfaces.Models;

public interface IModel
{
    Guid Id { get; set; }

    public abstract string GetObjectType();
    public abstract string GetObjectName();
    public string GetTitle() => GetObjectName();
    public abstract string ToString();
    public abstract string ToDescription();
}