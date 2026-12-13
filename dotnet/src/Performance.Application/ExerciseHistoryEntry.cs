using Performance.Domain.History;
namespace Performance.Application;

public sealed record ExerciseHistoryEntry(DateTimeOffset Date, string SessionId, ExercisePerformance Performance);
