using Performance.Application.Common.Functional;

namespace Performance.Application.Common.Persistence;

public sealed class PerformanceStore(IPerformanceDataRepository repository) : IPerformanceStore
{
    private readonly SemaphoreSlim _lock = new(1, 1);

    public PerformanceData Data { get; private set; } = new();
    public bool IsInitialized { get; private set; }
    public event Action<PerformanceData>? DataChanged;

    public Task InitializeAsync(CancellationToken cancellationToken = default) => LoadAsync(false, cancellationToken);
    public Task ReloadAsync(CancellationToken cancellationToken = default) => LoadAsync(true, cancellationToken);

    public async Task<Result<Unit>> MutateAsync(Func<PerformanceData, Result<PerformanceData>> mutation, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(mutation);
        await _lock.WaitAsync(cancellationToken);
        try { return await PersistAsync(mutation, cancellationToken); }
        catch (IOException) { return Errors.PersistenceFailed; }
        catch (UnauthorizedAccessException) { return Errors.PersistenceFailed; }
        finally { _lock.Release(); }
    }

    private async Task<Result<Unit>> PersistAsync(Func<PerformanceData, Result<PerformanceData>> mutation, CancellationToken cancellationToken)
    {
        await LoadCoreAsync(false, cancellationToken);
        var current = Data;
        var change = mutation(current);
        if (change.IsFailure) return change.Match(_ => Result.Success(), Result.Failure<Unit>);
        var next = change.Match(data => data, _ => current);
        if (ReferenceEquals(next, current)) return Unit.Default;
        await repository.SaveAsync(next, cancellationToken);
        Data = next;
        Publish();
        return Unit.Default;
    }

    private async Task LoadAsync(bool reload, CancellationToken cancellationToken)
    {
        await _lock.WaitAsync(cancellationToken);
        try { await LoadCoreAsync(reload, cancellationToken); }
        finally { _lock.Release(); }
    }

    private async Task LoadCoreAsync(bool reload, CancellationToken cancellationToken)
    {
        if (IsInitialized && !reload) return;
        Data = await repository.LoadAsync(cancellationToken);
        IsInitialized = true;
        Publish();
    }

    private void Publish()
    {
        if (DataChanged is not { } observers) return;
        foreach (Action<PerformanceData> observer in observers.GetInvocationList())
        {
            try { observer(Data); }
            catch (Exception exception) { System.Diagnostics.Trace.TraceError("Workout observer failed: {0}", exception.GetType().Name); }
        }
    }
}
