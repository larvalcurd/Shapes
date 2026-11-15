using Shapes.Core;
using Shapes.Gfx;
using Shapes.Observers;
using Shapes.Tests.Mocks;

namespace Shapes.Tests;

public class PictureLoggerTests
{
    [Fact]
    public void Constructor_NullOutput_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new PictureLogger(null!));
    }

    [Fact]
    public void OnShapeAdded_LogsAddedShape()
    {
        using var sw = new StringWriter();
        var logger = new PictureLogger(sw);
        var shape = new Shape("rect1", new Color(255, 0, 0), new FakeGeometry(paramsString: "10 20"));

        logger.OnShapeAdded(shape);

        string output = sw.ToString().TrimEnd();
        Assert.Equal("added rect1 (FakeGeometry) #FF0000 10 20", output);
    }

    [Fact]
    public void OnShapeRemoved_LogsRemovedShape()
    {
        using var sw = new StringWriter();
        var logger = new PictureLogger(sw);
        var shape = new Shape("c1", new Color(0, 255, 0), new FakeGeometry(paramsString: "5"));

        logger.OnShapeRemoved(shape);

        string output = sw.ToString().TrimEnd();
        Assert.Equal("removed c1 (FakeGeometry) #00FF00 5", output);
    }

    [Fact]
    public void OnShapeMoved_LogsMovedShapeWithOffsets()
    {
        using var sw = new StringWriter();
        var logger = new PictureLogger(sw);
        var shape = new Shape("c1", new Color(0, 0, 255), new FakeGeometry());

        logger.OnShapeMoved(shape, 10.5, -3.2);

        string output = sw.ToString().TrimEnd();
        Assert.Equal("moved c1 (FakeGeometry) #0000FF by (10.5, -3.2)", output);
    }

    [Fact]
    public void OnShapeColorChanged_LogsOldAndNewColor()
    {
        using var sw = new StringWriter();
        var logger = new PictureLogger(sw);
        var red = new Color(255, 0, 0);
        var green = new Color(0, 255, 0);
        var shape = new Shape("sh1", green, new FakeGeometry());

        logger.OnShapeColorChanged(shape, red, green);

        string output = sw.ToString().TrimEnd();
        Assert.Equal("color changed sh1 (FakeGeometry) #00FF00 from #FF0000 to #00FF00", output);
    }

    [Fact]
    public void OnShapeGeometryChanged_LogsOldGeometryTypeName()
    {
        using var sw = new StringWriter();
        var logger = new PictureLogger(sw);
        var oldGeom = new FakeGeometry();
        var shape = new Shape("sh1", new Color(255, 0, 0), new FakeGeometry());

        logger.OnShapeGeometryChanged(shape, oldGeom);

        string output = sw.ToString().TrimEnd();
        Assert.Equal("geometry changed sh1 (FakeGeometry) #FF0000 from FakeGeometry", output);
    }

    [Fact]
    public void Integration_PictureEvents_LoggedCorrectly()
    {
        using var sw = new StringWriter();
        var logger = new PictureLogger(sw);
        var picture = new Picture();

        using var s1 = picture.SubscribeToShapeAdded(logger.OnShapeAdded);
        using var s2 = picture.SubscribeToShapeMoved(logger.OnShapeMoved);
        using var s3 = picture.SubscribeToShapeColorChanged(logger.OnShapeColorChanged);
        using var s4 = picture.SubscribeToShapeRemoved(logger.OnShapeRemoved);

        var shape = new Shape("rect1", new Color(255, 0, 0), new FakeGeometry(paramsString: "10 20"));
        picture.AddShape(shape);
        shape.Move(5, 7);
        shape.Color = new Color(0, 255, 0);
        picture.DeleteShape("rect1");

        string[] lines = sw.ToString().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);

        Assert.Equal(4, lines.Length);
        Assert.StartsWith("added rect1", lines[0]);
        Assert.StartsWith("moved rect1", lines[1]);
        Assert.StartsWith("color changed rect1", lines[2]);
        Assert.StartsWith("removed rect1", lines[3]);
    }

    [Fact]
    public void EndToEnd_PictureAddShape_LoggerWritesAddedLine()
    {
        using var sw = new StringWriter();
        var picture = new Picture();
        var logger = new PictureLogger(sw);
        using var sub = picture.SubscribeToShapeAdded(logger.OnShapeAdded);

        picture.AddShape(new Shape("rect1", new Color(255, 0, 0), new FakeGeometry()));

        Assert.Contains("added rect1", sw.ToString());
    }
}
