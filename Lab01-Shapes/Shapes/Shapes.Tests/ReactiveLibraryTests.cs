using System.Reactive.Subjects;

namespace Shapes.Tests;

public class ReactiveLibraryTests
{
    // Задание 5: Исследование и фиксация фактической семантики System.Reactive.Subjects.Subject<T>
    // при изменении набора подписчиков во время рассылки OnNext

    [Fact]
    public void Subject_MultipleSubscribers_AllReceiveNotificationInOrder()
    {
        var subject = new Subject<string>();
        List<string> calls = [];

        using var subA = subject.Subscribe(_ => calls.Add("A"));
        using var subB = subject.Subscribe(_ => calls.Add("B"));
        using var subC = subject.Subscribe(_ => calls.Add("C"));

        subject.OnNext("event");

        Assert.Equal(new[] { "A", "B", "C" }, calls);
    }

    [Fact]
    public void Subject_UnsubscribeAnotherDuringOnNext_UnsubscribedObserverNotCalledInCurrentRound()
    {
        // Семантика Rx.NET Subject<T>:
        // Когда подписчик A отписывает подписчика B до наступления очереди B,
        // токен подписки B помечается как освобожденный, и B НЕ вызывается в текущей рассылке.
        var subject = new Subject<string>();
        int aCalls = 0;
        int bCalls = 0;
        IDisposable? subB = null;

        using var subA = subject.Subscribe(_ =>
        {
            aCalls++;
            subB?.Dispose();
        });
        subB = subject.Subscribe(_ => bCalls++);

        subject.OnNext("event");

        Assert.Equal(1, aCalls);
        Assert.Equal(0, bCalls);
    }

    [Fact]
    public void Subject_SubscribeDuringOnNext_NewObserverNotCalledInCurrentEmission()
    {
        // Семантика Rx.NET Subject<T>:
        // Добавление нового подписчика во время рассылки обновляет внутренний массив подписчиков (Copy-On-Write),
        // поэтому текущий цикл рассылки НЕ вызывает нового подписчика. Он вызывается только со следующей эмиссии.
        var subject = new Subject<string>();
        int aCalls = 0;
        int bCalls = 0;
        IDisposable? subB = null;

        using var subA = subject.Subscribe(_ =>
        {
            aCalls++;
            if (aCalls == 1)
            {
                subB = subject.Subscribe(_ => bCalls++);
            }
        });

        subject.OnNext("first");

        Assert.Equal(1, aCalls);
        Assert.Equal(0, bCalls);

        subject.OnNext("second");

        Assert.Equal(2, aCalls);
        Assert.Equal(1, bCalls);

        subB?.Dispose();
    }

    [Fact]
    public void Subject_SelfUnsubscribeDuringOnNext_NotCalledOnNextEmission()
    {
        var subject = new Subject<string>();
        int selfCalls = 0;
        int otherCalls = 0;
        IDisposable? selfSub = null;

        selfSub = subject.Subscribe(_ =>
        {
            selfCalls++;
            selfSub!.Dispose();
        });
        using var other = subject.Subscribe(_ => otherCalls++);

        subject.OnNext("1");
        Assert.Equal(1, selfCalls);
        Assert.Equal(1, otherCalls);

        subject.OnNext("2");
        Assert.Equal(1, selfCalls);
        Assert.Equal(2, otherCalls);
    }

    [Fact]
    public void Subject_DisposedTwice_IsIdempotentAndSafe()
    {
        var subject = new Subject<string>();
        IDisposable sub = subject.Subscribe(_ => { });

        sub.Dispose();
        Exception? ex = Record.Exception(sub.Dispose);
        Assert.Null(ex);
    }

    [Fact]
    public void Subject_Dispose_DisallowsFurtherEmissions_ThrowsObjectDisposedException()
    {
        // Различие Dispose() vs OnCompleted():
        // Dispose() освобождает ресурсы и отписывает всех наблюдателей. Последующие OnNext бросают ObjectDisposedException.
        var subject = new Subject<string>();
        subject.Dispose();

        Assert.Throws<ObjectDisposedException>(() => subject.OnNext("data"));
    }

    [Fact]
    public void Subject_OnCompleted_SignalsCompletionWithoutDisposing()
    {
        // Различие Dispose() vs OnCompleted():
        // OnCompleted() сообщает наблюдателям о завершении последовательности. Последующие OnNext молча игнорируются.
        var subject = new Subject<string>();
        bool completed = false;
        int nextCalls = 0;

        using var sub = subject.Subscribe(
            onNext: _ => nextCalls++,
            onCompleted: () => completed = true
        );

        subject.OnCompleted();
        Assert.True(completed);

        subject.OnNext("after completion");
        Assert.Equal(0, nextCalls);
    }

    [Fact]
    public void Subject_Empty_OnNextDoesNotThrow()
    {
        var subject = new Subject<string>();
        Exception? ex = Record.Exception(() => subject.OnNext("no listeners"));
        Assert.Null(ex);
    }

    [Fact]
    public void Subject_Subscribe_NullObserver_ThrowsArgumentNullException()
    {
        var subject = new Subject<string>();
        IObserver<string> nullObserver = null!;
        Assert.Throws<ArgumentNullException>(() => subject.Subscribe(nullObserver));
    }
}
