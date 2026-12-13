using Performance.Application.Common.Builders;
using Performance.Application.Common.Functional;

namespace Performance.Application.Sessions.Categories.CreateCategory;

/// <summary>Creates a category at the end of the list and, when given, puts a session in it.</summary>
public sealed record CreateCategoryRequest
{
    private CreateCategoryRequest(string categoryId, string name, Maybe<string> sessionId) =>
        (CategoryId, Name, SessionId) = (categoryId, name, sessionId);

    /// <summary>Id of the new category, chosen when the request is created.</summary>
    public string CategoryId { get; }

    /// <summary>The name, already trimmed.</summary>
    public string Name { get; }

    public Maybe<string> SessionId { get; }

    public static IBuilderForName Build() => new Builder();

    public interface IBuilderForName
    {
        IOptionalBuilder WithName(string name);
    }

    public interface IOptionalBuilder : IBuilder<CreateCategoryRequest>
    {
        IOptionalBuilder ForSession(string sessionId);
    }

    private sealed class Builder : IBuilderForName, IOptionalBuilder
    {
        private string _name = "";
        private Maybe<string> _sessionId = Maybe<string>.None;

        public IOptionalBuilder WithName(string name)
        {
            _name = (name ?? "").Trim();
            return this;
        }

        public IOptionalBuilder ForSession(string sessionId)
        {
            _sessionId = sessionId;
            return this;
        }

        public Result<CreateCategoryRequest> Create() => Validation.Validate(
            new CreateCategoryRequest($"category-{Guid.NewGuid():N}", _name, _sessionId),
            request => request.Name.Length is > 0 and <= SessionCategoryRules.MaximumNameLength ? request : SessionCategoryRules.InvalidName);
    }
}
