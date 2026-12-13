using Performance.Application.Common.Builders;
using Performance.Application.Common.Functional;
using Performance.Domain.Programs;
using static Performance.Application.Programs.Authoring.ProgramAuthoringRules;

namespace Performance.Application.Programs.CreateProgram;

/// <summary>Creates a program from an edited draft. Build it with <see cref="Build"/>.</summary>
public sealed record CreateProgramRequest
{
    public static readonly Error InvalidProgram = new("InvalidProgram");

    private CreateProgramRequest(WorkoutProgram draft, string gym, bool favorite) => (Draft, Gym, Favorite) = (draft, gym, favorite);

    public WorkoutProgram Draft { get; }

    /// <summary>The draft's gym, normalized.</summary>
    public string Gym { get; }

    /// <summary>Whether every session of the program becomes a favorite.</summary>
    public bool Favorite { get; }

    public static IBuilderForDraft Build() => new Builder();

    public interface IBuilderForDraft
    {
        IBuilderForOptional WithDraft(WorkoutProgram draft);
    }

    public interface IBuilderForOptional : IBuilder<CreateProgramRequest>
    {
        IBuilderForOptional AsFavorite(bool favorite = true);
    }

    private sealed class Builder : IBuilderForDraft, IBuilderForOptional
    {
        private WorkoutProgram? _draft;
        private bool _favorite;

        public IBuilderForOptional WithDraft(WorkoutProgram draft)
        {
            _draft = draft;
            return this;
        }

        public IBuilderForOptional AsFavorite(bool favorite = true)
        {
            _favorite = favorite;
            return this;
        }

        public Result<CreateProgramRequest> Create()
        {
            if (!ValidAuthoredProgram(_draft)) return InvalidProgram;
            return AuthoringGym(_draft.Gym) is { } gym ? new CreateProgramRequest(_draft, gym, _favorite) : Errors.InvalidGym;
        }
    }
}
