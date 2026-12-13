namespace Performance.App.Features.Programs.State;

/// <summary>What the programs page needs from the application (adapter over the clients).</summary>
public interface IProgramsGateway
{
    Task<ProgramsView> LoadAsync(CancellationToken cancellationToken = default);
    ProgramsView Snapshot();

    /// <summary>Runs a command: null when it worked, otherwise the error code ("" for an unknown error).</summary>
    Task<string?> ExecuteAsync(ProgramsCommand command, CancellationToken cancellationToken = default);
}
