using Performance.Application.Programs.Sharing;
using Performance.Application.Sessions.Sharing;
using Performance.Domain.Programs;

namespace Performance.App.Features.Programs.State;

public sealed record ProgramsOpened;
public sealed record ProgramsLoaded(int Request, ProgramsView View);
public sealed record ProgramsLoadFailed(int Request);

public abstract record ProgramsCommand
{
    public Guid Operation { get; init; } = Guid.NewGuid();
}

public sealed record ProgramsFavoriteToggled(string SessionId) : ProgramsCommand;
public sealed record ProgramCreated(WorkoutProgram Program, bool Favorite) : ProgramsCommand;
public sealed record ProgramSessionCreated(WorkoutSession Session, string Gym) : ProgramsCommand;
public sealed record ProgramsSessionImported(SessionPackage Package) : ProgramsCommand;
public sealed record ProgramsPackageImported(ProgramPackage Package) : ProgramsCommand;
public sealed record ProgramsCategoryCreated(string Name) : ProgramsCommand;
public sealed record ProgramsCategoryRenamed(string CategoryId, string Name) : ProgramsCommand;
public sealed record ProgramsCategoryDeleted(string CategoryId) : ProgramsCommand;

/// <summary>A command ended; <paramref name="View"/> is the page right after it.</summary>
public sealed record ProgramsCommandCompleted(Guid Operation, ProgramsStep Step, bool Success, string Message, ProgramsView? View);
