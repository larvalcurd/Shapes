using Shapes.Core;
using Shapes.Core.Listeners;
using Shapes.Gfx;
using Shapes.Tests.Mocks;

namespace Shapes.Tests;

public class ShapeEventsTests
{
    [Fact]
    public void Constructor_NullId_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new Shape(null!, new Color(255, 0, 0), new FakeGeometry()));
    }

    [Fact]
    public void Constructor_NullGeometry_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new Shape("sh1", new Color(255, 0, 0), null!));
    }

    [Fact]
    public void Clone_NullNewId_ThrowsArgumentNullException()
    {
        var shape = new Shape("sh1", new Color(255, 0, 0), new FakeGeometry());
        Assert.Throws<ArgumentNullException>(() => shape.Clone(null!));
    }

    [Fact]
    public void ReplaceGeometry_NullGeometry_ThrowsArgumentNullException()
    {
        var shape = new Shape("sh1", new Color(255, 0, 0), new FakeGeometry());
        Assert.Throws<ArgumentNullException>(() => shape.ReplaceGeometry(null!));
    }

    [Fact]
    public void Move_NonZeroDelta_RaisesMovedEvent()
    {
        var shape = new Shape("sh1", new Color(255, 0, 0), new FakeGeometry());
        int calls = 0;
        Shape? receivedShape = null;
        double receivedDx = 0;
        double receivedDy = 0;

        using Subscription sub = shape.SubscribeToMoved((s, dx, dy) =>
        {
            calls++;
            receivedShape = s;
            receivedDx = dx;
            receivedDy = dy;
        });

        shape.Move(10.5, -4.2);

        Assert.Equal(1, calls);
        Assert.Same(shape, receivedShape);
        Assert.Equal(10.5, receivedDx);
        Assert.Equal(-4.2, receivedDy);
    }

    [Fact]
    public void Move_ZeroDelta_DoesNotRaiseMovedEvent()
    {
        var shape = new Shape("sh1", new Color(255, 0, 0), new FakeGeometry());
        int calls = 0;

        using Subscription sub = shape.SubscribeToMoved((_, _, _) => calls++);

        shape.Move(0, 0);

        Assert.Equal(0, calls);
    }

    [Fact]
    public void Color_WhenChanged_RaisesColorChangedEvent()
    {
        var red = new Color(255, 0, 0);
        var green = new Color(0, 255, 0);
        var shape = new Shape("sh1", red, new FakeGeometry());

        int calls = 0;
        Shape? receivedShape = null;
        Color oldColor = default;
        Color newColor = default;

        using Subscription sub = shape.SubscribeToColorChanged((s, oldC, newC) =>
        {
            calls++;
            receivedShape = s;
            oldColor = oldC;
            newColor = newC;
        });

        shape.Color = green;

        Assert.Equal(1, calls);
        Assert.Same(shape, receivedShape);
        Assert.Equal(red, oldColor);
        Assert.Equal(green, newColor);
    }

    [Fact]
    public void Color_WhenSetToSameValue_DoesNotRaiseEvent()
    {
        var red = new Color(255, 0, 0);
        var shape = new Shape("sh1", red, new FakeGeometry());
        int calls = 0;

        using Subscription sub = shape.SubscribeToColorChanged((_, _, _) => calls++);

        shape.Color = red;

        Assert.Equal(0, calls);
    }

    [Fact]
    public void ReplaceGeometry_RaisesGeometryChangedEventWithOldGeometry()
    {
        var oldGeom = new FakeGeometry();
        var newGeom = new FakeGeometry();
        var shape = new Shape("sh1", new Color(255, 0, 0), oldGeom);

        int calls = 0;
        Shape? receivedShape = null;
        IShapeGeometry? receivedOld = null;

        using Subscription sub = shape.SubscribeToGeometryChanged((s, oldG) =>
        {
            calls++;
            receivedShape = s;
            receivedOld = oldG;
        });

        shape.ReplaceGeometry(newGeom);

        Assert.Equal(1, calls);
        Assert.Same(shape, receivedShape);
        Assert.Same(oldGeom, receivedOld);
    }

    [Fact]
    public void Subscribe_NullHandlers_ThrowArgumentNullException()
    {
        var shape = new Shape("sh1", new Color(255, 0, 0), new FakeGeometry());

        Assert.Throws<ArgumentNullException>(() => shape.SubscribeToMoved(null!));
        Assert.Throws<ArgumentNullException>(() => shape.SubscribeToColorChanged(null!));
        Assert.Throws<ArgumentNullException>(() => shape.SubscribeToGeometryChanged(null!));
    }

    [Fact]
    public void Subscription_Disposed_StopsReceivingEvents()
    {
        var shape = new Shape("sh1", new Color(255, 0, 0), new FakeGeometry());
        int calls = 0;

        Subscription sub = shape.SubscribeToMoved((_, _, _) => calls++);
        shape.Move(1, 1);
        Assert.Equal(1, calls);

        sub.Dispose();
        shape.Move(2, 2);
        Assert.Equal(1, calls);
    }

    [Fact]
    public void MultipleSubscribers_AllReceiveEvents()
    {
        var shape = new Shape("sh1", new Color(255, 0, 0), new FakeGeometry());
        int calls1 = 0;
        int calls2 = 0;

        using Subscription s1 = shape.SubscribeToMoved((_, _, _) => calls1++);
        using Subscription s2 = shape.SubscribeToMoved((_, _, _) => calls2++);

        shape.Move(1, 1);

        Assert.Equal(1, calls1);
        Assert.Equal(1, calls2);
    }

    [Fact]
    public void Draw_NullCanvas_ThrowsArgumentNullException()
    {
        var shape = new Shape("sh1", new Color(255, 0, 0), new FakeGeometry());
        Assert.Throws<ArgumentNullException>(() => shape.Draw(null!));
    }
}
