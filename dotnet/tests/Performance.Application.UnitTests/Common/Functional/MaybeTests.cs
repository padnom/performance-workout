using JetBrains.Annotations;
using Performance.Application.Common.Functional;
using Shouldly;

namespace Performance.Application.UnitTests.Common.Functional;

[TestSubject(typeof(Maybe<>))]
public sealed class MaybeTests
{
    [Fact]
    public void NullBecomesNone()
    {
        Maybe<string> value = (string?)null;
        value.IsNone.ShouldBeTrue();
        value.IfNone("fallback").ShouldBe("fallback");
    }

    [Fact]
    public void Map_TransformsSomeOnly()
    {
        Maybe<string>.Some("abc").Map(text => text.Length).IfNone(0).ShouldBe(3);
        Maybe<string>.None.Map(text => text.Length).IsNone.ShouldBeTrue();
    }

    [Fact]
    public void ToResult_UsesTheErrorForNone()
    {
        Maybe<int>.None.ToResult(Errors.UnknownExercise).Match(_ => "", error => error.Code).ShouldBe("UnknownExercise");
        Maybe<int>.Some(7).ToResult(Errors.UnknownExercise).Match(value => value, _ => -1).ShouldBe(7);
    }
}
