using Performance.Domain.History;
namespace Performance.Application.History;

public sealed record ExerciseHistoryEntry(DateTimeOffset Date, string SessionId, ExercisePerformance Performance);
