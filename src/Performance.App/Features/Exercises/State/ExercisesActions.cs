using Performance.Domain.Exercises;

namespace Performance.App.Features.Exercises.State;

public sealed record ExercisesOpened;
public sealed record ExercisesLoaded(int Request, ExercisesView View);
public sealed record ExercisesLoadFailed(int Request);
public sealed record ExercisesSearchChanged(string Search);
public sealed record ExercisesGymChanged(string Gym);

public sealed record ExerciseEditorOpened;
public sealed record ExerciseEditorClosed;

/// <summary>The form did not pass validation: the dialog shows <paramref name="Message"/>.</summary>
public sealed record ExerciseEditorRejected(string Message);

public sealed record ExerciseSaveRequested(Exercise Exercise);
public sealed record ExerciseSaved;

/// <param name="Error">Application error code (null when unknown).</param>
public sealed record ExerciseSaveFailed(string? Error);
