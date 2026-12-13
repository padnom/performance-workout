using Performance.Application.Common.Functional;

namespace Performance.Application.Common.Builders;

/// <summary>
/// Last step of a fluent request builder, as in the Vonage .NET SDK: mandatory fields are earlier steps
/// (one interface each), so a request missing one does not compile; <see cref="Create"/> runs the validation
/// rules and never hands out an invalid request.
/// </summary>
public interface IBuilder<TRequest>
{
    Result<TRequest> Create();
}
