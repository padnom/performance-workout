using JetBrains.Annotations;
using Performance.Application.Sessions.Categories;
using Performance.Domain.Exercises;
using Performance.Domain.Programs;
using Shouldly;
using Performance.Application.Common.Persistence;
using Performance.Application.Settings;
using Performance.Application.Sessions.Categories.ToggleCategory;

namespace Performance.Application.UnitTests.Sessions.Categories;

/// <summary>
/// QA: the categories setting is stored in backups and on the phone. Its JSON must stay byte for byte what 1.12.0 wrote
/// (captured from main before the feature moved), and what 1.12.0 wrote must read back the same.
/// </summary>
[TestSubject(typeof(SessionCategoryRules))]
public sealed class SessionCategoriesJsonCompatibilityTests
{
    // STJ escapes "&" and "é" as \u sequences; placeholders keep them readable here.
    private static readonly string Written112 =
        """{"Categories":[{"Id":"legs","Name":null,"DisplayName":"Jambes"},{"Id":"upper","Name":"Haut","DisplayName":"Haut"},{"Id":"back","Name":null,"DisplayName":"Dos"},{"Id":"chest-shoulders","Name":null,"DisplayName":"Pecs AMP EACUTEpaules"},{"Id":"arms","Name":null,"DisplayName":"Bras"},{"Id":"full-body","Name":null,"DisplayName":"Full body"}],"Assignments":{"s1":["legs"]}}"""
            .Replace("AMP", "\\u0026", StringComparison.Ordinal).Replace("EACUTE", "\\u00E9", StringComparison.Ordinal);

    [Fact]
    public async Task Write_ProducesTheSameJsonAs112()
    {
        using (DisplayLanguage.Use("fr-FR"))
        {
            var service = new ApplicationClients(new Repository(), new Catalog(), TimeProvider.System);
            await service.Store.InitializeAsync();
            (await service.Categories.ToggleAsync(new ToggleCategoryRequest("s1", "legs"))).IsSuccess.ShouldBeTrue();
            (await service.Categories.RenameAsync("upper", "Haut")).IsSuccess.ShouldBeTrue();

            service.Store.Data.Settings[SessionCategoryRules.Setting].ShouldBe(Written112);
        }
    }

    [Fact]
    public void Read_UnderstandsWhat112Wrote()
    {
        var data = new PerformanceData { Settings = new Dictionary<string, string> { ["training-session-categories"] = Written112 } };

        var state = SessionCategoryRules.Read(data);

        state.Categories.Select(category => category.Id).ShouldBe(["legs", "upper", "back", "chest-shoulders", "arms", "full-body"]);
        state.Categories[1].Name.ShouldBe("Haut");
        state.Categories[0].Name.ShouldBeNull();
        SessionCategoryRules.CategoryIdsOf(state, "s1").ShouldBe(["legs"]);
    }

    private sealed class Repository : IPerformanceDataRepository
    {
        private PerformanceData _data = new();
        public ValueTask<PerformanceData> LoadAsync(CancellationToken cancellationToken = default) => ValueTask.FromResult(_data);
        public ValueTask SaveAsync(PerformanceData data, CancellationToken cancellationToken = default) { _data = data; return ValueTask.CompletedTask; }
    }

    private sealed class Catalog : ITrainingCatalog
    {
        public IReadOnlyList<Exercise> Exercises => [];
        public IReadOnlyList<WorkoutProgram> Programs => [new() { Id = "p1", Name = "P", Sessions = [new() { Id = "s1", Name = "S" }] }];
    }
}
