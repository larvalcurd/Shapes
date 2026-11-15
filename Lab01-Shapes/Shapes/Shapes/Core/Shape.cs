using Shapes.Core.Listeners;
using Shapes.Gfx;

namespace Shapes.Core;

public class Shape : IDisposable
{
    private readonly Signal<Shape, double, double> _moved = new();
    private readonly Signal<Shape, Color, Color> _colorChanged = new();
    private readonly Signal<Shape, IShapeGeometry> _geometryChanged = new();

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
            _colorChanged.Raise(this, old, value);
        }
    }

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
        _moved.Raise(this, dx, dy);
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
        _geometryChanged.Raise(this, old);
    }

    public string GetTypeName() => _geometry.TypeName;

    public string GetParamsString() => _geometry.GetParamsString();

    public Shape Clone(string newId)
    {
        ArgumentNullException.ThrowIfNull(newId);
        return new Shape(newId, Color, _geometry.Clone());
    }

    public Subscription SubscribeToMoved(Action<Shape, double, double> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        return _moved.Connect(handler);
    }

    public Subscription SubscribeToColorChanged(Action<Shape, Color, Color> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        return _colorChanged.Connect(handler);
    }

    public Subscription SubscribeToGeometryChanged(Action<Shape, IShapeGeometry> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        return _geometryChanged.Connect(handler);
    }
}
