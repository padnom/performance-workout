using System.Text.Json.Nodes;
using JetBrains.Annotations;
using Performance.Application;
using Performance.Application.Backup;
using Performance.Application.Common.Functional;
using Performance.Application.Programs.Sharing;
using Performance.Application.Sessions.Sharing;
using Performance.Application.Sharing;
using Performance.Domain.Exercises;
using Performance.Domain.Programs;
using Performance.Infrastructure.Backup;
using Performance.Infrastructure.Programs;
using Performance.Infrastructure.Sessions;
using Shouldly;

namespace Performance.Infrastructure.UnitTests;

/// <summary>
/// The Result variants of the import use cases, against the real codecs: a corrupt file is a typed error carrying the
/// message the throwing variant shows, never an exception.
/// </summary>
[TestSubject(typeof(Decoding))]
public sealed class ImportResultTests
{
    private static readonly Exercise Press = new() { Id = "press", Name = "Chest Press", Sets = 4, RepTarget = "10", Rest = "2 min" };
    private static readonly WorkoutSession Push = new() { Id = "push", Name = "Push", Exercises = [new WorkoutExercise { ExerciseId = "press" }] };

    private readonly JsonSessionPackageCodec _sessions = new();
    private readonly JsonProgramPackageCodec _programs = new();
    private readonly ReactLocalStorageMigrationAdapter _backup = new();

    public static TheoryData<string> CorruptSessions() => [Truncated(SessionJson()), WithVersion(SessionJson(), "schemaVersion", 99), ""];
    public static TheoryData<string> CorruptPrograms() => [Truncated(ProgramsJson()), WithVersion(ProgramsJson(), "schemaVersion", 99), ""];
    public static TheoryData<string> CorruptBackups() => [Truncated(BackupJson()), WithVersion(BackupJson(), "schemaVersion", 99), ""];

    [Theory, MemberData(nameof(CorruptSessions))]
    public void Session_TryExecute_ReturnsInvalidSessionPackageWithTheSameMessage(string json)
    {
        var useCase = new ImportWorkoutSessionUseCase(_sessions);

        var error = useCase.TryExecute(json).Match(_ => null, error => error)!;

        error.Code.ShouldBe(Errors.InvalidSessionPackage.Code);
        error.Detail.ShouldBe(Should.Throw<FormatException>(() => useCase.Execute(json)).Message);
    }

    [Theory, MemberData(nameof(CorruptPrograms))]
    public void Programs_TryExecute_ReturnsInvalidProgramPackageWithTheSameMessage(string json)
    {
        var useCase = new ImportWorkoutProgramsUseCase(_programs);

        var error = useCase.TryExecute(json).Match(_ => null, error => error)!;

        error.Code.ShouldBe(Errors.InvalidProgramPackage.Code);
        error.Detail.ShouldBe(Should.Throw<FormatException>(() => useCase.Execute(json)).Message);
    }

    [Theory, MemberData(nameof(CorruptBackups))]
    public void Backup_TryExecute_ReturnsInvalidBackupWithTheSameMessage(string json)
    {
        var useCase = new ImportPerformanceBackupUseCase(_backup);

        var error = useCase.TryExecute(json).Match(_ => null, error => error)!;

        error.Code.ShouldBe(Errors.InvalidBackup.Code);
        error.Detail.ShouldBe(Should.Throw<Exception>(() => useCase.Execute(json)).Message);
    }

    [Fact]
    public void SharedFile_TryExecute_TellsAnUnknownKindFromABrokenKnownOne()
    {
        var useCase = new ReadSharedFileUseCase(_programs, _sessions);

        useCase.TryExecute("""{"kind":"something-else"}""").Match(_ => "", error => error.Code).ShouldBe(Errors.IncompatibleSharedFile.Code);
        useCase.TryExecute("").Match(_ => "", error => error.Code).ShouldBe(Errors.IncompatibleSharedFile.Code);
        useCase.TryExecute(WithVersion(SessionJson(), "schemaVersion", 99)).Match(_ => "", error => error.Code).ShouldBe(Errors.InvalidSessionPackage.Code);
        useCase.TryExecute(WithVersion(ProgramsJson(), "schemaVersion", 99)).Match(_ => "", error => error.Code).ShouldBe(Errors.InvalidProgramPackage.Code);
        useCase.TryExecute("{").Match(_ => "", error => error.Detail).ShouldBe(Should.Throw<FormatException>(() => useCase.Execute("{")).Message);
    }

    [Fact]
    public void TryExecute_OnValidFiles_Succeeds()
    {
        new ImportWorkoutSessionUseCase(_sessions).TryExecute(SessionJson()).IsSuccess.ShouldBeTrue();
        new ImportWorkoutProgramsUseCase(_programs).TryExecute(ProgramsJson()).IsSuccess.ShouldBeTrue();
        new ImportPerformanceBackupUseCase(_backup).TryExecute(BackupJson()).IsSuccess.ShouldBeTrue();
        new ReadSharedFileUseCase(_programs, _sessions).TryExecute(SessionJson())
            .Match(file => file is SharedSession, _ => false).ShouldBeTrue();
    }

    private static string SessionJson() => new JsonSessionPackageCodec().Encode(new SessionPackage { Session = Push, Exercises = [Press] });

    private static string ProgramsJson() => new JsonProgramPackageCodec().Encode(new ProgramPackage
    {
        Programs = [new WorkoutProgram { Id = "p", Name = "Programme", Sessions = [Push] }], Exercises = [Press]
    });

    private static string BackupJson() => new ReactLocalStorageMigrationAdapter().ExportBackup(new PerformanceData());

    private static string Truncated(string json) => json[..(json.Length / 2)];

    private static string WithVersion(string json, string property, int version)
    {
        var node = JsonNode.Parse(json)!.AsObject();
        node[property] = version;
        return node.ToJsonString();
    }
}
