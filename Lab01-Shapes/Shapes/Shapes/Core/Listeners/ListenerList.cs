namespace Shapes.Core.Listeners;

public class ListenerList<T> : IDisposable
    where T : class
{
    private readonly List<(T Listener, long Id)> _listeners = [];
    private readonly HashSet<long> _activeIds = [];
    private long _nextId;
    private bool _disposed;

    public Subscription Subscribe(T listener)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(listener);

        long id = _nextId++;
        _listeners.Add((listener, id));
        _activeIds.Add(id);

        return new Subscription(() => RemoveById(id));
    }

    public void Notify(Action<T> invoke)
    {
        if (_disposed) return;

        ArgumentNullException.ThrowIfNull(invoke);

        var snapshot = _listeners.ToList();

        foreach ((T Listener, long Id) in snapshot)
        {
            if (_disposed)
                return;

            if (!_activeIds.Contains(Id)) continue;

            invoke(Listener);
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _listeners.Clear();
        _activeIds.Clear();
    }

    private void RemoveById(long id)
    {
        if (_disposed) return;
        if (!_activeIds.Remove(id)) return;

        for (int i = 0; i < _listeners.Count; i++)
        {
            if (_listeners[i].Id == id)
            {
                _listeners.RemoveAt(i);
                return;
            }
        }
    }
}
