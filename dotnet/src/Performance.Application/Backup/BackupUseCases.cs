namespace Performance.Application.Backup;

public sealed class ImportReactLocalStorageUseCase(IBackupCodec adapter)
{
    public PerformanceData Execute(IReadOnlyDictionary<string, string?> localStorage) => adapter.Import(localStorage);
}

public sealed class ExportReactLocalStorageUseCase(IBackupCodec adapter)
{
    public IReadOnlyDictionary<string, string> Execute(PerformanceData data) => adapter.Export(data);
}

public sealed class ImportPerformanceBackupUseCase(IBackupCodec adapter)
{
    public PerformanceData Execute(string json) => adapter.ImportBackup(json);
}

public sealed class ExportPerformanceBackupUseCase(IBackupCodec adapter)
{
    public string Execute(PerformanceData data) => adapter.ExportBackup(data);
}
