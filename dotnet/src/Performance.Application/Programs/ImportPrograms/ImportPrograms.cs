using Performance.Application.Common.Functional;
using Performance.Application.Exercises;
using Performance.Application.Programs.Sharing;

namespace Performance.Application.Programs.ImportPrograms;

/// <summary>Imports shared programs as copies with new ids.</summary>
public sealed record ImportProgramsRequest(ProgramPackage Package);

public static class ImportProgramsHandler
{
    public static readonly Error InvalidPackage = Errors.InvalidProgramPackage;

    public static Result<PerformanceData> Handle(PerformanceData data, ITrainingCatalog catalog, ImportProgramsRequest request)
    {
        var package = request.Package;
        try { ProgramPackageValidation.Validate(package); }
        catch (FormatException) { return InvalidPackage; }
        var imported = ImportedExercises.From(ExerciseLibrary.All(data, catalog), package.Exercises);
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
        return data with { Programs = [.. data.Programs, .. copies], Exercises = [.. data.Exercises, .. imported.Additions] };
    }
}
