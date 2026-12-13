using System.Diagnostics;
using Performance.Application;
using Performance.Application.Common.Persistence;
using Performance.Application.Settings;
using Performance.Application.Workouts;
using Performance.App.Diagnostics;

namespace Performance.App.Features.Workouts.Rest;

public sealed class RestNotificationCoordinator : IDisposable
{
    private readonly IPerformanceStore _store;
    private readonly IWorkoutsClient _workouts;
    private readonly ISettingsClient _settings;
    private readonly IRestNotificationScheduler _scheduler;
    private readonly IWorkoutFeedback _feedback;
    private readonly TimeProvider _clock;
    private readonly IAppDiagnostics _diagnostics;
    private readonly SemaphoreSlim _sync = new(1, 1);
    private bool _disposed;
    private string? _scheduledToken;
    private bool _scheduledPrecisely;
    public event Action? Changed;
    public RestNotificationAccess Access { get; private set; } = new(false, false);

    public RestNotificationCoordinator(IPerformanceStore store, IWorkoutsClient workouts, ISettingsClient settings,
        IRestNotificationScheduler scheduler, IWorkoutFeedback feedback, TimeProvider clock, IAppDiagnostics diagnostics)
    {
        (_store, _workouts, _settings, _scheduler, _feedback, _clock, _diagnostics) = (store, workouts, settings, scheduler, feedback, clock, diagnostics);
        _store.DataChanged += DataChanged;
        _scheduler.ForegroundRestElapsed += ForegroundElapsed;
    }

    public async Task InitializeAsync()
    {
        try { await _store.InitializeAsync(); await SynchronizeAsync(); }
        catch (Exception exception) { _diagnostics.Record("state.initialize", TimeSpan.Zero, exception); }
    }

    public async Task<bool> SetEnabledAsync(bool enabled)
    {
        if (enabled)
        {
            Access = await _scheduler.RequestAccessAsync();
            if (!Access.NotificationsAllowed) { Changed?.Invoke(); return false; }
        }
        var result = await _settings.SetRestNotificationsAsync(enabled);
        if (!result.IsSuccess) return false;
        await SynchronizeAsync();
        return true;
    }

    public async Task ResumeAsync()
    {
        _scheduler.IsForeground = true;
        await _store.InitializeAsync();
        await _sync.WaitAsync();
        try { _scheduledToken = null; }
        finally { _sync.Release(); }
        var registration = RestNotificationRegistration.From(_store.Data.ActiveWorkout);
        if (registration?.Deadline <= _clock.GetUtcNow()) await CompleteForegroundAsync(registration.Deadline);
        await SynchronizeAsync();
    }

    public void Pause() => _scheduler.IsForeground = false;

    public async Task SynchronizeAsync()
    {
        await _sync.WaitAsync();
        var started = Stopwatch.GetTimestamp();
        try
        {
            if (_disposed) return;
            Access = await _scheduler.GetAccessAsync();
            var registration = RestNotificationRegistration.From(_store.Data.ActiveWorkout);
            if (_settings.RestNotificationsEnabled && Access.NotificationsAllowed && registration?.Deadline > _clock.GetUtcNow())
            {
                if (_scheduledToken != registration.Token || _scheduledPrecisely != Access.PreciseAlarmsAllowed)
                {
                    await _scheduler.ScheduleAsync(registration);
                    _scheduledToken = registration.Token;
                    _scheduledPrecisely = Access.PreciseAlarmsAllowed;
                }
            }
            else if (_scheduler.IsForeground || !_settings.RestNotificationsEnabled || !Access.NotificationsAllowed || registration is null ||
                (_scheduledToken is not null && _scheduledToken != registration.Token))
            {
                await _scheduler.CancelAsync(); _scheduledToken = null;
            }
            // A current expired rest in the background remains owned by the native reminder.
            Changed?.Invoke();
        }
        catch (Exception exception) { _diagnostics.Record("rest.synchronize", Stopwatch.GetElapsedTime(started), exception); }
        finally { _sync.Release(); }
    }

    public async Task CompleteForegroundAsync(DateTimeOffset deadline)
    {
        // Blazor timers can continue while the screen is off; native feedback owns that completion.
        if (!_scheduler.IsForeground) return;
        var registration = RestNotificationRegistration.From(_store.Data.ActiveWorkout);
        if (registration is null || registration.Deadline != deadline || deadline > _clock.GetUtcNow()) return;
        var result = await _workouts.CompleteRestAsync(deadline);
        if (!result.IsSuccess) return;
        if (_settings.RestNotificationsEnabled && _scheduler.TryClaimCompletion(registration.Token)) _feedback.NotifyRestCompleted();
    }

    private void DataChanged(PerformanceData data) => _ = SynchronizeAsync();
    private void ForegroundElapsed(DateTimeOffset deadline) => _ = CompleteForegroundSafelyAsync(deadline);
    private async Task CompleteForegroundSafelyAsync(DateTimeOffset deadline)
    {
        try { await CompleteForegroundAsync(deadline); }
        catch (Exception exception) { _diagnostics.Record("rest.complete", TimeSpan.Zero, exception); }
    }
    public void Dispose()
    {
        _disposed = true;
        _store.DataChanged -= DataChanged;
        _scheduler.ForegroundRestElapsed -= ForegroundElapsed;
    }
}
