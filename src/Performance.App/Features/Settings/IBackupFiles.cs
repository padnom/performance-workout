namespace Performance.App.Features.Settings;

public interface IBackupFiles
{
    Task<string?> PickBackupAsync(CancellationToken cancellationToken = default);
    Task ShareBackupAsync(string json, CancellationToken cancellationToken = default);
}
