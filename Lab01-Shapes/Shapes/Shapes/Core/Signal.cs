using Shapes.Core.Listeners;

namespace Shapes.Core;

public class Signal<T1> : IDisposable
{
    private readonly ListenerList<Action<T1>> _handlers = new();
    public Subscription Connect(Action<T1> handler) => _handlers.Subscribe(handler);
    public void Raise(T1 a) => _handlers.Notify(h => h(a));
    public void Dispose() => _handlers.Dispose();
}

public class Signal<T1, T2> : IDisposable
{
    private readonly ListenerList<Action<T1, T2>> _handlers = new();
    public Subscription Connect(Action<T1, T2> handler) => _handlers.Subscribe(handler);
    public void Raise(T1 a, T2 b) => _handlers.Notify(h => h(a, b));
    public void Dispose() => _handlers.Dispose();
}

public class Signal<T1, T2, T3> : IDisposable
{
    private readonly ListenerList<Action<T1, T2, T3>> _handlers = new();
    public Subscription Connect(Action<T1, T2, T3> handler) => _handlers.Subscribe(handler);
    public void Raise(T1 a, T2 b, T3 c) => _handlers.Notify(h => h(a, b, c));
    public void Dispose() => _handlers.Dispose();
}
