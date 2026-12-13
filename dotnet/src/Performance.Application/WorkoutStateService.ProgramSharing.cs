using Performance.Application.Common.Functional;
using Performance.Application.Programs;
using Performance.Application.Programs.ImportPrograms;
using Performance.Application.Programs.Sharing;

namespace Performance.Application;

/// <summary>Bridge kept while the UI moves to <see cref="IProgramsClient"/>.</summary>
public sealed partial class WorkoutStateService
{
    private ProgramsClient ProgramsFeature => _programs ??= new ProgramsClient(_store, catalog);

    public async Task<WorkoutResult> ImportProgramsAsync(ProgramPackage package, CancellationToken cancellationToken = default) =>
        (await ProgramsFeature.ImportAsync(new ImportProgramsRequest(package), cancellationToken)).ToWorkoutResult();
}
