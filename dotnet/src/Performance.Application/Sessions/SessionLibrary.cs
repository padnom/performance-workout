using Performance.Domain.Programs;

namespace Performance.Application.Sessions;

/// <summary>The sessions the library shows: built-in and stored programs, without the week plan nor a family's base session.</summary>
public static class SessionLibrary
{
    public static IReadOnlySet<string> ExistingSessionIds(PerformanceData data, ITrainingCatalog catalog) =>
        catalog.Programs.Concat(data.Programs)
            .GroupBy(program => program.Id, StringComparer.Ordinal).Select(group => group.Last())
            .Where(program => program.Id != WorkoutTransforms.WeekProgramId)
            .SelectMany(ProgramFamilies.VisibleSessions).Select(session => session.Id)
            .ToHashSet(StringComparer.Ordinal);
}
