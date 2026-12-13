using Performance.App.Shared.Store;
using Performance.Application;
using Performance.Application.Common.Persistence;

namespace Performance.App.Shared.Data;

/// <summary>Turns <see cref="IPerformanceStore.DataChanged"/> (raised after a load or a successful save) into a
/// <see cref="PerformanceDataChanged"/> action, so features showing saved data reload their view.</summary>
public sealed class PerformanceDataBridge : IDisposable
{
    private readonly IPerformanceStore _data;
    private readonly IActionDispatcher _dispatcher;

    public PerformanceDataBridge(IPerformanceStore data, IActionDispatcher dispatcher)
    {
        _data = data;
        _dispatcher = dispatcher;
        _data.DataChanged += OnDataChanged;
    }

    private void OnDataChanged(PerformanceData data) => _dispatcher.Dispatch(new PerformanceDataChanged());

    public void Dispose() => _data.DataChanged -= OnDataChanged;
}
