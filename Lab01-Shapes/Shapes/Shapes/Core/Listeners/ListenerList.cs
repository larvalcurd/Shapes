namespace Shapes.Core.Listeners;

public class ListenerList<T>(Action<T>? notifyAction = null) : IDisposable
    where T : class
{
    private readonly List<(T Listener, long Id)> _listeners = [];
    private readonly HashSet<long> _activeIds = [];
    private Action<T>? _notifyAction = notifyAction;
    private long _nextId;
    private bool _disposed;

    public Subscription Subscribe(T listener)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(listener);

        long id = AddEntry(listener);

        return new Subscription(() => RemoveById(id));
    }

    public long Add(T listener)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(listener);

        foreach ((T? Listener, long Id) in _listeners)
        {
            if (ReferenceEquals(Listener, listener))
            {
                return Id;
            }
        }

        return AddEntry(listener);
    }

    private long AddEntry(T listener)
    {
        long id = _nextId;
        _nextId++;

        _listeners.Add((listener, id));
        _activeIds.Add(id);

        return id;
    }

    public void Remove(T listener)
    {
        if (_disposed) return;

        int indexToRemove = -1;

        for (int i = 0; i < _listeners.Count; i++)
        {
            if (ReferenceEquals(_listeners[i].Listener, listener))
            {
                indexToRemove = i;
                break;
            }
        }

        if (indexToRemove >= 0)
        {
            _activeIds.Remove(_listeners[indexToRemove].Id);
            _listeners.RemoveAt(indexToRemove);
        }
    }

    public void Notify()
    {
        if (_disposed)
            return;

        Action<T>? action = _notifyAction;

        if (action is null)
            return;

        Notify(action);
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
        _notifyAction = null;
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
