using JetBrains.Annotations;
using Performance.Application.Sessions.RenameSession;
using Performance.Domain.Programs;
using Shouldly;

namespace Performance.Application.UnitTests.Sessions.RenameSession;

[TestSubject(typeof(RenameSessionHandler))]
public sealed class RenameSessionHandlerTests
{
    private static readonly PerformanceData Data = new()
    {
        Programs =
        [
            new WorkoutProgram { Id = "mine", Name = "Mine", Sessions = [new WorkoutSession { Id = "s1", Name = "Old" }] },
            new WorkoutProgram { Id = "react-week-plan", Name = "Week", Sessions = [new WorkoutSession { Id = "w1", Name = "Week" }] }
        ]
    };

    [Fact]
    public void Handle_RenamesTheSessionAndLeavesTheRest()
    {
        var request = Request("s1", "New");

        var renamed = RenameSessionHandler.Handle(Data, request).Match(data => data, _ => Data);

        renamed.Programs[0].Sessions[0].Name.ShouldBe("New");
        renamed.Programs[1].ShouldBeSameAs(Data.Programs[1]);
    }

    [Theory]
    [InlineData("unknown")]
    [InlineData("w1")] // the week plan is not the user's to rename
    public void Handle_RejectsSessionsTheUserDoesNotOwn(string sessionId) =>
        RenameSessionHandler.Handle(Data, Request(sessionId, "New")).Match(_ => "", error => error.Code).ShouldBe("UnknownSession");

    private static RenameSessionRequest Request(string sessionId, string name) =>
        RenameSessionRequest.Build().WithSession(sessionId).WithName(name).Create().Match(request => request, error => throw new InvalidOperationException(error.Code));
}
