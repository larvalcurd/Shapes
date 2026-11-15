using Shapes.Core;
using Shapes.Gfx;

namespace Shapes.Observers;

public class PictureLogger(TextWriter output)
{
    private readonly TextWriter _output = output ?? throw new ArgumentNullException(nameof(output));

    public void OnShapeAdded(Shape shape)
    {
        ArgumentNullException.ThrowIfNull(shape);
        _output.WriteLine($"added {Describe(shape)}");
    }

    public void OnShapeRemoved(Shape shape)
    {
        ArgumentNullException.ThrowIfNull(shape);
        _output.WriteLine($"removed {Describe(shape)}");
    }

    public void OnShapeMoved(Shape shape, double dx, double dy)
    {
        ArgumentNullException.ThrowIfNull(shape);
        _output.WriteLine($"moved {Describe(shape)} by ({dx}, {dy})");
    }

    public void OnShapeColorChanged(Shape shape, Color oldColor, Color newColor)
    {
        ArgumentNullException.ThrowIfNull(shape);
        _output.WriteLine($"color changed {Describe(shape)} from {oldColor} to {newColor}");
    }

    public void OnShapeGeometryChanged(Shape shape, IShapeGeometry oldGeometry)
    {
        ArgumentNullException.ThrowIfNull(shape);
        ArgumentNullException.ThrowIfNull(oldGeometry);
        _output.WriteLine($"geometry changed {Describe(shape)} from {oldGeometry.TypeName}");
    }

    private static string Describe(Shape shape)
    {
        string paramsString = shape.GetParamsString();
        string head = $"{shape.Id} ({shape.GetTypeName()}) {shape.Color}";
        return string.IsNullOrWhiteSpace(paramsString) ? head : $"{head} {paramsString}";
    }
}
