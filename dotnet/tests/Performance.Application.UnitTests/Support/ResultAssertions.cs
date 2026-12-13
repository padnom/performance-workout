using Performance.Application.Common.Functional;

namespace Performance.Application.UnitTests.Support;

public static class ResultAssertions
{
    /// <summary>The failure's stable code, or null on success. Compare codes, not <see cref="Error"/> instances: <see cref="Error.Detail"/> takes part in equality.</summary>
    public static string? ErrorCode<T>(this Result<T> result) => result.Match(_ => (string?)null, error => error.Code);
}
