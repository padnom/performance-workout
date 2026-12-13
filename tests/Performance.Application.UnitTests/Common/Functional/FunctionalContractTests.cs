using JetBrains.Annotations;
using Performance.Application.Common.Functional;
using Shouldly;

namespace Performance.Application.UnitTests.Common.Functional;

/// <summary>QA: the rest of the Result/Maybe surface that features will chain on.</summary>
[TestSubject(typeof(Result<>))]
public sealed class FunctionalContractTests
{
    [Fact]
    public void Result_IfSuccessAndIfFailure_RunOnlyOnTheirBranch()
    {
        var calls = new List<string>();

        Result.Success(1).IfSuccess(_ => calls.Add("ok")).IfFailure(_ => calls.Add("ko"));
        Result.Failure<int>(Errors.UnknownSession).IfSuccess(_ => calls.Add("ok2")).IfFailure(error => calls.Add(error.Code));

        calls.ShouldBe(["ok", "UnknownSession"]);
    }

    [Fact]
    public void Result_Failure_RejectsANullError() =>
        Should.Throw<ArgumentNullException>(() => Result<int>.Failure(null!));

    [Fact]
    public void Result_Ensure_KeepsAnEarlierFailure() =>
        Result.Failure<int>(Errors.UnknownSession).Ensure(_ => false, Errors.InvalidGym)
            .Match(_ => "", error => error.Code).ShouldBe("UnknownSession");

    [Fact]
    public async Task Result_BindAsync_DoesNotRunTheStepAfterAFailure()
    {
        var ran = false;

        var result = await Result.Failure<int>(Errors.NoActiveWorkout)
            .BindAsync(value => { ran = true; return Task.FromResult(Result.Success(value)); });

        ran.ShouldBeFalse();
        result.IsFailure.ShouldBeTrue();
    }

    [Fact]
    public void Result_SuccessWithoutValue_IsUnit() =>
        Result.Success().Match(unit => unit, _ => throw new InvalidOperationException()).ShouldBe(Unit.Default);

    [Fact]
    public void Maybe_Some_RejectsNull() =>
        Should.Throw<ArgumentNullException>(() => Maybe<string>.Some(null!));

    [Fact]
    public void Maybe_Bind_ChainsAndShortCircuits()
    {
        Maybe<int>.Some(2).Bind(value => value > 1 ? Maybe<string>.Some("big") : Maybe<string>.None).IfNone("none").ShouldBe("big");
        Maybe<int>.None.Bind(_ => Maybe<string>.Some("never")).IsNone.ShouldBeTrue();
    }

    [Fact]
    public void Maybe_Match_PicksTheRightBranch()
    {
        Maybe<int>.Some(3).Match(value => value * 2, () => 0).ShouldBe(6);
        Maybe<int>.None.Match(value => value * 2, () => -1).ShouldBe(-1);
    }
}
