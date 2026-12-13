using Performance.Application.Common.Functional;
using Performance.Application.Programs.CreateProgram;
using Performance.Application.Programs.ImportPrograms;

namespace Performance.Application.Programs;

/// <summary>Entry point of the programs feature (creation, import).</summary>
public interface IProgramsClient
{
    Task<Result<Unit>> CreateAsync(CreateProgramRequest request, CancellationToken cancellationToken = default);
    Task<Result<Unit>> ImportAsync(ImportProgramsRequest request, CancellationToken cancellationToken = default);
}
