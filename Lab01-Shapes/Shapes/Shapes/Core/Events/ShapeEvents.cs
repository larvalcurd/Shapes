using Shapes.Gfx;

namespace Shapes.Core.Events;

public readonly record struct ShapeMovedEvent(Shape Shape, double Dx, double Dy);

public readonly record struct ShapeColorChangedEvent(Shape Shape, Color OldColor, Color NewColor);

public readonly record struct ShapeGeometryChangedEvent(Shape Shape, IShapeGeometry OldGeometry);
