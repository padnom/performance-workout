using JetBrains.Annotations;
using Performance.Application.Common.Persistence;
using Performance.Application.Settings;
using Shouldly;

namespace Performance.Application.UnitTests.Settings;

[TestSubject(typeof(SettingsClient))]
public sealed class SettingsClientTests
{
    [Fact]
    public void CurrentGym_FallsBackToTheLegacyKeyThenOneAir()
    {
        SettingsRules.CurrentGym(new PerformanceData()).ShouldBe("One Air");
        SettingsRules.CurrentGym(new PerformanceData { Settings = new Dictionary<string, string> { ["workoutGym"] = "Basic-Fit" } }).ShouldBe("Basic-Fit");
    }

    [Fact]
    public async Task Mutations_WriteTheSameKeysAsBefore()
    {
        var store = new PerformanceStore(new Repository());
        var client = new SettingsClient(store);

        (await client.SetGymAsync("Basic-Fit")).IsSuccess.ShouldBeTrue();
        (await client.SetRestNotificationsAsync(true)).IsSuccess.ShouldBeTrue();
        (await client.MarkReleaseNotesSeenAsync("1.12.0")).IsSuccess.ShouldBeTrue();

        store.Data.Settings["training-workout-gym"].ShouldBe("Basic-Fit");
        store.Data.Settings["training-rest-notifications-enabled"].ShouldBe("True");
        store.Data.Settings["app-release-notes-seen"].ShouldBe("1.12.0");
        client.CurrentGym.ShouldBe("Basic-Fit");
        client.RestNotificationsEnabled.ShouldBeTrue();
        client.ReleaseNotesSeenVersion.ShouldBe("1.12.0");
    }

    [Fact]
    public async Task SetGymAsync_RejectsABlankGym() =>
        (await new SettingsClient(new PerformanceStore(new Repository())).SetGymAsync(" "))
            .Match(_ => "", error => error.Code).ShouldBe("InvalidGym");

    private sealed class Repository : IPerformanceDataRepository
    {
        public ValueTask<PerformanceData> LoadAsync(CancellationToken cancellationToken = default) => ValueTask.FromResult(new PerformanceData());
        public ValueTask SaveAsync(PerformanceData saved, CancellationToken cancellationToken = default) => ValueTask.CompletedTask;
    }
}
