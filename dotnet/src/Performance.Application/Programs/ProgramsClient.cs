using Performance.Application.Common.Functional;
using Performance.Application.Common.Persistence;
using Performance.Application.Programs.CreateProgram;
using Performance.Application.Programs.ImportPrograms;

namespace Performance.Application.Programs;

public sealed class ProgramsClient(IPerformanceStore store, ITrainingCatalog catalog) : IProgramsClient
{
    public Task<Result<Unit>> CreateAsync(CreateProgramRequest request, CancellationToken cancellationToken = default) =>
        store.MutateAsync(data => CreateProgramHandler.Handle(data, catalog, request), cancellationToken);

    public Task<Result<Unit>> ImportAsync(ImportProgramsRequest request, CancellationToken cancellationToken = default) =>
        store.MutateAsync(data => ImportProgramsHandler.Handle(data, catalog, request), cancellationToken);
}
