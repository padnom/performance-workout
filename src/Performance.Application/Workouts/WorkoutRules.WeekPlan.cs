using System.Globalization;
using Performance.Application.Common.Functional;
using Performance.Domain.Exercises;
using Performance.Domain.History;
using Performance.Domain.Programs;
using Performance.Domain.Workouts;
using static Performance.Application.Programs.Authoring.ProgramAuthoringRules;

namespace Performance.Application.Workouts;

// The legacy week plan, kept for stored data.
public sealed partial class WorkoutRules
{
    public Result<PerformanceData> UseGymProgramWeek(string gym) =>
        GetRecommendedProgram(gym) is { } program ? UpdateWeek(program.Sessions) : Fail("UnknownGymProgram");

    public Result<PerformanceData> AddWeekSession(string sessionId)
    {
        var session = Programs.Where(program => program.Id != WeekProgramId).SelectMany(program => program.Sessions)
            .FirstOrDefault(session => session.Id == sessionId);
        if (session is null) return Fail("UnknownSession");
        return UpdateWeek([.. WeekSessions, session]);
    }

    public Result<PerformanceData> MoveWeekSession(int index, int delta)
    {
        var sessions = WeekSessions.ToArray();
        if (index < 0 || index >= sessions.Length) return Fail("InvalidWeekSessionIndex");
        if (delta is not (-1 or 1)) return Fail("InvalidWeekMove");
        var destination = index + delta;
        if (destination < 0 || destination >= sessions.Length) return Fail("InvalidWeekMove");
        (sessions[index], sessions[destination]) = (sessions[destination], sessions[index]);
        return UpdateWeek(sessions);
    }

    public Result<PerformanceData> RemoveWeekSession(int index)
    {
        var sessions = WeekSessions;
        if (index < 0 || index >= sessions.Count) return Fail("InvalidWeekSessionIndex");
        return UpdateWeek(sessions.Where((_, position) => position != index).ToArray());
    }

    private Result<PerformanceData> UpdateWeek(IReadOnlyList<WorkoutSession> sessions)
        => WorkoutTransforms.UpdateWeek(Data, sessions);
}
