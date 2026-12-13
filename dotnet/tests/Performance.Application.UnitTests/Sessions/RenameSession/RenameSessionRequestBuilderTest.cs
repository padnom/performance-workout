using JetBrains.Annotations;
using Performance.Application.Sessions.RenameSession;
using Shouldly;

namespace Performance.Application.UnitTests.Sessions.RenameSession;

[TestSubject(typeof(RenameSessionRequest))]
public sealed class RenameSessionRequestBuilderTest
{
    [Fact]
    public void Create_TrimsTheName() =>
        RenameSessionRequest.Build().WithSession("s1").WithName("  Jambes  ").Create()
            .Match(request => request.Name, error => error.Code).ShouldBe("Jambes");

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_RejectsABlankName(string name) =>
        RenameSessionRequest.Build().WithSession("s1").WithName(name).Create()
            .Match(_ => "", error => error.Code).ShouldBe("InvalidSessionName");

    [Fact]
    public void Create_RejectsATooLongName() =>
        RenameSessionRequest.Build().WithSession("s1").WithName(new string('a', RenameSessionRequest.NameMaxLength + 1)).Create()
            .Match(_ => "", error => error.Code).ShouldBe("InvalidSessionName");

    [Fact]
    public void Create_AcceptsTheMaximumLength() =>
        RenameSessionRequest.Build().WithSession("s1").WithName(new string('a', RenameSessionRequest.NameMaxLength)).Create()
            .IsSuccess.ShouldBeTrue();

    [Fact]
    public void Create_RejectsAMissingSession() =>
        RenameSessionRequest.Build().WithSession("").WithName("Jambes").Create()
            .Match(_ => "", error => error.Code).ShouldBe("UnknownSession");
}
