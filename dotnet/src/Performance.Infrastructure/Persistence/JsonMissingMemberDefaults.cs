using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization.Metadata;
using Performance.Application;
using Performance.Domain.Exercises;
using Performance.Domain.History;
using Performance.Domain.Programs;
using Performance.Domain.Workouts;
using Performance.Application.Programs.Sharing;
using Performance.Application.Sessions.Sharing;
namespace Performance.Infrastructure.Persistence;

/// <summary>
/// Reads personal data and shared packages with source-generated metadata while keeping the reflection-era rule
/// that a member absent from the JSON keeps its C# initializer (for example <c>Exercise.Sets = 4</c> or
/// <c>OptionalExercises = []</c>). The source generator builds init-only records through an object initializer
/// and would otherwise set every absent member to <c>default</c>. Absent, non-required members are filled from
/// a freshly built default instance before deserializing; members written as explicit <c>null</c> stay null so
/// backup validation still rejects them.
/// </summary>
internal static class JsonMissingMemberDefaults
{
    // One entry per object type reachable from PerformanceData, ProgramPackage and SessionPackage.
    // A type missing here is simply not filled.
    private static readonly Dictionary<Type, Func<object>> Templates = new()
    {
        [typeof(PerformanceData)] = () => new PerformanceData(),
        [typeof(ProgramPackage)] = () => new ProgramPackage(),
        [typeof(SessionPackage)] = () => new SessionPackage { Session = new WorkoutSession { Id = "", Name = "" } },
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

    public static T? Deserialize<T>(string json, JsonTypeInfo<T> typeInfo, JsonDocumentOptions documentOptions = default)
    {
        var root = JsonNode.Parse(json, documentOptions: documentOptions);
        Fill(root, typeInfo, typeInfo.Options);
        return root.Deserialize(typeInfo);
    }

    private static void Fill(JsonNode? node, JsonTypeInfo info, JsonSerializerOptions options)
    {
        switch (info.Kind)
        {
            case JsonTypeInfoKind.Object when node is JsonObject obj:
                var template = Templates.TryGetValue(info.Type, out var create) ? create() : null;
                foreach (var property in info.Properties)
                {
                    var propertyInfo = TypeInfo(options, property.PropertyType);
                    if (Find(obj, property.Name, options.PropertyNameCaseInsensitive) is { } key)
                    {
                        if (propertyInfo is not null) Fill(obj[key], propertyInfo, options);
                    }
                    else if (template is not null && !property.IsRequired && property.Get is not null && propertyInfo is not null)
                    {
                        obj[property.Name] = JsonSerializer.SerializeToNode(property.Get(template), propertyInfo);
                    }
                }
                break;
            case JsonTypeInfoKind.Enumerable when node is JsonArray array && info.ElementType is { } elementType:
                if (TypeInfo(options, elementType) is { } elementInfo)
                    foreach (var item in array) Fill(item, elementInfo, options);
                break;
            case JsonTypeInfoKind.Dictionary when node is JsonObject map && info.ElementType is { } valueType:
                if (TypeInfo(options, valueType) is { } valueInfo)
                    foreach (var (_, value) in map) Fill(value, valueInfo, options);
                break;
        }
    }

    private static JsonTypeInfo? TypeInfo(JsonSerializerOptions options, Type type) =>
        options.TryGetTypeInfo(type, out var info) ? info : null;

    // Presence follows the reader's own matching rule (case-insensitive for personal saves).
    private static string? Find(JsonObject obj, string name, bool caseInsensitive)
    {
        var comparison = caseInsensitive ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        foreach (var (key, _) in obj)
            if (string.Equals(key, name, comparison)) return key;
        return null;
    }
}
