using Performance.Application.Common.Functional;
using Performance.Application.Common.Persistence;
using Performance.Application.Programs.CreateProgram;
using Performance.Application.Programs.ImportPrograms;
using Performance.Domain.Programs;

namespace Performance.Application.Programs;

public sealed class ProgramsClient(IPerformanceStore store, ITrainingCatalog catalog) : IProgramsClient
{
    private readonly Lock _lock = new();
    private IReadOnlyList<WorkoutProgram>? _source;
    private IReadOnlyList<WorkoutProgram> _programs = [];

    public IReadOnlyList<WorkoutProgram> Programs => ProgramsIn(store.Data);

    public IReadOnlyList<WorkoutProgram> ProgramsIn(PerformanceData data)
    {
        lock (_lock)
        {
            if (ReferenceEquals(_source, data.Programs)) return _programs;
            _programs = catalog.Programs.Concat(data.Programs).GroupBy(program => program.Id, StringComparer.Ordinal)
                .Select(group => group.Last()).ToArray();
            _source = data.Programs;
            return _programs;
        }
    }

    public Task<Result<Unit>> CreateAsync(CreateProgramRequest request, CancellationToken cancellationToken = default) =>
        store.MutateAsync(data => CreateProgramHandler.Handle(data, catalog, request), cancellationToken);

    public Task<Result<Unit>> ImportAsync(ImportProgramsRequest request, CancellationToken cancellationToken = default) =>
        store.MutateAsync(data => ImportProgramsHandler.Handle(data, catalog, request), cancellationToken);
}
