using Performance.Application.Common.Functional;
using Performance.Application.Workouts;

namespace Performance.Application.Sessions.RenameSession;

/// <summary>Pure rule: the data with the session renamed, or why it cannot be.</summary>
public static class RenameSessionHandler
{
    public static bool CanRename(PerformanceData data, string sessionId) => data.Programs
        .Any(program => program.Id != WorkoutTransforms.WeekProgramId && program.Sessions.Any(session => session.Id == sessionId));

    public static Result<PerformanceData> Handle(PerformanceData data, RenameSessionRequest request)
    {
        if (!CanRename(data, request.SessionId)) return Errors.UnknownSession;
        var programs = data.Programs.Select(program => program.Id == WorkoutTransforms.WeekProgramId
                || program.Sessions.All(session => session.Id != request.SessionId)
            ? program
            : program with { Sessions = [.. program.Sessions.Select(session => session.Id == request.SessionId ? session with { Name = request.Name } : session)] })
            .ToArray();
        return data with { Programs = programs };
    }
}
