using Performance.Application.Common.Functional;
using System.Text.Json;
using Performance.Application.Programs.Sharing;
using Performance.Application.Sessions.Sharing;

namespace Performance.Application.Sharing;

public abstract record SharedFile;

public sealed record SharedSession(SessionPackage Package) : SharedFile;

public sealed record SharedPrograms(ProgramPackage Package) : SharedFile;

public sealed class ReadSharedFileUseCase(IProgramPackageCodec programs, ISessionPackageCodec sessions)
{
    private const string Incompatible = "Ce fichier n'est pas un partage Performance compatible.";

    public SharedFile Execute(string json) => Kind(json) switch
    {
        SessionPackage.DocumentKind => new SharedSession(sessions.Decode(json)),
        ProgramPackage.DocumentKind => new SharedPrograms(programs.Decode(json)),
        _ => throw new FormatException(Incompatible)
    };

    /// <summary>
    /// Like <see cref="Execute"/>, but never throws on a bad file: an unknown kind is <see cref="Errors.IncompatibleSharedFile"/>,
    /// a broken session or programs file is <see cref="Errors.InvalidSessionPackage"/> or <see cref="Errors.InvalidProgramPackage"/>.
    /// Messages are the ones <see cref="Execute"/> throws.
    /// </summary>
    public Result<SharedFile> TryExecute(string json) => Kind(json) switch
    {
        SessionPackage.DocumentKind => Decoding.Try<SharedFile>(() => new SharedSession(sessions.Decode(json)), Errors.InvalidSessionPackage),
        ProgramPackage.DocumentKind => Decoding.Try<SharedFile>(() => new SharedPrograms(programs.Decode(json)), Errors.InvalidProgramPackage),
        _ => Errors.IncompatibleSharedFile with { Detail = Incompatible }
    };

    private static string? Kind(string json)
    {
        try
        {
            using var document = JsonDocument.Parse(json, new JsonDocumentOptions { MaxDepth = 32 });
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("kind", out var kind)) return null;
            return kind.ValueKind == JsonValueKind.String ? kind.GetString() : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
