namespace Performance.Application.Common.Functional;

/// <summary>The value of a successful operation that has nothing to return.</summary>
public readonly record struct Unit
{
    public static Unit Default => default;
}
