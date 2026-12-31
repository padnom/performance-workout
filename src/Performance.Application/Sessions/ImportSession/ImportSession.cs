using Performance.Application.Common.Functional;
using Performance.Application.Exercises;
using Performance.Application.Sessions.Sharing;

namespace Performance.Application.Sessions.ImportSession;

/// <summary>Imports a shared session as a copy in "Mes séances".</summary>
public sealed record ImportSessionRequest(SessionPackage Package);

public static class ImportSessionHandler
{
    public static readonly Error InvalidPackage = Errors.InvalidSessionPackage;

    public static Result<PerformanceData> Handle(PerformanceData data, ITrainingCatalog catalog, ImportSessionRequest request)
    {
        var package = request.Package;
        try { SessionPackageValidation.Validate(package); }
        catch (FormatException) { return InvalidPackage; }
        if (MySessions.IsFull(data)) return MySessions.Full;
        var imported = ImportedExercises.From(ExerciseLibrary.All(data, catalog), package.Exercises);
        var copy = package.Session with
        {
            Id = $"imported-session-{Guid.NewGuid():N}",
            Exercises = imported.Remap(package.Session.Exercises),
            OptionalExercises = imported.Remap(package.Session.OptionalExercises)
        };
        return data with { Programs = MySessions.WithSessionAppended(data, copy), Exercises = [.. data.Exercises, .. imported.Additions] };
    }
}
