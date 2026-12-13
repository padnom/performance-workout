using Performance.Application.Common.Functional;

namespace Performance.Application.Common.Builders;

/// <summary>Validation rules shared by request builders.</summary>
public static class Validation
{
    /// <summary>Applies <paramref name="rules"/> in order and stops at the first failure.</summary>
    public static Result<T> Validate<T>(T request, params ReadOnlySpan<Func<T, Result<T>>> rules)
    {
        var result = Result<T>.Success(request);
        foreach (var rule in rules)
        {
            result = result.Bind(rule);
            if (result.IsFailure) return result;
        }
        return result;
    }

    /// <summary>Required text: not blank, at most <paramref name="maximum"/> characters.</summary>
    public static bool IsRequiredText(string? value, int maximum) => !string.IsNullOrWhiteSpace(value) && value.Length <= maximum;
}
