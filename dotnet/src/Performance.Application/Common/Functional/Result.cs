namespace Performance.Application.Common.Functional;

/// <summary>The success case of a <see cref="Result{T}"/>.</summary>
public readonly record struct Ok<T>(T Value);

/// <summary>
/// Either a value (<see cref="Ok{T}"/>) or an <see cref="Error"/>, as a C# 15 <c>union</c>, in the style of the Vonage .NET SDK.
/// Chain with <see cref="Map{TResult}"/>, <see cref="Bind{TResult}"/> and <see cref="Match{TResult}"/>, or switch on the cases:
/// <c>result switch { Ok&lt;T&gt; ok =&gt; …, Error error =&gt; … }</c>.
/// </summary>
public union Result<T>(Ok<T>, Error)
{
    /// <summary>False for <c>default(Result&lt;T&gt;)</c>: an uninitialised result is a failure, never a silent success.</summary>
    public bool IsSuccess => this is Ok<T>;
    public bool IsFailure => !IsSuccess;

    private Error Error => this is Error error ? error : Errors.Uninitialized;

    public static Result<T> Success(T value) => new Ok<T>(value);
    public static Result<T> Failure(Error error) => error ?? throw new ArgumentNullException(nameof(error));

    public static implicit operator Result<T>(T value) => new Ok<T>(value);

    public TResult Match<TResult>(Func<T, TResult> success, Func<Error, TResult> failure) =>
        this is Ok<T> ok ? success(ok.Value) : failure(Error);

    public Result<TResult> Map<TResult>(Func<T, TResult> map) =>
        this is Ok<T> ok ? new Ok<TResult>(map(ok.Value)) : Error;

    public Result<TResult> Bind<TResult>(Func<T, Result<TResult>> bind) =>
        this is Ok<T> ok ? bind(ok.Value) : Error;

    public async Task<Result<TResult>> BindAsync<TResult>(Func<T, Task<Result<TResult>>> bind) =>
        this is Ok<T> ok ? await bind(ok.Value).ConfigureAwait(false) : Error;

    /// <summary>Keeps the value when <paramref name="predicate"/> holds, otherwise fails with <paramref name="error"/>.</summary>
    public Result<T> Ensure(Func<T, bool> predicate, Error error) =>
        this is Ok<T> ok && !predicate(ok.Value) ? error : this;

    public Result<T> IfSuccess(Action<T> action)
    {
        if (this is Ok<T> ok) action(ok.Value);
        return this;
    }

    public Result<T> IfFailure(Action<Error> action)
    {
        if (IsFailure) action(Error);
        return this;
    }

    public override string ToString() => this is Ok<T> ok ? $"Success({ok.Value})" : $"Failure({Error})";
}

public static class Result
{
    public static Result<Unit> Success() => Result<Unit>.Success(Unit.Default);
    public static Result<T> Success<T>(T value) => Result<T>.Success(value);
    public static Result<T> Failure<T>(Error error) => Result<T>.Failure(error);
}
