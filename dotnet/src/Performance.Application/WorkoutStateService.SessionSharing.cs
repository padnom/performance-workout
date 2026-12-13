using Performance.Application.Common.Functional;
using Performance.Application.Sessions;
using Performance.Application.Sessions.CreateSession;
using Performance.Application.Sessions.ImportSession;
using Performance.Domain.Programs;
using Performance.Application.Sessions.Sharing;

namespace Performance.Application;

/// <summary>Bridge kept while the UI moves to <see cref="ISessionsClient"/>.</summary>
public sealed partial class WorkoutStateService
{
    public const string SessionsProgramId = MySessions.ProgramId;

    public async Task<WorkoutResult> ImportSessionAsync(SessionPackage package, CancellationToken cancellationToken = default) =>
        (await SessionsFeature.ImportAsync(new ImportSessionRequest(package), cancellationToken)).ToWorkoutResult();

    public async Task<WorkoutResult> CreateSessionAsync(WorkoutSession draft, string gym, CancellationToken cancellationToken = default) =>
        (await CreateSessionRequest.Build().WithDraft(draft).WithGym(gym).Create()
            .BindAsync(request => SessionsFeature.CreateAsync(request, cancellationToken))).ToWorkoutResult();
}
