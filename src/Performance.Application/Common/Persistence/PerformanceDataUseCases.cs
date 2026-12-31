namespace Performance.Application.Common.Persistence;

public sealed class LoadPerformanceDataUseCase(IPerformanceDataRepository repository)
{
    public ValueTask<PerformanceData> ExecuteAsync(CancellationToken cancellationToken = default) => repository.LoadAsync(cancellationToken);
}

public sealed class SavePerformanceDataUseCase(IPerformanceDataRepository repository)
{
    public ValueTask ExecuteAsync(PerformanceData data, CancellationToken cancellationToken = default) => repository.SaveAsync(data, cancellationToken);
}
