using Performance.Application.Common.Builders;
using Performance.Application.Common.Functional;

namespace Performance.Application.Sessions.Categories.RenameCategory;

public sealed record RenameCategoryRequest
{
    private RenameCategoryRequest(string categoryId, string name) => (CategoryId, Name) = (categoryId, name);

    public string CategoryId { get; }

    /// <summary>The new name, already trimmed.</summary>
    public string Name { get; }

    public static IBuilderForCategory Build() => new Builder();

    public interface IBuilderForCategory
    {
        IBuilderForName WithCategory(string categoryId);
    }

    public interface IBuilderForName
    {
        IBuilder<RenameCategoryRequest> WithName(string name);
    }

    private sealed class Builder : IBuilderForCategory, IBuilderForName, IBuilder<RenameCategoryRequest>
    {
        private string _categoryId = "";
        private string _name = "";

        public IBuilderForName WithCategory(string categoryId)
        {
            _categoryId = categoryId ?? "";
            return this;
        }

        public IBuilder<RenameCategoryRequest> WithName(string name)
        {
            _name = (name ?? "").Trim();
            return this;
        }

        public Result<RenameCategoryRequest> Create() => Validation.Validate(new RenameCategoryRequest(_categoryId, _name),
            request => request.CategoryId.Length > 0 ? request : Errors.UnknownCategory,
            request => request.Name.Length is > 0 and <= SessionCategoryRules.MaximumNameLength ? request : SessionCategoryRules.InvalidName);
    }
}
