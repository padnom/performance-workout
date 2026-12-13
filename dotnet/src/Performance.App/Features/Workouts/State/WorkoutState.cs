using System.Collections.Immutable;
using Performance.App.Shared.Store;
using Performance.Application.History;
using Performance.Domain.Exercises;
using Performance.Domain.Workouts;

namespace Performance.App.Features.Workouts.State;

/// <summary>What one exercise card shows, for the gym chosen on that card.</summary>
public sealed record WorkoutCardView(string Gym, IReadOnlyList<TrainingSet> Sets, IReadOnlyList<TrainingSet> Previous,
    IReadOnlyList<ExerciseHistoryEntry> History, int RestSeconds, decimal Record);

/// <summary>A snapshot of the active workout and everything its page reads.</summary>
/// <param name="AllExercises">Every exercise, hidden ones included (a session can still use them).</param>
/// <param name="Catalog">The exercises that can be added.</param>
/// <param name="Cards">One view per exercise of the active session, by exercise id.</param>
public sealed record WorkoutView(ActiveWorkout? Active, IReadOnlyList<Exercise> AllExercises, IReadOnlyList<Exercise> Catalog,
    IReadOnlyDictionary<string, WorkoutCardView> Cards, string CurrentGym, bool RestNotificationsEnabled)
{
    public static readonly WorkoutView Empty = new(null, [], [], ImmutableDictionary<string, WorkoutCardView>.Empty, "One Air", false);
}

/// <summary>How the last page command ended, so the page can close the dialog that started it.</summary>
public sealed record WorkoutOutcome(Guid Operation, bool Success);

/// <param name="PageOperation">The running page command (finish, gym, add, replace…); a second one is ignored.</param>
/// <param name="Running">Card commands still running, with the exercise card they belong to.</param>
/// <param name="Message">Last command's message ("" for none).</param>
public sealed record WorkoutState(LoadStatus Status, WorkoutView View, int Request, Guid? PageOperation,
    ImmutableDictionary<Guid, string> Running, WorkoutOutcome? LastOutcome, string Message)
{
    public static readonly WorkoutState Initial = new(LoadStatus.Idle, WorkoutView.Empty, 0, null,
        ImmutableDictionary<Guid, string>.Empty, null, "");

    public bool IsBusy => PageOperation is not null;
    public bool IsCardBusy(string exerciseId) => Running.Values.Contains(exerciseId);
    public bool IsRunning(Guid operation) => PageOperation == operation || Running.ContainsKey(operation);
}
