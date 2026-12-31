namespace Performance.Application.Backup;

/// <summary>
/// Reads and writes the backup file and the legacy React localStorage keys (the format the web app used, kept byte-compatible).
/// </summary>
public interface IBackupCodec
{
    PerformanceData Import(IReadOnlyDictionary<string, string?> localStorage);
    IReadOnlyDictionary<string, string> Export(PerformanceData data);
    PerformanceData ImportBackup(string json);
    string ExportBackup(PerformanceData data);
}
