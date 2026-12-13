using JetBrains.Annotations;
using Microsoft.Extensions.DependencyInjection;
using Performance.Application.Common.Persistence;
using Performance.Application.Sessions;
using Performance.Application.Sessions.Categories;
using Performance.Domain.Exercises;
using Performance.Domain.Programs;
using Shouldly;
using Performance.Application.Backup;
using Performance.Application.Programs.Sharing;
using Performance.Application.Sessions.Sharing;
using Performance.Application.Sharing;

namespace Performance.Application.UnitTests;

[TestSubject(typeof(DependencyInjection))]
public sealed class DependencyInjectionTests
{
    [Fact]
    public void AddApplicationFeatures_ResolvesEveryServiceFromTheHostPorts()
    {
        var services = new ServiceCollection()
            .AddSingleton<IPerformanceDataRepository, Repository>()
            .AddSingleton<ITrainingCatalog, Catalog>()
            .AddSingleton<IProgramPackageCodec>(new Codecs())
            .AddSingleton<ISessionPackageCodec>(new Codecs())
            .AddSingleton<IBackupCodec>(new Codecs())
            .AddSingleton(TimeProvider.System)
            .AddApplicationFeatures();

        using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });

        var store = provider.GetRequiredService<IPerformanceStore>();
        provider.GetRequiredService<WorkoutStateService>().Data.ShouldBeSameAs(store.Data);
        provider.GetRequiredService<ISessionCategoriesClient>().ShouldNotBeNull();
        provider.GetRequiredService<ISessionsClient>().ShouldNotBeNull();
        provider.GetRequiredService<Performance.Application.Workouts.IWorkoutsClient>().ShouldNotBeNull();
        provider.GetRequiredService<Performance.Application.Settings.ISettingsClient>().ShouldNotBeNull();
        provider.GetRequiredService<Performance.Application.Exercises.IExercisesClient>().ShouldNotBeNull();
        provider.GetRequiredService<Performance.Application.History.IHistoryClient>().ShouldNotBeNull();
        provider.GetRequiredService<Performance.Application.Programs.IProgramsClient>().ShouldNotBeNull();
        provider.GetRequiredService<ReadSharedFileUseCase>().ShouldNotBeNull();
        provider.GetRequiredService<ExportPerformanceBackupUseCase>().ShouldNotBeNull();
    }

    private sealed class Repository : IPerformanceDataRepository
    {
        public ValueTask<PerformanceData> LoadAsync(CancellationToken cancellationToken = default) => ValueTask.FromResult(new PerformanceData());
        public ValueTask SaveAsync(PerformanceData data, CancellationToken cancellationToken = default) => ValueTask.CompletedTask;
    }

    private sealed class Catalog : ITrainingCatalog
    {
        public IReadOnlyList<Exercise> Exercises => [];
        public IReadOnlyList<WorkoutProgram> Programs => [];
    }

    private sealed class Codecs : IProgramPackageCodec, ISessionPackageCodec, IBackupCodec
    {
        ProgramPackage IProgramPackageCodec.Decode(string json) => throw new NotSupportedException();
        string IProgramPackageCodec.Encode(ProgramPackage package) => throw new NotSupportedException();
        SessionPackage ISessionPackageCodec.Decode(string json) => throw new NotSupportedException();
        string ISessionPackageCodec.Encode(SessionPackage package) => throw new NotSupportedException();
        public PerformanceData Import(IReadOnlyDictionary<string, string?> localStorage) => throw new NotSupportedException();
        public IReadOnlyDictionary<string, string> Export(PerformanceData data) => throw new NotSupportedException();
        public PerformanceData ImportBackup(string json) => throw new NotSupportedException();
        public string ExportBackup(PerformanceData data) => throw new NotSupportedException();
    }
}
