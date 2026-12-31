namespace Performance.Application.Common.Persistence;

public interface IPerformanceDataRepository
{
    ValueTask<PerformanceData> LoadAsync(CancellationToken cancellationToken = default);
    ValueTask SaveAsync(PerformanceData data, CancellationToken cancellationToken = default);
}
