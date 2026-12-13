namespace Performance.App.Shared.Store;

/// <summary>Where a feature is in loading its data from the application layer.</summary>
public enum LoadStatus
{
    Idle,
    Loading,
    Loaded,
    Failed,
}
