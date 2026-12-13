using JetBrains.Annotations;
using Performance.Application.Common.Functional;
using Shouldly;

namespace Performance.Application.UnitTests.Common.Functional;

/// <summary><see cref="Result{T}"/> and <see cref="Maybe{T}"/> are C# 15 unions: callers can switch on their cases.</summary>
[TestSubject(typeof(Result<>))]
public sealed class UnionCasesTests
{
    [Fact]
    public void Result_SwitchesOnItsCases()
    {
        static string Describe(Result<int> result) => result switch
        {
            Ok<int> ok => $"ok {ok.Value}",
            Error error => error.Code,
            _ => "none"
        };

        Describe(42).ShouldBe("ok 42");
        Describe(Errors.UnknownSession).ShouldBe("UnknownSession");
        Describe(default).ShouldBe("none");
    }

    [Fact]
    public void DefaultResult_IsAnUninitializedFailure()
    {
        Result<int> result = default;

        result.IsFailure.ShouldBeTrue();
        result.Match(_ => "", error => error.Code).ShouldBe(Errors.Uninitialized.Code);
    }

    [Fact]
    public void Maybe_SwitchesOnItsCases()
    {
        static string Describe(Maybe<string> maybe) => maybe switch
        {
            Some<string> some => some.Value,
            None => "none",
            _ => "default"
        };

        Describe("push").ShouldBe("push");
        Describe(Maybe<string>.None).ShouldBe("none");
        Describe(default).ShouldBe("default");
        default(Maybe<string>).IsNone.ShouldBeTrue();
    }
}
