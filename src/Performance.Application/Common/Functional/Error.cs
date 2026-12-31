namespace Performance.Application.Common.Functional;

/// <summary>An expected failure, carried as a value. <see cref="Code"/> is stable: the UI translates it.</summary>
public sealed record Error(string Code)
{
    /// <summary>A message already written for the user (for instance by a file codec), shown when the UI has no text for <see cref="Code"/>.
    /// It takes part in record equality, so compare <see cref="Code"/>, not the instance, to recognise a failure.</summary>
    public string? Detail { get; init; }

    public override string ToString() => Code;
}

/// <summary>The failures Application can return. Codes match the strings already translated by the UI.</summary>
public static class Errors
{
    /// <summary>A <c>default</c> result that was never set.</summary>
    public static readonly Error Uninitialized = new("Uninitialized");
    public static readonly Error PersistenceFailed = new("PersistenceFailed");
    public static readonly Error NoActiveWorkout = new("NoActiveWorkout");
    public static readonly Error ActiveWorkoutExists = new("ActiveWorkoutExists");
    public static readonly Error UnknownSession = new("UnknownSession");
    public static readonly Error UnknownExercise = new("UnknownExercise");
    public static readonly Error UnknownCategory = new("UnknownCategory");
    public static readonly Error InvalidSessionName = new("InvalidSessionName");
    public static readonly Error InvalidGym = new("InvalidGym");
    public static readonly Error InvalidSessionPackage = new("InvalidSessionPackage");
    public static readonly Error InvalidProgramPackage = new("InvalidProgramPackage");
    public static readonly Error InvalidBackup = new("InvalidBackup");
    public static readonly Error IncompatibleSharedFile = new("IncompatibleSharedFile");
}
