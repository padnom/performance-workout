using Performance.Application.Common.Functional;
using Performance.Application.Programs.CreateProgram;
using Performance.Application.Programs.ImportPrograms;
using Performance.Domain.Programs;

namespace Performance.Application.Programs;

/// <summary>Entry point of the programs feature (library, creation, import).</summary>
public interface IProgramsClient
{
    /// <summary>Built-in programs overridden by stored ones with the same id (week plan included), cached per snapshot.</summary>
    IReadOnlyList<WorkoutProgram> Programs { get; }

    /// <summary><see cref="Programs"/> for a given snapshot.</summary>
    IReadOnlyList<WorkoutProgram> ProgramsIn(PerformanceData data);

    Task<Result<Unit>> CreateAsync(CreateProgramRequest request, CancellationToken cancellationToken = default);
    Task<Result<Unit>> ImportAsync(ImportProgramsRequest request, CancellationToken cancellationToken = default);
}
