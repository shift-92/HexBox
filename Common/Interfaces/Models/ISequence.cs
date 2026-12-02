namespace Common.Interfaces.Models;

public interface ISequence
{
    public long SequenceId { get; set; }

    public const string SEQUENCE = "sequence_id";
}