using System.Reactive.Subjects;
using Shapes.Core.Events;
using Shapes.Gfx;

namespace Shapes.Core;

public class Shape : IDisposable
{
    private readonly Subject<ShapeMovedEvent> _moved = new();
    private readonly Subject<ShapeColorChangedEvent> _colorChanged = new();
    private readonly Subject<ShapeGeometryChangedEvent> _geometryChanged = new();

    private Color _color;
    private IShapeGeometry _geometry;

    public Shape(string id, Color color, IShapeGeometry geometry)
    {
        Id = id ?? throw new ArgumentNullException(nameof(id));
        _geometry = geometry ?? throw new ArgumentNullException(nameof(geometry));
        _color = color;
    }

    public string Id { get; }

    public Color Color
    {
        get => _color;
        set
        {
            if (_color == value) return;
            Color old = _color;
            _color = value;
            _colorChanged.OnNext(new ShapeColorChangedEvent(this, old, value));
        }
    }

    public IObservable<ShapeMovedEvent> Moved => _moved;
    public IObservable<ShapeColorChangedEvent> ColorChanged => _colorChanged;
    public IObservable<ShapeGeometryChangedEvent> GeometryChanged => _geometryChanged;

    public void Dispose()
    {
        _moved.Dispose();
        _colorChanged.Dispose();
        _geometryChanged.Dispose();
    }

    public void Move(double dx, double dy)
    {
        if (dx == 0 && dy == 0) return;
        _geometry.Move(dx, dy);
        _moved.OnNext(new ShapeMovedEvent(this, dx, dy));
    }

    public void Draw(ICanvas canvas)
    {
        ArgumentNullException.ThrowIfNull(canvas);
        canvas.SetColor(Color);
        _geometry.Draw(canvas);
    }

    public void ReplaceGeometry(IShapeGeometry newGeometry)
    {
        ArgumentNullException.ThrowIfNull(newGeometry);
        IShapeGeometry old = _geometry;
        _geometry = newGeometry;
        _geometryChanged.OnNext(new ShapeGeometryChangedEvent(this, old));
    }

    public string GetTypeName() => _geometry.TypeName;

    public string GetParamsString() => _geometry.GetParamsString();

    public Shape Clone(string newId)
    {
        ArgumentNullException.ThrowIfNull(newId);
        return new Shape(newId, Color, _geometry.Clone());
    }

    public IDisposable SubscribeToMoved(Action<Shape, double, double> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        return _moved.Subscribe(e => handler(e.Shape, e.Dx, e.Dy));
    }

    public IDisposable SubscribeToColorChanged(Action<Shape, Color, Color> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        return _colorChanged.Subscribe(e => handler(e.Shape, e.OldColor, e.NewColor));
    }

    public IDisposable SubscribeToGeometryChanged(Action<Shape, IShapeGeometry> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        return _geometryChanged.Subscribe(e => handler(e.Shape, e.OldGeometry));
    }
}
