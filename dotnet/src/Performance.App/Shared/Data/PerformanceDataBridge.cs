using Performance.App.Shared.Store;
using Performance.Application;

namespace Performance.App.Shared.Data;

/// <summary>
/// Turns <see cref="WorkoutStateService.DataChanged"/> into a <see cref="PerformanceDataChanged"/> action while features still
/// save through the service; it goes away with the service once every feature calls its own application façade.
/// </summary>
public sealed class PerformanceDataBridge : IDisposable
{
    private readonly WorkoutStateService _service;
    private readonly IActionDispatcher _dispatcher;

    public PerformanceDataBridge(WorkoutStateService service, IActionDispatcher dispatcher)
    {
        _service = service;
        _dispatcher = dispatcher;
        _service.DataChanged += OnDataChanged;
    }

    private void OnDataChanged(PerformanceData data) => _dispatcher.Dispatch(new PerformanceDataChanged());

    public void Dispose() => _service.DataChanged -= OnDataChanged;
}
