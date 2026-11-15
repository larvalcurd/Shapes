using Shapes.Core.Listeners;

namespace Shapes.Tests;

public class ListenerListTests
{
    [Fact]
    public void Listener_RemovesAnother_SecondDoesNotGetNotified()
    {
        var list = new ListenerList<Action<string>>();
        int aCalls = 0;
        int bCalls = 0;
        Subscription? subB = null;

        using Subscription subA = list.Subscribe(_ =>
        {
            aCalls++;
            subB?.Dispose();
        });
        subB = list.Subscribe(_ => bCalls++);

        list.Notify(h => h("event"));

        Assert.Equal(1, aCalls);
        Assert.Equal(0, bCalls);
    }

    [Fact]
    public void Listener_RemovesOne_OthersStillNotified()
    {
        var list = new ListenerList<Action<string>>();
        int aCalls = 0;
        int bCalls = 0;
        int cCalls = 0;
        Subscription? subB = null;

        using Subscription subA = list.Subscribe(_ =>
        {
            aCalls++;
            subB?.Dispose();
        });
        subB = list.Subscribe(_ => bCalls++);
        using Subscription subC = list.Subscribe(_ => cCalls++);

        list.Notify(h => h("event"));

        Assert.Equal(1, aCalls);
        Assert.Equal(0, bCalls);
        Assert.Equal(1, cCalls);
    }

    [Fact]
    public void Listener_AddsNew_NewDoesNotGetCurrent()
    {
        var list = new ListenerList<Action<string>>();
        int aCalls = 0;
        int bCalls = 0;
        Subscription? subB = null;

        using Subscription subA = list.Subscribe(_ =>
        {
            aCalls++;
            if (aCalls == 1)
                subB = list.Subscribe(_ => bCalls++);
        });

        list.Notify(h => h("first"));

        Assert.Equal(1, aCalls);
        Assert.Equal(0, bCalls);

        list.Notify(h => h("second"));

        Assert.Equal(2, aCalls);
        Assert.Equal(1, bCalls);

        subB?.Dispose();
    }

    [Fact]
    public void Listener_RemovedThenReadded_DoesNotGetCurrent()
    {
        var list = new ListenerList<Action<string>>();
        int aCalls = 0;
        int bCalls = 0;
        Subscription? subB = null;
        Action<string> handlerB = _ => bCalls++;

        using Subscription subA = list.Subscribe(_ =>
        {
            aCalls++;
            if (aCalls == 1)
            {
                subB!.Dispose();
                subB = list.Subscribe(handlerB);
            }
        });
        subB = list.Subscribe(handlerB);

        list.Notify(h => h("first"));

        Assert.Equal(1, aCalls);
        Assert.Equal(0, bCalls);

        list.Notify(h => h("second"));

        Assert.Equal(2, aCalls);
        Assert.Equal(1, bCalls);

        subB?.Dispose();
    }

    [Fact]
    public void SelfRemoving_NoDoubleCall()
    {
        var list = new ListenerList<Action<string>>();
        int aCalls = 0;
        Subscription? subA = null;

        subA = list.Subscribe(_ =>
        {
            aCalls++;
            subA!.Dispose();
        });

        list.Notify(h => h("event"));
        Assert.Equal(1, aCalls);

        list.Notify(h => h("event"));
        Assert.Equal(1, aCalls);
    }

    [Fact]
    public void Dispose_DuringNotification_StopsDispatch()
    {
        var list = new ListenerList<Action<string>>();
        int aCalls = 0;
        int bCalls = 0;

        using var subA = list.Subscribe(_ =>
        {
            aCalls++;
            list.Dispose();
        });
        using var subB = list.Subscribe(_ => bCalls++);

        list.Notify(h => h("event"));

        Assert.Equal(1, aCalls);
        Assert.Equal(0, bCalls);
    }

    [Fact]
    public void Subscribe_WhenDisposed_ThrowsObjectDisposedException()
    {
        var list = new ListenerList<Action<string>>();
        list.Dispose();

        Assert.Throws<ObjectDisposedException>(() => list.Subscribe(_ => { }));
    }

    [Fact]
    public void Subscribe_NullListener_ThrowsArgumentNullException()
    {
        var list = new ListenerList<Action<string>>();
        Assert.Throws<ArgumentNullException>(() => list.Subscribe(null!));
    }

    [Fact]
    public void Notify_NullAction_ThrowsArgumentNullException()
    {
        var list = new ListenerList<Action<string>>();
        Assert.Throws<ArgumentNullException>(() => list.Notify(null!));
    }
}
