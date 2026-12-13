using Performance.Application.Exercises;
using Performance.Domain.Programs;
using static Performance.App.Resources.Text;
using Performance.App.Diagnostics;
using Performance.App.Features.Programs;
using Performance.Application.Sessions.Sharing;

namespace Performance.App.Features.Sessions;

/// <summary>Shares a session as a file or as text; returns the message to show.</summary>
public sealed class SessionSharer(IServiceProvider services)
{
    private IReadOnlyList<Performance.Domain.Exercises.Exercise> Exercises => Get<IExercisesClient>().All;

    public Task<string> ShareFileAsync(Func<WorkoutSession> build) => ShareAsync(build, async session =>
    {
        var json = Get<ExportWorkoutSessionUseCase>().Execute(session, Exercises);
        await Get<IProgramFiles>().ShareSessionAsync(json, session.Name);
    });

    public Task<string> ShareTextAsync(Func<WorkoutSession> build) => ShareAsync(build, session =>
        Get<IProgramFiles>().ShareTextAsync(SessionText.Format(session, Exercises), session.Name));

    private async Task<string> ShareAsync(Func<WorkoutSession> build, Func<WorkoutSession, Task> share)
    {
        try
        {
            await share(build());
            return T("SessionSharer.Ready");
        }
        catch (FormatException exception)
        {
            return exception.Message;
        }
        catch (Exception exception)
        {
            (services.GetService(typeof(IAppDiagnostics)) as IAppDiagnostics)?.Record("session.share", TimeSpan.Zero, exception);
            return T("SessionSharer.Failed");
        }
    }

    private T Get<T>() where T : class => services.GetService(typeof(T)) as T ?? throw new InvalidOperationException();
}
