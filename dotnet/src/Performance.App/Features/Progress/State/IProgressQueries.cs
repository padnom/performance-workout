namespace Performance.App.Features.Progress.State;

/// <summary>Reads the Progress page's view from the application layer.</summary>
public interface IProgressQueries
{
    Task<ProgressView> LoadAsync(ProgressFilter filter, CancellationToken cancellationToken = default);
}
