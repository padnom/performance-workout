using Performance.App.Shared.Store;
using Performance.Domain.Exercises;

namespace Performance.App.Features.Exercises.State;

/// <summary>The exercise catalog read from the application layer: one exercise per name, sorted by name.</summary>
public sealed record ExercisesView(IReadOnlyList<Exercise> Catalog, string CurrentGym);

/// <summary>The create/edit dialog. The form fields stay in the component; the store knows whether it is open, saving or refused.</summary>
/// <param name="Message">Validation or save error shown in the dialog ("" for none).</param>
public sealed record ExerciseEditor(bool Open, bool Saving, string Message)
{
    public static readonly ExerciseEditor Closed = new(false, false, "");
}

/// <param name="Saved">True after a save until the next edit or search, to show "saved" on the page.</param>
public sealed record ExercisesState(LoadStatus Status, ExercisesView? View, int Request, string Search, string Gym, ExerciseEditor Editor, bool Saved)
{
    public static readonly ExercisesState Initial = new(LoadStatus.Idle, null, 0, "", "", ExerciseEditor.Closed, false);
}
