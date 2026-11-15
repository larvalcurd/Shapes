using Shapes.Core.Listeners;
using Shapes.Gfx;

namespace Shapes.Core;

public class Picture : IShapeListener, IDisposable
{
    private readonly List<Shape> _shapes = [];

    private readonly ListenerList<IPictureListener> _listeners;

    private readonly Signal<Shape> _shapeAdded = new();
    private readonly Signal<Shape> _shapeRemoved = new();
    private readonly Signal<Shape, double, double> _shapeMoved = new();
    private readonly Signal<Shape, Color, Color> _shapeColorChanged = new();
    private readonly Signal<Shape, IShapeGeometry> _shapeGeometryChanged = new();

    private readonly Dictionary<string, List<Subscription>> _shapeSubs = [];

    private bool _disposed;

    public Subscription Subscribe(IPictureListener listener)
    {
        return _listeners.Subscribe(listener);
    }

    public Subscription SubscribeToShapeAdded(Action<Shape> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        return _shapeAdded.Connect(handler);
    }

    public Subscription SubscribeToShapeRemoved(Action<Shape> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        return _shapeRemoved.Connect(handler);
    }

    public Subscription SubscribeToShapeMoved(Action<Shape, double, double> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        return _shapeMoved.Connect(handler);
    }

    public Subscription SubscribeToShapeColorChanged(Action<Shape, Color, Color> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        return _shapeColorChanged.Connect(handler);
    }

    public Subscription SubscribeToShapeGeometryChanged(Action<Shape, IShapeGeometry> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        return _shapeGeometryChanged.Connect(handler);
    }

    public void Dispose()
    {
        if (_disposed) return;

        _disposed = true;

        foreach (List<Subscription> subs in _shapeSubs.Values)
        {
            foreach (Subscription sub in subs)
            {
                sub.Dispose();
            }
        }
        _shapeSubs.Clear();

        foreach (Shape shape in _shapes) shape.RemoveListener(this);
        _shapes.Clear();

        _listeners.Dispose();

        _shapeAdded.Dispose();
        _shapeRemoved.Dispose();
        _shapeMoved.Dispose();
        _shapeColorChanged.Dispose();
        _shapeGeometryChanged.Dispose();
    }

    public Picture()
    {
        _listeners = new ListenerList<IPictureListener>(
            listener => listener.OnPictureChanged(this)
        );
    }

    public void AddShape(Shape shape)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(shape);

        if (GetShape(shape.Id) != null)
        {
            throw new InvalidOperationException(
                $"Shape with id '{shape.Id}' already exists."
            );
        }

        List<Subscription> subs = [];
        try
        {
            subs.Add(shape.SubscribeToMoved((s, dx, dy) => _shapeMoved.Raise(s, dx, dy)));
            subs.Add(shape.SubscribeToColorChanged((s, oldColor, newColor) => _shapeColorChanged.Raise(s, oldColor, newColor)));
            subs.Add(shape.SubscribeToGeometryChanged((s, oldGeometry) => _shapeGeometryChanged.Raise(s, oldGeometry)));
        }
        catch
        {
            foreach (Subscription sub in subs)
            {
                sub.Dispose();
            }
            throw;
        }

        _shapeSubs[shape.Id] = subs;
        _shapes.Add(shape);
        shape.AddListener(this);

        _shapeAdded.Raise(shape);
        _listeners.Notify();
    }

    public Shape? GetShape(string id)
    {
        return _shapes.FirstOrDefault(shape => shape.Id == id);
    }

    public void DeleteShape(string id)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        Shape? shape = GetShape(id) ?? throw new InvalidOperationException(
                $"Shape with id '{id}' does not exist."
            );

        if (_shapeSubs.Remove(id, out List<Subscription>? subs))
        {
            foreach (Subscription sub in subs)
            {
                sub.Dispose();
            }
        }

        shape.RemoveListener(this);
        _shapes.Remove(shape);


        _shapeRemoved.Raise(shape);
        _listeners.Notify();
    }

    public void CloneShape(string id, string newId)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        Shape? shape = GetShape(id) ?? throw new InvalidOperationException(
                $"Shape with id '{id}' does not exist."
            );

        Shape newShape = shape.Clone(newId);

        AddShape(newShape);
    }

    public IReadOnlyList<Shape> GetShapes()
    {
        return [.. _shapes];
    }

    public void MovePicture(double dx, double dy)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        foreach (Shape shape in _shapes.ToArray())
        {
            shape.Move(dx, dy);
        }
    }

    public void DrawPicture(ICanvas canvas)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        foreach (Shape shape in _shapes)
        {
            shape.Draw(canvas);
        }
    }

    public void AddListener(IPictureListener listener)
    {
        _listeners.Add(listener);
    }

    public void RemoveListener(IPictureListener listener)
    {
        _listeners.Remove(listener);
    }

    public void OnShapeChanged(Shape shape)
    {
        _listeners.Notify();
    }
}
