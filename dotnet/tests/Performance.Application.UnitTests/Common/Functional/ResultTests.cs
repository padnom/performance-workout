using JetBrains.Annotations;
using Performance.Application.Common.Functional;
using Shouldly;

namespace Performance.Application.UnitTests.Common.Functional;

[TestSubject(typeof(Result<>))]
public sealed class ResultTests
{
    private static readonly Error Boom = new("Boom");

    [Fact]
    public void Map_TransformsASuccess() =>
        Result.Success(2).Map(value => value * 10).Match(value => value, _ => -1).ShouldBe(20);

    [Fact]
    public void Map_KeepsTheFailure() =>
        Result.Failure<int>(Boom).Map(value => value * 10).Match(_ => "", error => error.Code).ShouldBe("Boom");

    [Fact]
    public void Bind_StopsAtTheFirstFailure()
    {
        var calls = 0;
        var result = Result.Success(1)
            .Bind(_ => Result.Failure<int>(Boom))
            .Bind(value => { calls++; return Result.Success(value); });

        result.IsFailure.ShouldBeTrue();
        calls.ShouldBe(0);
    }

    [Fact]
    public void Ensure_FailsWhenThePredicateDoesNotHold()
    {
        Result.Success(5).Ensure(value => value > 3, Boom).IsSuccess.ShouldBeTrue();
        Result.Success(1).Ensure(value => value > 3, Boom).Match(_ => "", error => error.Code).ShouldBe("Boom");
    }

    [Fact]
    public void ImplicitConversions_BuildSuccessAndFailure()
    {
        Result<string> success = "ok";
        Result<string> failure = Boom;

        success.IsSuccess.ShouldBeTrue();
        failure.IsFailure.ShouldBeTrue();
    }

    [Fact]
    public async Task BindAsync_ChainsAnAsynchronousStep()
    {
        var result = await Result.Success(3).BindAsync(value => Task.FromResult(Result.Success(value + 1)));
        result.Match(value => value, _ => -1).ShouldBe(4);
    }

    [Fact]
    public void ToWorkoutResult_CarriesTheErrorCode()
    {
        Result.Success().ToWorkoutResult().ShouldBe(WorkoutResult.Success());
        Result.Failure<Unit>(Errors.UnknownSession).ToWorkoutResult().ShouldBe(WorkoutResult.Failure("UnknownSession"));
    }

    [Fact]
    public void Default_IsAFailure()
    {
        var result = default(Result<int>);

        result.IsSuccess.ShouldBeFalse();
        result.Match(_ => "", error => error.Code).ShouldBe("Uninitialized");
    }
}
