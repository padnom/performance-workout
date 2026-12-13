using Performance.Application.Common.Functional;
using Performance.Application.Programs;
using Performance.Application.Programs.CreateProgram;
using Performance.Domain.Programs;

namespace Performance.Application;

/// <summary>Bridge kept while the UI moves to <see cref="IProgramsClient"/>.</summary>
public sealed partial class WorkoutStateService
{
    public async Task<WorkoutResult> CreateProgramAsync(WorkoutProgram draft, bool favorite = false,
        CancellationToken cancellationToken = default) =>
        (await CreateProgramRequest.Build().WithDraft(draft).AsFavorite(favorite).Create()
            .BindAsync(request => ProgramsFeature.CreateAsync(request, cancellationToken))).ToWorkoutResult();
}
