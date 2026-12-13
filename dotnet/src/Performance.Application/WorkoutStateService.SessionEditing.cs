using Performance.Application.Common.Functional;
using Performance.Application.Sessions.RenameSession;

namespace Performance.Application;

public sealed partial class WorkoutStateService
{
    /// <summary>Whether a session belongs to the user (stored programs, not the week plan) and can be renamed.</summary>
    public bool CanRenameSession(string sessionId) => RenameSessionHandler.CanRename(Data, sessionId);

    public Task<WorkoutResult> RenameSessionAsync(string sessionId, string name, CancellationToken cancellationToken = default)
    {
        var request = RenameSessionRequest.Build().WithSession(sessionId).WithName(name).Create();
        // An unknown session wins over an invalid name, as before the builder existed.
        return MutateAsync(data => RenameSessionHandler.CanRename(data, sessionId)
            ? request.Bind(valid => RenameSessionHandler.Handle(data, valid))
            : Errors.UnknownSession, cancellationToken);
    }
}
