using Performance.Domain.Programs;
using Performance.Application.Workouts;

namespace Performance.Application.Sessions;

/// <summary>The sessions the library shows: built-in and stored programs, without the week plan nor a family's base session.</summary>
public static class SessionLibrary
{
    /// <summary>Built-in programs overridden by stored ones with the same id, the week plan excluded.</summary>
    public static IEnumerable<WorkoutProgram> Programs(PerformanceData data, ITrainingCatalog catalog) =>
        catalog.Programs.Concat(data.Programs)
            .GroupBy(program => program.Id, StringComparer.Ordinal).Select(group => group.Last())
            .Where(program => program.Id != WorkoutTransforms.WeekProgramId);

    public static IReadOnlySet<string> ExistingSessionIds(PerformanceData data, ITrainingCatalog catalog) =>
        Programs(data, catalog).SelectMany(ProgramFamilies.VisibleSessions).Select(session => session.Id)
            .ToHashSet(StringComparer.Ordinal);
}
