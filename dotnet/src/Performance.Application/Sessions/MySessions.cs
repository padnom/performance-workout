using Performance.Application.Common.Functional;
using Performance.Domain.Programs;

namespace Performance.Application.Sessions;

/// <summary>The "Mes séances" program, where created, imported and history sessions are kept.</summary>
public static class MySessions
{
    public const string ProgramId = "my-sessions";
    public const int MaximumSessions = 100;

    public static readonly Error Full = new("SessionsProgramFull");

    public static WorkoutProgram? Program(PerformanceData data) => data.Programs.FirstOrDefault(program => program.Id == ProgramId);

    public static bool IsFull(PerformanceData data) => Program(data)?.Sessions.Count >= MaximumSessions;

    /// <summary>The programs with <paramref name="session"/> added at the end of "Mes séances", created if needed.</summary>
    public static WorkoutProgram[] WithSessionAppended(PerformanceData data, WorkoutSession session)
    {
        var existing = Program(data);
        if (existing is null)
            return [.. data.Programs, new WorkoutProgram { Id = ProgramId, Name = "Mes séances", Gym = "Toutes", Sessions = [session] }];
        var updated = existing with { Sessions = [.. existing.Sessions, session] };
        return data.Programs.Select(program => program.Id == ProgramId ? updated : program).ToArray();
    }
}
