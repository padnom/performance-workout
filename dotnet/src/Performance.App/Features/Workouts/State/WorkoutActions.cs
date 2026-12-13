using Performance.Domain.Exercises;
using Performance.Domain.Workouts;

namespace Performance.App.Features.Workouts.State;

public sealed record WorkoutOpened;
public sealed record WorkoutLoaded(int Request, WorkoutView View);
public sealed record WorkoutLoadFailed(int Request);
public sealed record WorkoutMessageCleared;

/// <summary>A change to the active workout. Page commands run one at a time; card commands run one at a time per card,
/// except set values, which are saved as they are typed.</summary>
public abstract record WorkoutCommand
{
    public Guid Operation { get; init; } = Guid.NewGuid();

    /// <summary>The exercise card that owns the command, or null for a page command.</summary>
    public virtual string? Card => null;
}

/// <summary>A command started from an exercise card.</summary>
public abstract record WorkoutCardCommand(string ExerciseId) : WorkoutCommand
{
    public override string? Card => ExerciseId;
}

// Page commands.
public sealed record WorkoutGymChanged(string Gym) : WorkoutCommand;
public sealed record WorkoutFinished : WorkoutCommand;
public sealed record WorkoutCancelled : WorkoutCommand;
public sealed record WorkoutOptionalExercisesAdded : WorkoutCommand;
/// <summary>Adds an exercise, or replaces <paramref name="ReplacedId"/> with it.</summary>
public sealed record WorkoutExercisePicked(string ExerciseId, string? ReplacedId) : WorkoutCommand;
/// <summary>Saves the editor: updates <paramref name="Exercise"/> when <paramref name="Editing"/>, otherwise creates it
/// and adds it, or puts it in place of <paramref name="ReplacedId"/>.</summary>
public sealed record WorkoutExerciseSaved(Exercise Exercise, bool Editing, string? ReplacedId) : WorkoutCommand;
public sealed record WorkoutExerciseRemoved(string ExerciseId) : WorkoutCommand;
public sealed record WorkoutRestExtended : WorkoutCommand;
public sealed record WorkoutRestStopped : WorkoutCommand;

// Card commands.
public sealed record WorkoutSetValueChanged(string ExerciseId, int Index, TrainingSetField Field, string Value, string Gym) : WorkoutCardCommand(ExerciseId);
public sealed record WorkoutSetAdded(string ExerciseId) : WorkoutCardCommand(ExerciseId);
public sealed record WorkoutSetRemoved(string ExerciseId, int Index) : WorkoutCardCommand(ExerciseId);
public sealed record WorkoutExerciseMoved(string ExerciseId, int Offset) : WorkoutCardCommand(ExerciseId);
public sealed record WorkoutExerciseGymChanged(string ExerciseId, string Gym) : WorkoutCardCommand(ExerciseId);
public sealed record WorkoutRestDurationChanged(string ExerciseId, int Seconds) : WorkoutCardCommand(ExerciseId);
public sealed record WorkoutRestStarted(string ExerciseId) : WorkoutCardCommand(ExerciseId);
public sealed record WorkoutCardRestExtended(string ExerciseId) : WorkoutCardCommand(ExerciseId);
public sealed record WorkoutCardRestStopped(string ExerciseId) : WorkoutCardCommand(ExerciseId);

/// <summary>The rest timer on screen reached <paramref name="Deadline"/>. Never refused: it is not a tap.</summary>
public sealed record WorkoutRestExpired(DateTimeOffset Deadline);

/// <summary>A command ended. <paramref name="Message"/> null keeps the current message;
/// <paramref name="View"/> is the workout right after the command.</summary>
public sealed record WorkoutCommandCompleted(Guid Operation, bool Success, string? Message, WorkoutView? View);

/// <summary>An expired rest was handled: <paramref name="Message"/> null keeps the current message.</summary>
public sealed record WorkoutRestCompleted(string? Message, WorkoutView? View);
