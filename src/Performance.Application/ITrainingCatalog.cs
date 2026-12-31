using Performance.Domain.Exercises;
using Performance.Domain.Programs;
namespace Performance.Application;

public interface ITrainingCatalog
{
    IReadOnlyList<Exercise> Exercises { get; }
    IReadOnlyList<WorkoutProgram> Programs { get; }
}
