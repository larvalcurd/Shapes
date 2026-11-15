using Shapes.Gfx;

namespace Shapes.Core.Events;

public record ShapeMovedEvent(Shape Shape, double Dx, double Dy);

public record ShapeColorChangedEvent(Shape Shape, Color OldColor, Color NewColor);

public record ShapeGeometryChangedEvent(Shape Shape, IShapeGeometry OldGeometry);
