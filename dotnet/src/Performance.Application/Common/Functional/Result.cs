namespace Performance.Application.Common.Functional;

/// <summary>
/// Either a value or an <see cref="Error"/>, in the style of the Vonage .NET SDK. Chain with
/// <see cref="Map{TResult}"/>, <see cref="Bind{TResult}"/> and <see cref="Match{TResult}"/> instead of unwrapping.
/// Written so it can later become a C# 15 <c>union</c> without changing its callers.
/// </summary>
public readonly struct Result<T>
{
    private readonly T? _value;
    private readonly Error? _error;
    private readonly bool _isSuccess;

    private Result(T value) { _value = value; _error = null; _isSuccess = true; }
    private Result(Error error) { _value = default; _error = error ?? throw new ArgumentNullException(nameof(error)); _isSuccess = false; }

    /// <summary>False for <c>default(Result&lt;T&gt;)</c>: an uninitialised result is a failure, never a silent success.</summary>
    public bool IsSuccess => _isSuccess;
    public bool IsFailure => !IsSuccess;

    private Error Error => _error ?? Errors.Uninitialized;

    public static Result<T> Success(T value) => new(value);
    public static Result<T> Failure(Error error) => new(error);

    public static implicit operator Result<T>(T value) => Success(value);
    public static implicit operator Result<T>(Error error) => Failure(error);

    public TResult Match<TResult>(Func<T, TResult> success, Func<Error, TResult> failure) =>
        IsSuccess ? success(_value!) : failure(Error);

    public Result<TResult> Map<TResult>(Func<T, TResult> map) =>
        IsSuccess ? Result<TResult>.Success(map(_value!)) : Result<TResult>.Failure(Error);

    public Result<TResult> Bind<TResult>(Func<T, Result<TResult>> bind) =>
        IsSuccess ? bind(_value!) : Result<TResult>.Failure(Error);

    public async Task<Result<TResult>> BindAsync<TResult>(Func<T, Task<Result<TResult>>> bind) =>
        IsSuccess ? await bind(_value!).ConfigureAwait(false) : Result<TResult>.Failure(Error);

    /// <summary>Keeps the value when <paramref name="predicate"/> holds, otherwise fails with <paramref name="error"/>.</summary>
    public Result<T> Ensure(Func<T, bool> predicate, Error error) =>
        IsSuccess && !predicate(_value!) ? Failure(error) : this;

    public Result<T> IfSuccess(Action<T> action)
    {
        if (IsSuccess) action(_value!);
        return this;
    }

    public Result<T> IfFailure(Action<Error> action)
    {
        if (IsFailure) action(Error);
        return this;
    }

    public override string ToString() => IsSuccess ? $"Success({_value})" : $"Failure({Error})";
}

public static class Result
{
    public static Result<Unit> Success() => Result<Unit>.Success(Unit.Default);
    public static Result<T> Success<T>(T value) => Result<T>.Success(value);
    public static Result<T> Failure<T>(Error error) => Result<T>.Failure(error);
}
