using System.Text.Json;

namespace Performance.Application.Common.Functional;

/// <summary>Turns a file decoder that throws on bad input into a <see cref="Result{T}"/>.</summary>
public static class Decoding
{
    /// <summary>
    /// Runs <paramref name="decode"/>; a <see cref="FormatException"/>, <see cref="JsonException"/> or <see cref="ArgumentException"/> (how the
    /// codecs reject corrupt, truncated, empty, oversized or unsupported files) becomes <paramref name="error"/> with the exception's
    /// message as <see cref="Error.Detail"/>, so the UI can keep showing the same text.
    /// </summary>
    public static Result<T> Try<T>(Func<T> decode, Error error)
    {
        try
        {
            return decode();
        }
        catch (Exception exception) when (exception is FormatException or JsonException or ArgumentException)
        {
            return error with { Detail = exception.Message };
        }
    }
}
