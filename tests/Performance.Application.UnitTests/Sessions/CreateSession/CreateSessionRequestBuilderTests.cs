using JetBrains.Annotations;
using Performance.Application.Sessions.CreateSession;
using Performance.Domain.Programs;
using Shouldly;

namespace Performance.Application.UnitTests.Sessions.CreateSession;

[TestSubject(typeof(CreateSessionRequest))]
public sealed class CreateSessionRequestBuilderTests
{
    private static readonly WorkoutSession Draft = new() { Id = "draft", Name = "Push", Exercises = [new WorkoutExercise { ExerciseId = "bench" }] };

    [Fact]
    public void Create_NormalizesTheGym()
    {
        var request = CreateSessionRequest.Build().WithDraft(Draft).WithGym(" Basic-Fit ").Create();

        request.IsSuccess.ShouldBeTrue();
        request.Match(value => value.Gym, error => error.Code).ShouldBe("Basic-Fit");
    }

    [Fact]
    public void Create_RejectsAnInvalidDraftBeforeTheGym() =>
        CreateSessionRequest.Build().WithDraft(Draft with { Name = " " }).WithGym("nowhere").Create()
            .Match(_ => "", error => error.Code).ShouldBe("InvalidProgramSession");

    [Fact]
    public void Create_RejectsAnUnknownGym() =>
        CreateSessionRequest.Build().WithDraft(Draft).WithGym("nowhere").Create()
            .Match(_ => "", error => error.Code).ShouldBe("InvalidGym");
}
