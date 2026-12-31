using JetBrains.Annotations;
using Microsoft.Extensions.Time.Testing;
using Performance.Domain.Exercises;
using Performance.Domain.History;
using Performance.Domain.Programs;
using Performance.Domain.Workouts;
using Shouldly;
using Performance.Application.Common.Persistence;
using Performance.Application.Exercises.SaveExercise;
using Performance.Application.Workouts;

namespace Performance.Application.UnitTests.Workouts;

[TestSubject(typeof(WorkoutsClient))]
public sealed class WorkoutSessionEditingTests
{
    [Fact]
    public async Task ReplaceExerciseAsync_WithHistory_ShouldKeepPositionAndPrefillSelectedGym()
    {
        // Arrange
        var repository = new Repository(new PerformanceData { History = [Log("row", "Basic-Fit", "72,5", "12")] });
        var service = Create(repository);
        await service.Workouts.StartAsync(Session("press", "other"), "Basic-Fit");

        // Act
        var result = await service.Workouts.ReplaceExerciseAsync("press", "row");

        // Assert
        result.IsSuccess.ShouldBeTrue();
        service.Store.Data.ActiveWorkout!.Session!.Exercises.Select(item => item.ExerciseId).ShouldBe(["row", "other"]);
        service.Workouts.GetExerciseGym("row").ShouldBe("Basic-Fit");
        service.Workouts.GetSets("row")[0].ShouldBe(new TrainingSet { Weight = "72,5" });
    }

    [Fact]
    public async Task ReplaceExerciseAsync_WithUnavailableGym_ShouldSelectCompatibleGymHistory()
    {
        // Arrange
        var service = Create(new Repository(new PerformanceData { History = [Log("restricted", "Basic-Fit", "60", "8")] }));
        await service.Workouts.StartAsync(Session("press"), "One Air");

        // Act
        await service.Workouts.ReplaceExerciseAsync("press", "restricted");

        // Assert
        service.Workouts.GetExerciseGym("restricted").ShouldBe("Basic-Fit");
        service.Workouts.GetSets("restricted")[0].Weight.ShouldBe("60");
    }

    [Theory]
    [InlineData("press")]
    [InlineData("other")]
    public async Task ReplaceExerciseAsync_WithExistingExercise_ShouldRejectWithoutSaving(string replacement)
    {
        // Arrange
        var repository = new Repository();
        var service = Create(repository);
        await service.Workouts.StartAsync(Session("press", "other"), "One Air");
        var previous = service.Store.Data;

        // Act
        var result = await service.Workouts.ReplaceExerciseAsync("press", replacement);

        // Assert
        result.ErrorCode().ShouldBe("DuplicateExercise");
        service.Store.Data.ShouldBeSameAs(previous);
        repository.Writes.ShouldBe(1);
    }

    [Theory]
    [InlineData("remove")]
    [InlineData("replace")]
    public async Task ExerciseRemoval_WithDraftsInSeveralGyms_ShouldCleanOnlyAffectedExercise(string operation)
    {
        // Arrange
        var service = Create(new Repository(ActiveData()));
        await service.Store.InitializeAsync();
        var otherSets = service.Workouts.GetSets("other");

        // Act
        var result = operation == "remove" ? await service.Workouts.RemoveExerciseAsync("press") : await service.Workouts.ReplaceExerciseAsync("press", "row");

        // Assert
        result.IsSuccess.ShouldBeTrue();
        service.Store.Data.ActiveWorkout!.Draft.Keys.ShouldNotContain(key => key == "press" || key.StartsWith("press@@", StringComparison.Ordinal));
        service.Store.Data.ActiveWorkout.ExerciseGyms.ContainsKey("press").ShouldBeFalse();
        service.Store.Data.ActiveWorkout.RestDurations.ContainsKey("press").ShouldBeFalse();
        service.Store.Data.ActiveWorkout.RestEnd.ShouldBeNull();
        service.Workouts.GetSets("other").ShouldBeSameAs(otherSets);
    }

    [Theory]
    [InlineData("remove")]
    [InlineData("replace")]
    public async Task ExerciseRemoval_WithAnotherExerciseResting_ShouldPreserveThatRest(string operation)
    {
        // Arrange
        var initial = ActiveData();
        initial = initial with { ActiveWorkout = initial.ActiveWorkout! with { RestExerciseId = "other" } };
        var service = Create(new Repository(initial));

        // Act
        await (operation == "remove" ? service.Workouts.RemoveExerciseAsync("press") : service.Workouts.ReplaceExerciseAsync("press", "row"));

        // Assert
        service.Store.Data.ActiveWorkout!.RestEnd.ShouldBe(initial.ActiveWorkout.RestEnd);
        service.Store.Data.ActiveWorkout.RestExerciseId.ShouldBe("other");
    }

    [Theory]
    [InlineData(1)]
    [InlineData(4)]
    public async Task UpdateActiveExerciseAsync_WithNewSetCount_ShouldResizeAllGymDraftsPreservingRir(int count)
    {
        // Arrange
        var service = Create(new Repository(ActiveData()));

        // Act
        var result = await service.Workouts.UpdateActiveExerciseAsync(Press with { Name = "Personal press", Sets = count, Rest = "1:45", RepTarget = "8–10" });

        // Assert
        result.IsSuccess.ShouldBeTrue();
        service.Workouts.GetSets("press", "One Air").Count.ShouldBe(count);
        service.Workouts.GetSets("press", "Basic-Fit").Count.ShouldBe(count);
        service.Workouts.GetSets("press", "One Air")[0].ShouldBe(new TrainingSet { Weight = "40", Reps = "8", Rir = "2" });
        service.Workouts.GetSets("press", "Basic-Fit")[0].ShouldBe(new TrainingSet { Weight = "50", Reps = "10" });
        service.Store.Data.ActiveWorkout!.Draft.ContainsKey("press").ShouldBeFalse();
        service.Store.Data.ActiveWorkout.Session!.Exercises[0].Sets.ShouldBe(count);
        service.Workouts.GetRestSeconds("press").ShouldBe(105);
        service.Exercises.All.Single(item => item.Id == "press").Name.ShouldBe("Personal press");
    }

    [Fact]
    public async Task UpdateActiveExerciseAsync_WhenGrowingSets_ShouldAppendEmptySets()
    {
        // Arrange
        var service = Create(new Repository(ActiveData()));

        // Act
        await service.Workouts.UpdateActiveExerciseAsync(Press with { Sets = 4 });

        // Assert
        service.Workouts.GetSets("press", "One Air").Skip(2).ShouldBe([new TrainingSet(), new TrainingSet()]);
    }

    [Fact]
    public async Task UpdateActiveExerciseAsync_WhenGymsChange_ShouldRetainOldDraftAndChooseAvailableGym()
    {
        // Arrange
        var service = Create(new Repository(ActiveData()));

        // Act
        await service.Workouts.UpdateActiveExerciseAsync(Press with { Variants = [new GymVariant { Gym = "Basic-Fit" }] });

        // Assert
        service.Workouts.GetExerciseGym("press").ShouldBe("Basic-Fit");
        service.Workouts.GetSets("press", "One Air")[0].Reps.ShouldBe("8");
    }

    [Fact]
    public async Task CreateAndAddExerciseAsync_WithNewDefinition_ShouldPersistCatalogAndActiveSessionTogether()
    {
        // Arrange
        var repository = new Repository();
        var service = Create(repository);
        await service.Workouts.StartAsync(Session("press"), "One Air");

        // Act
        var result = await service.Workouts.CreateAndAddExerciseAsync(new Exercise { Id = "", Name = "Cable curl", Sets = 3, Rest = "1:15", Variants = [new GymVariant { Gym = "Toutes" }] });

        // Assert
        result.IsSuccess.ShouldBeTrue();
        var exercise = service.Store.Data.Exercises.ShouldHaveSingleItem();
        exercise.Id.ShouldNotBeNullOrWhiteSpace();
        exercise.IsCustom.ShouldBeTrue();
        service.Store.Data.ActiveWorkout!.Session!.Exercises[1].ExerciseId.ShouldBe(exercise.Id);
        service.Workouts.GetSets(exercise.Id).ShouldBe([new TrainingSet(), new TrainingSet(), new TrainingSet()]);
        repository.Writes.ShouldBe(2);
    }

    [Fact]
    public async Task CreateAndReplaceExerciseAsync_WithNewDefinition_ShouldTakeReplacedPositionAndDropOldExercise()
    {
        // Arrange
        var service = Create(new Repository());
        await service.Workouts.StartAsync(Session("other", "press"), "One Air");

        // Act
        var result = await service.Workouts.CreateAndReplaceExerciseAsync("other", new Exercise { Id = "", Name = "Cable curl", Sets = 3, Rest = "1:15", Variants = [new GymVariant { Gym = "Toutes" }] });

        // Assert
        result.IsSuccess.ShouldBeTrue();
        var created = service.Store.Data.Exercises.ShouldHaveSingleItem();
        var plans = service.Store.Data.ActiveWorkout!.Session!.Exercises;
        plans.Select(plan => plan.ExerciseId).ShouldBe([created.Id, "press"]);
        plans.Select(plan => plan.Order).ShouldBe([0, 1]);
        service.Store.Data.ActiveWorkout.Draft.Keys.ShouldNotContain(key => key.StartsWith("other@@", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("press", 1, "other,press")]
    [InlineData("other", -1, "other,press")]
    [InlineData("press", -1, "press,other")]
    [InlineData("other", 1, "press,other")]
    public async Task MoveExerciseAsync_ShouldSwapNeighbourAndClampAtEdges(string id, int offset, string expected)
    {
        // Arrange
        var service = Create(new Repository());
        await service.Workouts.StartAsync(Session("press", "other"), "One Air");

        // Act
        var result = await service.Workouts.MoveExerciseAsync(id, offset);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        var plans = service.Store.Data.ActiveWorkout!.Session!.Exercises;
        string.Join(',', plans.Select(plan => plan.ExerciseId)).ShouldBe(expected);
        plans.Select(plan => plan.Order).ShouldBe([0, 1]);
    }

    [Theory]
    [InlineData("press", "Brand new")]
    [InlineData("new", "PRÉSS")]
    [InlineData("new", "  Press  ")]
    public async Task CreateAndAddExerciseAsync_WithIdOrNameCollision_ShouldRejectWithoutSaving(string id, string name)
    {
        // Arrange
        var repository = new Repository();
        var service = Create(repository);
        await service.Workouts.StartAsync(Session("press"), "One Air");

        // Act
        var result = await service.Workouts.CreateAndAddExerciseAsync(Press with { Id = id, Name = name });

        // Assert
        result.ErrorCode().ShouldBe("ExerciseAlreadyExists");
        repository.Writes.ShouldBe(1);
        service.Store.Data.Exercises.ShouldBeEmpty();
    }

    [Fact]
    public async Task CreateAndAddExerciseAsync_WithConcurrentSameName_ShouldCreateOnlyOnce()
    {
        // Arrange
        var repository = new Repository { YieldWrites = true };
        var service = Create(repository);
        await service.Workouts.StartAsync(Session("press"), "One Air");

        // Act
        var results = await Task.WhenAll(service.Workouts.CreateAndAddExerciseAsync(Press with { Id = "first", Name = "Curl" }),
            service.Workouts.CreateAndAddExerciseAsync(Press with { Id = "second", Name = "Curl" }));

        // Assert
        results.Count(result => result.IsSuccess).ShouldBe(1);
        results.Count(result => result.ErrorCode() == "ExerciseAlreadyExists").ShouldBe(1);
        repository.Writes.ShouldBe(2);
    }

    [Theory]
    [InlineData("remove")]
    [InlineData("replace")]
    [InlineData("edit")]
    [InlineData("create")]
    public async Task SessionMutation_WhenPersistenceFails_ShouldNotPublishAnyChange(string operation)
    {
        // Arrange
        var original = ActiveData();
        var repository = new Repository(original) { FailWrites = true };
        var service = Create(repository);
        await service.Store.InitializeAsync();
        var notifications = 0;
        service.Store.DataChanged += _ => notifications++;

        // Act
        var result = await Mutate(service, operation);

        // Assert
        result.ErrorCode().ShouldBe("PersistenceFailed");
        service.Store.Data.ShouldBeSameAs(original);
        repository.Stored.ShouldBeSameAs(original);
        notifications.ShouldBe(0);
    }

    [Theory]
    [InlineData("remove")]
    [InlineData("replace")]
    [InlineData("edit")]
    [InlineData("create")]
    public async Task SessionMutation_WithoutWorkout_ShouldReject(string operation)
    {
        // Arrange
        var service = Create(new Repository());

        // Act
        var result = await Mutate(service, operation);

        // Assert
        result.ErrorCode().ShouldBe("NoActiveWorkout");
    }

    [Theory]
    [InlineData(0, "", "Name")]
    [InlineData(21, "", "Name")]
    [InlineData(2, "javascript:alert(1)", "Name")]
    [InlineData(2, "", " ")]
    public async Task UpdateActiveExerciseAsync_WithInvalidDefinition_ShouldReject(int sets, string link, string name)
    {
        // Arrange
        var service = Create(new Repository(ActiveData()));

        // Act
        var result = await service.Workouts.UpdateActiveExerciseAsync(Press with { Sets = sets, Link = link, Name = name });

        // Assert
        result.ErrorCode().ShouldBe("InvalidExercise");
    }

    [Theory]
    [InlineData("edit", "0:00")]
    [InlineData("edit", "0:14")]
    [InlineData("edit", "10:01")]
    [InlineData("edit", "0:75")]
    [InlineData("edit", "999999999:00")]
    [InlineData("edit", "")]
    [InlineData("edit", "invalid")]
    [InlineData("create", "0:00")]
    [InlineData("create", "0:14")]
    [InlineData("create", "10:01")]
    [InlineData("create", "0:75")]
    [InlineData("create", "999999999:00")]
    [InlineData("create", "")]
    [InlineData("create", "invalid")]
    public async Task EditableMutation_WithInvalidRest_ShouldRejectWithoutSaving(string operation, string rest)
    {
        // Arrange
        var initial = ActiveData();
        var repository = new Repository(initial);
        var service = Create(repository);
        var candidate = Press with { Rest = rest };

        // Act
        var result = await EditOrCreate(service, operation, candidate);

        // Assert
        result.ErrorCode().ShouldBe("InvalidExercise");
        service.Store.Data.ShouldBeSameAs(initial);
        repository.Writes.ShouldBe(0);
    }

    [Theory]
    [InlineData("edit", "0:15", 15)]
    [InlineData("edit", "10:00", 600)]
    [InlineData("create", "0:15", 15)]
    [InlineData("create", "10:00", 600)]
    public async Task EditableMutation_WithBoundaryRest_ShouldPreserveExactDuration(string operation, string rest, int expected)
    {
        // Arrange
        var service = Create(new Repository(ActiveData()));

        // Act
        var result = await EditOrCreate(service, operation, Press with { Rest = rest });

        // Assert
        result.IsSuccess.ShouldBeTrue();
        var exerciseId = operation == "edit" ? "press" : "curl";
        service.Workouts.GetRestSeconds(exerciseId).ShouldBe(expected);
    }

    [Theory]
    [InlineData("edit")]
    [InlineData("create")]
    public async Task EditableMutation_WithNoGym_ShouldRejectWithoutSaving(string operation)
    {
        // Arrange
        var repository = new Repository(ActiveData());
        var service = Create(repository);

        // Act
        var result = await EditOrCreate(service, operation, Press with { Variants = [] });

        // Assert
        result.ErrorCode().ShouldBe("InvalidExercise");
        repository.Writes.ShouldBe(0);
    }

    [Theory]
    [InlineData("edit", "")]
    [InlineData("edit", " ")]
    [InlineData("create", "")]
    [InlineData("create", " ")]
    public async Task EditableMutation_WithBlankGym_ShouldRejectWithoutSaving(string operation, string gym)
    {
        // Arrange
        var repository = new Repository(ActiveData());
        var service = Create(repository);

        // Act
        var result = await EditOrCreate(service, operation, Press with { Variants = [new GymVariant { Gym = gym }] });

        // Assert
        result.ErrorCode().ShouldBe("InvalidExercise");
        repository.Writes.ShouldBe(0);
    }

    [Fact]
    public async Task SaveExerciseAsync_WithLegacyRestLabelAndImplicitGym_ShouldRemainCompatible()
    {
        // Arrange
        var service = Create(new Repository());

        // Act
        var result = await service.Exercises.SaveAsync(new SaveExerciseRequest(Press with { Rest = "2–3 min", Variants = [] }));

        // Assert
        result.IsSuccess.ShouldBeTrue();
        service.Store.Data.Exercises.ShouldHaveSingleItem().Rest.ShouldBe("2–3 min");
    }

    [Fact]
    public async Task AddSetAsync_ShouldAppendSetWithLastWeightOnlyInSelectedGym()
    {
        // Arrange
        var repository = new Repository(ActiveData());
        var service = Create(repository);
        await service.Store.InitializeAsync();
        var otherGymSets = service.Workouts.GetSets("press", "Basic-Fit");

        // Act
        var result = await service.Workouts.AddSetAsync("press");

        // Assert
        result.IsSuccess.ShouldBeTrue();
        service.Workouts.GetSets("press").ShouldBe([new TrainingSet { Weight = "40", Reps = "8", Rir = "2" },
            new TrainingSet { Weight = "42", Reps = "9" }, new TrainingSet { Weight = "42" }]);
        service.Workouts.GetSets("press", "Basic-Fit").ShouldBe(otherGymSets);
        repository.Stored.ShouldBeSameAs(service.Store.Data);
    }

    [Fact]
    public async Task AddSetAsync_AtTwentySets_ShouldRejectWithoutSaving()
    {
        // Arrange
        var initial = ActiveData();
        var draft = new Dictionary<string, IReadOnlyList<TrainingSet>>(initial.ActiveWorkout!.Draft)
            { ["press"] = Enumerable.Range(0, 20).Select(_ => new TrainingSet()).ToArray() };
        var repository = new Repository(initial with { ActiveWorkout = initial.ActiveWorkout with { Draft = draft } });
        var service = Create(repository);
        await service.Store.InitializeAsync();
        var previous = service.Store.Data;

        // Act
        var result = await service.Workouts.AddSetAsync("press");

        // Assert
        result.ErrorCode().ShouldBe("SetLimit");
        service.Store.Data.ShouldBeSameAs(previous);
        repository.Writes.ShouldBe(0);
    }

    [Fact]
    public async Task RemoveSetAsync_ShouldRemoveOnlyTargetedSetInSelectedGym()
    {
        // Arrange
        var repository = new Repository(ActiveData());
        var service = Create(repository);
        await service.Store.InitializeAsync();
        var otherGymSets = service.Workouts.GetSets("press", "Basic-Fit");

        // Act
        var result = await service.Workouts.RemoveSetAsync("press", 0);

        // Assert
        result.IsSuccess.ShouldBeTrue();
        service.Workouts.GetSets("press").ShouldBe([new TrainingSet { Weight = "42", Reps = "9" }]);
        service.Workouts.GetSets("press", "Basic-Fit").ShouldBe(otherGymSets);
        repository.Stored.ShouldBeSameAs(service.Store.Data);
    }

    [Theory]
    [InlineData("other", 0, "LastSet")]
    [InlineData("press", 2, "InvalidSetIndex")]
    [InlineData("press", -1, "InvalidSetIndex")]
    [InlineData("row", 0, "UnknownExercise")]
    public async Task RemoveSetAsync_WithInvalidTarget_ShouldRejectWithoutSaving(string exerciseId, int index, string error)
    {
        // Arrange
        var repository = new Repository(ActiveData());
        var service = Create(repository);
        await service.Store.InitializeAsync();
        var previous = service.Store.Data;

        // Act
        var result = await service.Workouts.RemoveSetAsync(exerciseId, index);

        // Assert
        result.ErrorCode().ShouldBe(error);
        service.Store.Data.ShouldBeSameAs(previous);
        repository.Writes.ShouldBe(0);
    }

    [Fact]
    public async Task AddSetAsync_WithUnknownExercise_ShouldReject()
    {
        // Arrange
        var service = Create(new Repository(ActiveData()));
        await service.Store.InitializeAsync();

        // Act
        var result = await service.Workouts.AddSetAsync("row");

        // Assert
        result.ErrorCode().ShouldBe("UnknownExercise");
    }

    private static Task<Result<Unit>> EditOrCreate(ApplicationClients service, string operation, Exercise exercise) =>
        operation == "edit" ? service.Workouts.UpdateActiveExerciseAsync(exercise)
            : service.Workouts.CreateAndAddExerciseAsync(exercise with { Id = "curl", Name = "Curl" });

    private static Task<Result<Unit>> Mutate(ApplicationClients service, string operation) => operation switch
    {
        "remove" => service.Workouts.RemoveExerciseAsync("press"),
        "replace" => service.Workouts.ReplaceExerciseAsync("press", "row"),
        "edit" => service.Workouts.UpdateActiveExerciseAsync(Press with { Sets = 3 }),
        _ => service.Workouts.CreateAndAddExerciseAsync(Press with { Id = "curl", Name = "Curl" })
    };

    private static readonly Exercise Press = new() { Id = "press", Name = "Press", Sets = 2, Rest = "1:30", Variants = [new GymVariant { Gym = "Toutes" }] };
    private static WorkoutSession Session(params string[] ids) => new()
    {
        Id = "upper", Name = "Upper", Exercises = ids.Select((id, order) => new WorkoutExercise { ExerciseId = id, Order = order }).ToArray()
    };
    private static TrainingSessionLog Log(string id, string gym, string weight, string reps) => new()
    {
        Id = "history", SessionId = "upper", Date = new DateTimeOffset(2026, 10, 2, 12, 0, 0, TimeSpan.Zero),
        Exercises = [new ExercisePerformance { ExerciseId = id, Gym = gym, Sets = [new TrainingSet { Weight = weight, Reps = reps, Rir = "3" }] }]
    };
    private static PerformanceData ActiveData() => new()
    {
        ActiveWorkout = new ActiveWorkout
        {
            Session = Session("press", "other"), DefaultGym = "One Air", StartedAt = DateTimeOffset.UnixEpoch,
            Draft = new Dictionary<string, IReadOnlyList<TrainingSet>>
            {
                ["press"] = [new TrainingSet { Weight = "40", Reps = "8", Rir = "2" }, new TrainingSet { Weight = "42", Reps = "9" }],
                ["press@@Basic-Fit"] = [new TrainingSet { Weight = "50", Reps = "10" }, new TrainingSet()],
                ["other@@One Air"] = [new TrainingSet { Weight = "10", Reps = "12" }]
            },
            ExerciseGyms = new Dictionary<string, string> { ["press"] = "One Air", ["other"] = "One Air" },
            RestDurations = new Dictionary<string, int> { ["press"] = 120, ["other"] = 60 },
            RestEnd = DateTimeOffset.MaxValue, RestExerciseId = "press"
        }
    };
    private static ApplicationClients Create(Repository repository) => new(repository, new Catalog(), new FakeTimeProvider());
    private sealed class Catalog : ITrainingCatalog
    {
        public IReadOnlyList<Exercise> Exercises => [Press, new Exercise { Id = "row", Name = "Row", Sets = 3 },
            new Exercise { Id = "other", Name = "Other" }, new Exercise { Id = "restricted", Name = "Restricted", Variants = [new GymVariant { Gym = "Basic-Fit" }] }];
        public IReadOnlyList<WorkoutProgram> Programs => [];
    }
    private sealed class Repository(PerformanceData? initial = null) : IPerformanceDataRepository
    {
        public PerformanceData Stored { get; private set; } = initial ?? new();
        public bool FailWrites { get; init; }
        public bool YieldWrites { get; init; }
        public int Writes { get; private set; }
        public ValueTask<PerformanceData> LoadAsync(CancellationToken cancellationToken = default) => ValueTask.FromResult(Stored);
        public async ValueTask SaveAsync(PerformanceData data, CancellationToken cancellationToken = default)
        {
            if (FailWrites) throw new IOException("Simulated write failure");
            if (YieldWrites) await Task.Yield();
            Stored = data;
            Writes++;
        }
    }
}
