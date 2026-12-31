namespace Performance.Application.Common.Persistence;

public interface IJsonDocumentStore
{
    ValueTask<string?> ReadAsync(CancellationToken cancellationToken = default);
    ValueTask WriteAsync(string json, CancellationToken cancellationToken = default);
}
