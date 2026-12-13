using Performance.Application.Common.Builders;
using Performance.Application.Common.Functional;

namespace Performance.Application.Sessions.RenameSession;

/// <summary>Renames one of the user's sessions. Build it with <see cref="Build"/>.</summary>
public sealed record RenameSessionRequest
{
    public const int NameMaxLength = 160;

    private RenameSessionRequest(string sessionId, string name) => (SessionId, Name) = (sessionId, name);

    public string SessionId { get; }

    /// <summary>The new name, already trimmed.</summary>
    public string Name { get; }

    public static IBuilderForSession Build() => new Builder();

    public interface IBuilderForSession
    {
        IBuilderForName WithSession(string sessionId);
    }

    public interface IBuilderForName
    {
        IBuilder<RenameSessionRequest> WithName(string name);
    }

    private sealed class Builder : IBuilderForSession, IBuilderForName, IBuilder<RenameSessionRequest>
    {
        private string _sessionId = "";
        private string _name = "";

        public IBuilderForName WithSession(string sessionId)
        {
            _sessionId = sessionId ?? "";
            return this;
        }

        public IBuilder<RenameSessionRequest> WithName(string name)
        {
            _name = (name ?? "").Trim();
            return this;
        }

        public Result<RenameSessionRequest> Create() => Validation.Validate(new RenameSessionRequest(_sessionId, _name),
            request => request.SessionId.Length > 0 ? request : Errors.UnknownSession,
            request => Validation.IsRequiredText(request.Name, NameMaxLength) ? request : Errors.InvalidSessionName);
    }
}
