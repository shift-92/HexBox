using Common.Interfaces.Models;

namespace Common.Models.Hardware;

public interface IHardwareProfile : IModel
{
    HardwareMain Hardware { get; }
}
