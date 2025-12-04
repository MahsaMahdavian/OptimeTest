using OptimeTest.Models;

namespace OptimeTest.Services;

public interface IFuelProcessor
{
    IEnumerable<(DateTime Timestamp, double Voltage, double FuelLiter)> Process(ImportedData data);
}
