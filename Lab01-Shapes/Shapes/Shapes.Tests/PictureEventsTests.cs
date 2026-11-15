using System.Runtime.CompilerServices;
using Shapes.Core;
using Shapes.Gfx;
using Shapes.Tests.Mocks;

namespace Shapes.Tests;

public class PictureEventsTests
{
    // 1. Обработчик события добавления фигуры вызывается при добавлении фигуры
    [Fact]
    public void AddShape_WhenShapeIsAdded_HandlerCalledWithShape()
    {
        Picture picture = new();
        Shape shape = new("rect1", new Color(255, 0, 0), new FakeGeometry());
        int calls = 0;
        Shape? received = null;
        using IDisposable sub = picture.SubscribeToShapeAdded(s => { calls++; received = s; });

        picture.AddShape(shape);

        Assert.Equal(1, calls);
        Assert.Same(shape, received);
    }

    // 2. Обработчик добавления фигуры не вызывается при перемещении фигуры
    [Fact]
    public void ShapeMoved_DoesNotCallShapeAddedHandler()
    {
        Picture picture = new();
        Shape shape = new("rect1", new Color(255, 0, 0), new FakeGeometry());
        int addedCalls = 0;
        int movedCalls = 0;
        using IDisposable subAdded = picture.SubscribeToShapeAdded(s => addedCalls++);
        using IDisposable subMoved = picture.SubscribeToShapeMoved((s, dx, dy) => movedCalls++);

        picture.AddShape(shape);
        Assert.Equal(1, addedCalls);
        Assert.Equal(0, movedCalls);

        shape.Move(5, 0);
        Assert.Equal(1, addedCalls);
        Assert.Equal(1, movedCalls);
    }

    // 3. Обработчик перемещения получает необходимые данные о перемещении
    [Fact]
    public void MoveShape_WhenShapeIsMoved_PassesCorrectArgumentsToHandler()
    {
        Picture picture = new();
        Shape shape = new("rect1", new Color(255, 0, 0), new FakeGeometry());
        picture.AddShape(shape);

        Shape? receivedShape = null;
        double capturedDx = double.NaN;
        double capturedDy = double.NaN;

        using IDisposable sub = picture.SubscribeToShapeMoved((s, dx, dy) =>
        {
            receivedShape = s;
            capturedDx = dx;
            capturedDy = dy;
        });

        shape.Move(5, 7);

        Assert.Same(shape, receivedShape);
        Assert.Equal(5.0, capturedDx);
        Assert.Equal(7.0, capturedDy);
    }

    // 4. Один объект может одновременно реагировать на несколько различных событий через разные обработчики
    [Fact]
    public void OneObject_SubscribedToMultipleEvents_EachHandlerReceivesItsOwnEvent()
    {
        Picture picture = new();
        FakeGeometry originalGeometry = new();
        Shape shape = new("rect1", new Color(255, 0, 0), originalGeometry);
        var counter = new MultiCounter();

        using IDisposable s1 = picture.SubscribeToShapeAdded(counter.OnAdded);
        using IDisposable s2 = picture.SubscribeToShapeRemoved(counter.OnRemoved);
        using IDisposable s3 = picture.SubscribeToShapeMoved(counter.OnMoved);
        using IDisposable s4 = picture.SubscribeToShapeColorChanged(counter.OnColorChanged);
        using IDisposable s5 = picture.SubscribeToShapeGeometryChanged(counter.OnGeometryChanged);

        picture.AddShape(shape);
        shape.Move(5, 0);
        shape.Color = new Color(0, 255, 0);
        shape.ReplaceGeometry(new FakeGeometry());
        picture.DeleteShape("rect1");

        Assert.Equal(1, counter.Added);
        Assert.Equal(1, counter.Moved);
        Assert.Equal(1, counter.ColorChanged);
        Assert.Equal(1, counter.GeometryChanged);
        Assert.Equal(1, counter.Removed);
        Assert.Same(shape, counter.LastRemoved);
        Assert.Same(originalGeometry, counter.LastOldGeometry);
    }

    // 5. На один тип события можно подписать несколько обработчиков
    [Fact]
    public void ShapeAdded_TwoSubscribers_BothHandlersCalledWithSameShape()
    {
        Picture picture = new();
        Shape shape = new("rect1", new Color(255, 0, 0), new FakeGeometry());

        int calls1 = 0;
        Shape? received1 = null;
        using IDisposable sub1 = picture.SubscribeToShapeAdded(s =>
        {
            calls1++;
            received1 = s;
        });

        int calls2 = 0;
        Shape? received2 = null;
        using IDisposable sub2 = picture.SubscribeToShapeAdded(s =>
        {
            calls2++;
            received2 = s;
        });

        picture.AddShape(shape);

        Assert.Equal(1, calls1);
        Assert.Same(shape, received1);
        Assert.Equal(1, calls2);
        Assert.Same(shape, received2);
    }

    // 6. Подписки разных типов событий отключаются независимо друг от друга
    [Fact]
    public void Subscriptions_DisposingOneEventType_DoesNotAffectOtherEventTypes()
    {
        Picture picture = new();
        Shape shape = new("rect1", new Color(255, 0, 0), new FakeGeometry());

        int addedCalls = 0;
        int movedCalls = 0;
        int colorCalls = 0;

        using IDisposable addedSub = picture.SubscribeToShapeAdded(_ => addedCalls++);
        IDisposable movedSub = picture.SubscribeToShapeMoved((_, _, _) => movedCalls++);
        using IDisposable colorSub = picture.SubscribeToShapeColorChanged((_, _, _) => colorCalls++);

        picture.AddShape(shape);
        movedSub.Dispose();

        shape.Move(5, 0);
        shape.Color = new Color(0, 255, 0);

        picture.AddShape(new Shape("rect2", new Color(255, 0, 0), new FakeGeometry()));

        Assert.Equal(2, addedCalls);
        Assert.Equal(0, movedCalls);
        Assert.Equal(1, colorCalls);
    }

    // 7. RAII-объект подписки (IDisposable) корректно работает для каждого типа события
    [Fact]
    public void SubscribeToShapeAdded_UsingScope_StopsNotifications()
    {
        Picture picture = new();
        Shape shape1 = new("rect1", new Color(255, 0, 0), new FakeGeometry());
        Shape shape2 = new("rect2", new Color(0, 255, 0), new FakeGeometry());
        int calls = 0;

        {
            using IDisposable sub = picture.SubscribeToShapeAdded(_ => calls++);
            picture.AddShape(shape1);
            Assert.Equal(1, calls);
        }

        picture.AddShape(shape2);
        Assert.Equal(1, calls);
    }

    [Fact]
    public void SubscribeToShapeRemoved_UsingScope_StopsNotifications()
    {
        Picture picture = new();
        Shape shape1 = new("rect1", new Color(255, 0, 0), new FakeGeometry());
        Shape shape2 = new("rect2", new Color(0, 255, 0), new FakeGeometry());
        picture.AddShape(shape1);
        picture.AddShape(shape2);
        int calls = 0;

        {
            using IDisposable sub = picture.SubscribeToShapeRemoved(_ => calls++);
            picture.DeleteShape("rect1");
            Assert.Equal(1, calls);
        }

        picture.DeleteShape("rect2");
        Assert.Equal(1, calls);
    }

    [Fact]
    public void SubscribeToShapeMoved_UsingScope_StopsNotifications()
    {
        Picture picture = new();
        Shape shape = new("rect1", new Color(255, 0, 0), new FakeGeometry());
        picture.AddShape(shape);
        int calls = 0;

        {
            using IDisposable sub = picture.SubscribeToShapeMoved((_, _, _) => calls++);
            shape.Move(1, 1);
            Assert.Equal(1, calls);
        }

        shape.Move(2, 2);
        Assert.Equal(1, calls);
    }

    [Fact]
    public void SubscribeToShapeColorChanged_UsingScope_StopsNotifications()
    {
        Picture picture = new();
        Shape shape = new("rect1", new Color(255, 0, 0), new FakeGeometry());
        picture.AddShape(shape);
        int calls = 0;

        {
            using IDisposable sub = picture.SubscribeToShapeColorChanged((_, _, _) => calls++);
            shape.Color = new Color(0, 255, 0);
            Assert.Equal(1, calls);
        }

        shape.Color = new Color(0, 0, 255);
        Assert.Equal(1, calls);
    }

    [Fact]
    public void SubscribeToShapeGeometryChanged_UsingScope_StopsNotifications()
    {
        Picture picture = new();
        Shape shape = new("rect1", new Color(255, 0, 0), new FakeGeometry());
        picture.AddShape(shape);
        int calls = 0;

        {
            using IDisposable sub = picture.SubscribeToShapeGeometryChanged((_, _) => calls++);
            shape.ReplaceGeometry(new FakeGeometry());
            Assert.Equal(1, calls);
        }

        shape.ReplaceGeometry(new FakeGeometry());
        Assert.Equal(1, calls);
    }

    // 8. Отключение обработчика во время рассылки
    [Fact]
    public void ShapeAdded_HandlerUnsubscribesItself_NotCalledOnNextRaise()
    {
        Picture picture = new();
        Shape shape1 = new("rect1", new Color(255, 0, 0), new FakeGeometry());
        Shape shape2 = new("rect2", new Color(0, 255, 0), new FakeGeometry());

        int selfCalls = 0;
        int neighborCalls = 0;
        IDisposable? selfSub = null;

        selfSub = picture.SubscribeToShapeAdded(_ =>
        {
            selfCalls++;
            selfSub!.Dispose();
        });
        using IDisposable neighbor = picture.SubscribeToShapeAdded(_ => neighborCalls++);

        picture.AddShape(shape1);
        Assert.Equal(1, selfCalls);
        Assert.Equal(1, neighborCalls);

        picture.AddShape(shape2);
        Assert.Equal(1, selfCalls);
        Assert.Equal(2, neighborCalls);
    }

    // 9. Добавление обработчика во время рассылки начинает действовать только со следующего события
    [Fact]
    public void ShapeAdded_HandlerSubscribesAnother_NewHandlerCalledOnlyOnNextEvent()
    {
        Picture picture = new();
        Shape shape1 = new("rect1", new Color(255, 0, 0), new FakeGeometry());
        Shape shape2 = new("rect2", new Color(0, 255, 0), new FakeGeometry());

        int aCalls = 0;
        int cCalls = 0;
        IDisposable? cSub = null;

        using IDisposable subA = picture.SubscribeToShapeAdded(_ =>
        {
            aCalls++;
            if (aCalls == 1)
                cSub = picture.SubscribeToShapeAdded(_ => cCalls++);
        });

        picture.AddShape(shape1);
        Assert.Equal(1, aCalls);
        Assert.Equal(0, cCalls);

        picture.AddShape(shape2);
        Assert.Equal(2, aCalls);
        Assert.Equal(1, cCalls);

        cSub?.Dispose();
    }

    [Fact]
    public void SubscribeToShapeAdded_TwoHandlersCalledInSubscriptionOrder()
    {
        Picture picture = new();
        Shape shape = new("rect1", new Color(255, 0, 0), new FakeGeometry());
        List<string> order = [];

        using IDisposable subA = picture.SubscribeToShapeAdded(_ => order.Add("A"));
        using IDisposable subB = picture.SubscribeToShapeAdded(_ => order.Add("B"));

        picture.AddShape(shape);

        Assert.Equal(new[] { "A", "B" }, order);
    }

    // 10. Изменение Shape напрямую приводит к соответствующему событию Picture
    [Fact]
    public void ShapeFromPicture_DirectColorChange_RaisesPictureEvent()
    {
        Picture picture = new();
        Shape original = new("rect1", new Color(255, 0, 0), new FakeGeometry());
        picture.AddShape(original);

        Shape shape = picture.GetShape("rect1")!;

        int calls = 0;
        Shape? receivedShape = null;
        Color receivedOld = default;
        Color receivedNew = default;

        using IDisposable sub = picture.SubscribeToShapeColorChanged((s, oldC, newC) =>
        {
            calls++;
            receivedShape = s;
            receivedOld = oldC;
            receivedNew = newC;
        });

        Color target = new(0, 255, 0);
        shape.Color = target;

        Assert.Equal(1, calls);
        Assert.Same(shape, receivedShape);
        Assert.Equal(new Color(255, 0, 0), receivedOld);
        Assert.Equal(target, receivedNew);
    }

    [Fact]
    public void ShapeFromPicture_DirectMove_RaisesPictureMovedEvent()
    {
        Picture picture = new();
        Shape shape = new("sh1", new Color(255, 0, 0), new FakeGeometry());
        picture.AddShape(shape);

        Shape refShape = picture.GetShape("sh1")!;
        int calls = 0;
        Shape? receivedShape = null;
        double receivedDx = 0;
        double receivedDy = 0;

        using IDisposable sub = picture.SubscribeToShapeMoved((s, dx, dy) =>
        {
            calls++;
            receivedShape = s;
            receivedDx = dx;
            receivedDy = dy;
        });

        refShape.Move(12.0, -3.5);

        Assert.Equal(1, calls);
        Assert.Same(shape, receivedShape);
        Assert.Equal(12.0, receivedDx);
        Assert.Equal(-3.5, receivedDy);
    }

    [Fact]
    public void ShapeFromPicture_DirectReplaceGeometry_RaisesPictureGeometryChangedEvent()
    {
        Picture picture = new();
        var oldGeom = new FakeGeometry();
        var newGeom = new FakeGeometry();
        Shape shape = new("sh1", new Color(255, 0, 0), oldGeom);
        picture.AddShape(shape);

        Shape refShape = picture.GetShape("sh1")!;
        int calls = 0;
        Shape? receivedShape = null;
        IShapeGeometry? receivedOld = null;

        using IDisposable sub = picture.SubscribeToShapeGeometryChanged((s, oldG) =>
        {
            calls++;
            receivedShape = s;
            receivedOld = oldG;
        });

        refShape.ReplaceGeometry(newGeom);

        Assert.Equal(1, calls);
        Assert.Same(shape, receivedShape);
        Assert.Same(oldGeom, receivedOld);
    }

    [Fact]
    public void ShapeFromPicture_ZeroMove_DoesNotRaisePictureMovedEvent()
    {
        Picture picture = new();
        Shape shape = new("sh1", new Color(255, 0, 0), new FakeGeometry());
        picture.AddShape(shape);

        int calls = 0;
        using IDisposable sub = picture.SubscribeToShapeMoved((_, _, _) => calls++);

        shape.Move(0, 0);

        Assert.Equal(0, calls);
    }

    [Fact]
    public void ShapeFromPicture_SameColor_DoesNotRaisePictureColorChangedEvent()
    {
        Picture picture = new();
        var red = new Color(255, 0, 0);
        Shape shape = new("sh1", red, new FakeGeometry());
        picture.AddShape(shape);

        int calls = 0;
        using IDisposable sub = picture.SubscribeToShapeColorChanged((_, _, _) => calls++);

        shape.Color = red;

        Assert.Equal(0, calls);
    }

    [Fact]
    public void FailedOperation_DuplicateAdd_DoesNotRaiseEvents()
    {
        Picture picture = new();
        Shape shape1 = new("rect1", new Color(255, 0, 0), new FakeGeometry());
        Shape shape2 = new("rect1", new Color(0, 255, 0), new FakeGeometry());

        picture.AddShape(shape1);

        int addedCalls = 0;
        using IDisposable sub = picture.SubscribeToShapeAdded(_ => addedCalls++);

        Assert.Throws<InvalidOperationException>(() => picture.AddShape(shape2));
        Assert.Equal(0, addedCalls);
    }

    [Fact]
    public void FailedOperation_DeleteNonExistent_DoesNotRaiseEvents()
    {
        Picture picture = new();
        int removedCalls = 0;
        using IDisposable sub = picture.SubscribeToShapeRemoved(_ => removedCalls++);

        Assert.Throws<InvalidOperationException>(() => picture.DeleteShape("missing"));
        Assert.Equal(0, removedCalls);
    }

    [Fact]
    public void Picture_WhenDisposed_MutatingMethodsThrowObjectDisposedException_ReadOnlySafe()
    {
        Picture picture = new();
        picture.Dispose();

        var shape = new Shape("rect1", new Color(255, 0, 0), new FakeGeometry());

        Assert.Throws<ObjectDisposedException>(() => picture.AddShape(shape));
        Assert.Throws<ObjectDisposedException>(() => picture.DeleteShape("rect1"));
        Assert.Throws<ObjectDisposedException>(() => picture.CloneShape("rect1", "rect2"));
        Assert.Throws<ObjectDisposedException>(() => picture.MovePicture(1, 1));
        Assert.Throws<ObjectDisposedException>(() => picture.DrawPicture(new FakeCanvas(new OrderCounter())));
        Assert.Throws<ObjectDisposedException>(() => picture.SubscribeToShapeAdded(_ => { }));
        Assert.Throws<ObjectDisposedException>(() => picture.SubscribeToShapeRemoved(_ => { }));
        Assert.Throws<ObjectDisposedException>(() => picture.SubscribeToShapeMoved((_, _, _) => { }));
        Assert.Throws<ObjectDisposedException>(() => picture.SubscribeToShapeColorChanged((_, _, _) => { }));
        Assert.Throws<ObjectDisposedException>(() => picture.SubscribeToShapeGeometryChanged((_, _) => { }));

        // Read-only methods safely return null / empty without throwing
        Assert.Null(picture.GetShape("rect1"));
        Assert.Empty(picture.GetShapes());
    }

    [Fact]
    public void Subscription_DisposedTwice_DoesNotThrow()
    {
        Picture picture = new();
        IDisposable sub = picture.SubscribeToShapeAdded(_ => { });

        sub.Dispose();
        Exception? ex = Record.Exception(sub.Dispose);
        Assert.Null(ex);
    }

    [Fact]
    public void DeleteShape_UnsubscribesFromShape_DirectMoveDoesNotNotify()
    {
        Picture picture = new();
        Shape shape = new("rect1", new Color(255, 0, 0), new FakeGeometry());
        picture.AddShape(shape);

        int movedCalls = 0;
        using IDisposable sub = picture.SubscribeToShapeMoved((_, _, _) => movedCalls++);

        picture.DeleteShape("rect1");
        shape.Move(10, 20);

        Assert.Equal(0, movedCalls);
    }

    [Fact]
    public void Listener_RemovesItself_DuringNotification_DoesNotThrow()
    {
        Picture picture = new();
        Shape shape = new("rect1", new Color(255, 0, 0), new FakeGeometry());

        int calls = 0;
        IDisposable? sub = null;
        sub = picture.SubscribeToShapeAdded(_ =>
        {
            calls++;
            sub!.Dispose();
        });

        Exception? ex = Record.Exception(() => picture.AddShape(shape));
        Assert.Null(ex);
        Assert.Equal(1, calls);
    }

    [Fact]
    public void ShapeAdded_HandlerUnsubscribesAnother_SecondNotCalled()
    {
        Picture picture = new();
        Shape shape = new("rect1", new Color(255, 0, 0), new FakeGeometry());

        int aCalls = 0;
        int bCalls = 0;

        IDisposable? subB = null;

        using IDisposable subA = picture.SubscribeToShapeAdded(_ =>
        {
            aCalls++;
            subB?.Dispose();
        });
        subB = picture.SubscribeToShapeAdded(_ => bCalls++);

        picture.AddShape(shape);

        Assert.Equal(1, aCalls);
        Assert.Equal(0, bCalls);
    }

    [Fact]
    public void ShapeAdded_AUnsubscribesB_CStillCalled()
    {
        Picture picture = new();
        Shape shape = new("rect1", new Color(255, 0, 0), new FakeGeometry());

        int aCalls = 0;
        int bCalls = 0;
        int cCalls = 0;
        IDisposable? subB = null;

        using IDisposable subA = picture.SubscribeToShapeAdded(_ =>
        {
            aCalls++;
            subB?.Dispose();
        });
        subB = picture.SubscribeToShapeAdded(_ => bCalls++);
        using IDisposable subC = picture.SubscribeToShapeAdded(_ => cCalls++);

        picture.AddShape(shape);

        Assert.Equal(1, aCalls);
        Assert.Equal(0, bCalls);
        Assert.Equal(1, cCalls);
    }

    [Fact]
    public void ShapeAdded_AUnsubscribesBAndResubscribesSameDelegate_NotCalledNowButCalledNext()
    {
        Picture picture = new();
        Shape shape1 = new("rect1", new Color(255, 0, 0), new FakeGeometry());
        Shape shape2 = new("rect2", new Color(0, 255, 0), new FakeGeometry());

        int aCalls = 0;
        int bCalls = 0;
        IDisposable? subB = null;
        Action<Shape> hB = _ => bCalls++;

        using IDisposable subA = picture.SubscribeToShapeAdded(_ =>
        {
            aCalls++;
            if (aCalls == 1)
            {
                subB!.Dispose();
                subB = picture.SubscribeToShapeAdded(hB);
            }
        });
        subB = picture.SubscribeToShapeAdded(hB);

        picture.AddShape(shape1);

        Assert.Equal(1, aCalls);
        Assert.Equal(0, bCalls);

        picture.AddShape(shape2);

        Assert.Equal(2, aCalls);
        Assert.Equal(1, bCalls);

        subB?.Dispose();
    }

    [Fact]
    public void Subscription_DoesNotKeepPictureAlive()
    {
        (WeakReference<Picture> weak, IDisposable sub) = CreatePictureWeakRef();

        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();

        Assert.False(weak.TryGetTarget(out _));
        sub.Dispose();
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (WeakReference<Picture> Weak, IDisposable Sub) CreatePictureWeakRef()
    {
        Picture picture = new();
        IDisposable sub = picture.SubscribeToShapeAdded(_ => { });
        return (new WeakReference<Picture>(picture), sub);
    }

    [Fact]
    public void Picture_NullArguments_ThrowArgumentNullException()
    {
        Picture picture = new();

        Assert.Throws<ArgumentNullException>(() => picture.AddShape(null!));
        Assert.Throws<ArgumentNullException>(() => picture.GetShape(null!));
        Assert.Throws<ArgumentNullException>(() => picture.DeleteShape(null!));
        Assert.Throws<ArgumentNullException>(() => picture.CloneShape(null!, "newId"));
        Assert.Throws<ArgumentNullException>(() => picture.CloneShape("id", null!));
        Assert.Throws<ArgumentNullException>(() => picture.DrawPicture(null!));
        Assert.Throws<ArgumentNullException>(() => picture.SubscribeToShapeAdded(null!));
        Assert.Throws<ArgumentNullException>(() => picture.SubscribeToShapeRemoved(null!));
        Assert.Throws<ArgumentNullException>(() => picture.SubscribeToShapeMoved(null!));
        Assert.Throws<ArgumentNullException>(() => picture.SubscribeToShapeColorChanged(null!));
        Assert.Throws<ArgumentNullException>(() => picture.SubscribeToShapeGeometryChanged(null!));
    }

    [Fact]
    public void Subscription_NotDisposed_DoesNotRootPicture()
    {
        (WeakReference weak, IDisposable sub) = CreateNoCaptureNotDisposed();

        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();

        Assert.False(weak.IsAlive);
        GC.KeepAlive(sub);
    }

    [Fact]
    public void Subscription_LambdaCapturingPicture_RootsPictureUntilDisposed()
    {
        (WeakReference weak, IDisposable sub) = CreateWithCapture();

        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        Assert.True(weak.IsAlive);

        sub.Dispose();
        sub = null!;

        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        Assert.False(weak.IsAlive);
    }

    [Fact]
    public void DeleteShape_UnsubscribesFromShapeSignals_NoEventsAfterRemoval()
    {
        Picture picture = new();
        Shape shape = new("rect1", new Color(255, 0, 0), new FakeGeometry());
        picture.AddShape(shape);

        int movedCalls = 0;
        int colorCalls = 0;
        int geometryCalls = 0;
        using IDisposable s1 = picture.SubscribeToShapeMoved((_, _, _) => movedCalls++);
        using IDisposable s2 = picture.SubscribeToShapeColorChanged((_, _, _) => colorCalls++);
        using IDisposable s3 = picture.SubscribeToShapeGeometryChanged((_, _) => geometryCalls++);

        picture.DeleteShape("rect1");

        shape.Move(5, 7);
        shape.Color = new Color(0, 255, 0);
        shape.ReplaceGeometry(new FakeGeometry());

        Assert.Equal(0, movedCalls);
        Assert.Equal(0, colorCalls);
        Assert.Equal(0, geometryCalls);
    }

    [Fact]
    public void PictureDispose_BeforeSubscriptionDispose_ShapeAddedSubDisposeDoesNotThrow()
    {
        Picture picture = new();
        IDisposable sub = picture.SubscribeToShapeAdded(_ => { });

        picture.Dispose();

        Exception? ex = Record.Exception(() => sub.Dispose());
        Assert.Null(ex);
    }

    [Fact]
    public void PictureDispose_BeforeSubscriptionDispose_ShapeMovedSubDisposeDoesNotThrow()
    {
        Picture picture = new();
        IDisposable sub = picture.SubscribeToShapeMoved((_, _, _) => { });

        picture.Dispose();

        Exception? ex = Record.Exception(() => sub.Dispose());
        Assert.Null(ex);
    }

    [Fact]
    public void PictureDispose_BeforeSubscriptionDispose_ShapeRemovedSubDisposeDoesNotThrow()
    {
        Picture picture = new();
        IDisposable sub = picture.SubscribeToShapeRemoved(_ => { });

        picture.Dispose();

        Exception? ex = Record.Exception(() => sub.Dispose());
        Assert.Null(ex);
    }

    [Fact]
    public void PictureDispose_BeforeSubscriptionDispose_ShapeColorChangedSubDisposeDoesNotThrow()
    {
        Picture picture = new();
        IDisposable sub = picture.SubscribeToShapeColorChanged((_, _, _) => { });

        picture.Dispose();

        Exception? ex = Record.Exception(() => sub.Dispose());
        Assert.Null(ex);
    }

    [Fact]
    public void PictureDispose_BeforeSubscriptionDispose_ShapeGeometryChangedSubDisposeDoesNotThrow()
    {
        Picture picture = new();
        IDisposable sub = picture.SubscribeToShapeGeometryChanged((_, _) => { });

        picture.Dispose();

        Exception? ex = Record.Exception(() => sub.Dispose());
        Assert.Null(ex);
    }

    [Fact]
    public void SubscribeToShapeAdded_SameDelegateTwice_TwoIndependentSubscriptions()
    {
        Picture picture = new();
        Shape shape1 = new("rect1", new Color(255, 0, 0), new FakeGeometry());
        Shape shape2 = new("rect2", new Color(0, 255, 0), new FakeGeometry());
        Shape shape3 = new("rect3", new Color(0, 0, 255), new FakeGeometry());

        int calls = 0;
        Action<Shape> handler = _ => calls++;

        IDisposable subA = picture.SubscribeToShapeAdded(handler);
        IDisposable subB = picture.SubscribeToShapeAdded(handler);

        picture.AddShape(shape1);
        Assert.Equal(2, calls);

        subA.Dispose();
        picture.AddShape(shape2);
        Assert.Equal(3, calls);

        subB.Dispose();
        picture.AddShape(shape3);
        Assert.Equal(3, calls);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (WeakReference Weak, IDisposable Sub) CreateWithCapture()
    {
        Picture picture = new();
        IDisposable sub = picture.SubscribeToShapeAdded(_ => GC.KeepAlive(picture));
        return (new WeakReference(picture), sub);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (WeakReference Weak, IDisposable Sub) CreateNoCaptureNotDisposed()
    {
        Picture picture = new();
        IDisposable sub = picture.SubscribeToShapeAdded(_ => { });
        return (new WeakReference(picture), sub);
    }

    private sealed class MultiCounter
    {
        public int Added, Removed, Moved, ColorChanged, GeometryChanged;
        public Shape? LastRemoved;
        public IShapeGeometry? LastOldGeometry;

        public void OnAdded(Shape s) => Added++;
        public void OnRemoved(Shape s) { Removed++; LastRemoved = s; }
        public void OnMoved(Shape s, double dx, double dy) => Moved++;
        public void OnColorChanged(Shape s, Color old, Color nw) => ColorChanged++;
        public void OnGeometryChanged(Shape s, IShapeGeometry old) { GeometryChanged++; LastOldGeometry = old; }
    }
}
