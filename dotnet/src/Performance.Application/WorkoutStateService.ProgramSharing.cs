using Performance.Application.Exercises;
using Performance.Domain.Programs;
namespace Performance.Application;

public sealed partial class WorkoutStateService
{
    public Task<WorkoutResult> ImportProgramsAsync(ProgramPackage package, CancellationToken cancellationToken = default) =>
        MutateAsync(() => ImportPrograms(package), cancellationToken);

    private Change ImportPrograms(ProgramPackage package)
    {
        try { ProgramPackageValidation.Validate(package); }
        catch (FormatException) { return Change.Failure("InvalidProgramPackage"); }

        var imported = ImportedExercises.From(AllExercises, package.Exercises);
        var copies = package.Programs.Select(program => program with
        {
            Id = $"imported-program-{Guid.NewGuid():N}",
            Sessions = program.Sessions.Select(session => session with
            {
                Id = $"imported-session-{Guid.NewGuid():N}",
                Exercises = imported.Remap(session.Exercises),
                OptionalExercises = imported.Remap(session.OptionalExercises)
            }).ToArray()
        }).ToArray();
        return new Change(Data with { Programs = [.. Data.Programs, .. copies], Exercises = [.. Data.Exercises, .. imported.Additions] });
    }
}
