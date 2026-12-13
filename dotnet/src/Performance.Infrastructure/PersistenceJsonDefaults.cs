using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization.Metadata;
using Performance.Application;
using Performance.Domain;

namespace Performance.Infrastructure;

/// <summary>
/// Reads <see cref="PerformanceData"/> with source-generated metadata while keeping the reflection-era rule
/// that a member absent from the JSON keeps its C# initializer (for example <c>Exercise.Sets = 4</c> or
/// <c>OptionalExercises = []</c>). The source generator builds init-only records through an object initializer
/// and would otherwise set every absent member to <c>default</c>. Absent, non-required members are filled from
/// a freshly built default instance before deserializing; members written as explicit <c>null</c> stay null so
/// backup validation still rejects them.
/// </summary>
internal static class PersistenceJsonDefaults
{
    // One entry per object type reachable from PerformanceData. A type missing here is simply not filled.
    private static readonly Dictionary<Type, Func<object>> Templates = new()
    {
        [typeof(PerformanceData)] = () => new PerformanceData(),
        [typeof(Exercise)] = () => new Exercise { Id = "", Name = "" },
        [typeof(GymVariant)] = () => new GymVariant { Gym = "" },
        [typeof(WorkoutProgram)] = () => new WorkoutProgram { Id = "", Name = "" },
        [typeof(WorkoutSession)] = () => new WorkoutSession { Id = "", Name = "" },
        [typeof(WorkoutExercise)] = () => new WorkoutExercise { ExerciseId = "" },
        [typeof(TrainingSet)] = () => new TrainingSet(),
        [typeof(ExercisePerformance)] = () => new ExercisePerformance { ExerciseId = "" },
        [typeof(TrainingSessionLog)] = () => new TrainingSessionLog { Id = "", SessionId = "" },
        [typeof(ActiveWorkout)] = () => new ActiveWorkout(),
    };

    public static PerformanceData? Deserialize(string json)
    {
        var context = PersistenceJsonContext.Default;
        var root = JsonNode.Parse(json);
        Fill(root, context.PerformanceData, context);
        return root.Deserialize(context.PerformanceData);
    }

    private static void Fill(JsonNode? node, JsonTypeInfo info, PersistenceJsonContext context)
    {
        switch (info.Kind)
        {
            case JsonTypeInfoKind.Object when node is JsonObject obj:
                var template = Templates.TryGetValue(info.Type, out var create) ? create() : null;
                foreach (var property in info.Properties)
                {
                    var propertyInfo = context.GetTypeInfo(property.PropertyType);
                    if (Find(obj, property.Name) is { } key)
                    {
                        if (propertyInfo is not null) Fill(obj[key], propertyInfo, context);
                    }
                    else if (template is not null && !property.IsRequired && property.Get is not null && propertyInfo is not null)
                    {
                        obj[property.Name] = JsonSerializer.SerializeToNode(property.Get(template), propertyInfo);
                    }
                }
                break;
            case JsonTypeInfoKind.Enumerable when node is JsonArray array && info.ElementType is { } elementType:
                if (context.GetTypeInfo(elementType) is { } elementInfo)
                    foreach (var item in array) Fill(item, elementInfo, context);
                break;
            case JsonTypeInfoKind.Dictionary when node is JsonObject map && info.ElementType is { } valueType:
                if (context.GetTypeInfo(valueType) is { } valueInfo)
                    foreach (var (_, value) in map) Fill(value, valueInfo, context);
                break;
        }
    }

    // Reading is case-insensitive (PropertyNameCaseInsensitive), so presence must be too.
    private static string? Find(JsonObject obj, string name)
    {
        foreach (var (key, _) in obj)
            if (string.Equals(key, name, StringComparison.OrdinalIgnoreCase)) return key;
        return null;
    }
}
