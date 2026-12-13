namespace Performance.Application.Common.Functional;

/// <summary>An optional value, explicit where <c>null</c> would be ambiguous.</summary>
public readonly struct Maybe<T>
{
    private readonly T? _value;

    private Maybe(T value) { _value = value; IsSome = true; }

    public bool IsSome { get; }
    public bool IsNone => !IsSome;

    public static Maybe<T> None => default;
    public static Maybe<T> Some(T value) => value is null ? throw new ArgumentNullException(nameof(value)) : new(value);

    public static implicit operator Maybe<T>(T? value) => value is null ? None : new(value);

    public TResult Match<TResult>(Func<T, TResult> some, Func<TResult> none) => IsSome ? some(_value!) : none();
    public Maybe<TResult> Map<TResult>(Func<T, TResult> map) => IsSome ? Maybe<TResult>.Some(map(_value!)) : Maybe<TResult>.None;
    public Maybe<TResult> Bind<TResult>(Func<T, Maybe<TResult>> bind) => IsSome ? bind(_value!) : Maybe<TResult>.None;
    public T IfNone(T fallback) => IsSome ? _value! : fallback;
    public Result<T> ToResult(Error error) => IsSome ? Result<T>.Success(_value!) : Result<T>.Failure(error);

    public override string ToString() => IsSome ? $"Some({_value})" : "None";
}
