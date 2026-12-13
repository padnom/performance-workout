using Performance.Application.Common.Builders;
using Performance.Application.Common.Functional;
using Performance.Domain.Programs;
using static Performance.Application.Programs.Authoring.ProgramAuthoringRules;

namespace Performance.Application.Sessions.CreateSession;

/// <summary>Creates a session in "Mes séances" from an edited draft. Build it with <see cref="Build"/>.</summary>
public sealed record CreateSessionRequest
{
    public static readonly Error InvalidSession = new("InvalidProgramSession");

    private CreateSessionRequest(WorkoutSession draft, string gym) => (Draft, Gym) = (draft, gym);

    public WorkoutSession Draft { get; }

    /// <summary>The gym the session is written for, normalized.</summary>
    public string Gym { get; }

    public static IBuilderForDraft Build() => new Builder();

    public interface IBuilderForDraft
    {
        IBuilderForGym WithDraft(WorkoutSession draft);
    }

    public interface IBuilderForGym
    {
        IBuilder<CreateSessionRequest> WithGym(string gym);
    }

    private sealed class Builder : IBuilderForDraft, IBuilderForGym, IBuilder<CreateSessionRequest>
    {
        private WorkoutSession? _draft;
        private string? _gym;

        public IBuilderForGym WithDraft(WorkoutSession draft)
        {
            _draft = draft;
            return this;
        }

        public IBuilder<CreateSessionRequest> WithGym(string gym)
        {
            _gym = gym;
            return this;
        }

        public Result<CreateSessionRequest> Create()
        {
            if (!ValidSessionStructure(_draft)) return InvalidSession;
            return AuthoringGym(_gym) is { } gym ? new CreateSessionRequest(_draft, gym) : Errors.InvalidGym;
        }
    }
}
