using Performance.Application.Common.Functional;

namespace Performance.Application.Common.Persistence;

/// <summary>
/// The single source of truth for the app's data: loads it once, serialises mutations, saves them and
/// notifies observers. Features never touch the repository directly; they hand the store a pure function.
/// </summary>
public interface IPerformanceStore
{
    PerformanceData Data { get; }
    bool IsInitialized { get; }
    event Action<PerformanceData>? DataChanged;

    Task InitializeAsync(CancellationToken cancellationToken = default);
    Task ReloadAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Applies <paramref name="mutation"/> to the current data under a lock. A failure, or a result that is the
    /// same instance as the current data, saves nothing. A save that fails with an I/O error yields
    /// <see cref="Errors.PersistenceFailed"/>.
    /// </summary>
    Task<Result<Unit>> MutateAsync(Func<PerformanceData, Result<PerformanceData>> mutation, CancellationToken cancellationToken = default);
}
