namespace Performance.Application.Common.Functional;

/// <summary>The present case of a <see cref="Maybe{T}"/>.</summary>
public readonly record struct Some<T>(T Value);

/// <summary>The absent case of a <see cref="Maybe{T}"/>.</summary>
public sealed record None
{
    public static readonly None Value = new();

    private None()
    {
    }
}

/// <summary>An optional value, explicit where <c>null</c> would be ambiguous, as a C# 15 <c>union</c> of <see cref="Some{T}"/> and <see cref="None"/>.</summary>
public union Maybe<T>(Some<T>, None)
{
    /// <summary><c>default(Maybe&lt;T&gt;)</c> holds no case: it reads as <see cref="None"/>.</summary>
    public bool IsSome => this is Some<T>;
    public bool IsNone => !IsSome;

    public static Maybe<T> None => Functional.None.Value;
    public static Maybe<T> Some(T value) => value is null ? throw new ArgumentNullException(nameof(value)) : new Some<T>(value);

    public static implicit operator Maybe<T>(T? value) => value is null ? Functional.None.Value : new Some<T>(value);

    public TResult Match<TResult>(Func<T, TResult> some, Func<TResult> none) => this is Some<T> value ? some(value.Value) : none();
    public Maybe<TResult> Map<TResult>(Func<T, TResult> map) => this is Some<T> value ? Maybe<TResult>.Some(map(value.Value)) : Maybe<TResult>.None;
    public Maybe<TResult> Bind<TResult>(Func<T, Maybe<TResult>> bind) => this is Some<T> value ? bind(value.Value) : Maybe<TResult>.None;
    public T IfNone(T fallback) => this is Some<T> value ? value.Value : fallback;
    public Result<T> ToResult(Error error) => this is Some<T> value ? Result<T>.Success(value.Value) : Result<T>.Failure(error);

    public override string ToString() => this is Some<T> value ? $"Some({value.Value})" : "None";
}
