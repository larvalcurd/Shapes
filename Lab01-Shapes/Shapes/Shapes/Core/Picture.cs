using System.Reactive.Subjects;
using Shapes.Core.Events;
using Shapes.Gfx;

namespace Shapes.Core;

public class Picture : IDisposable
{
    private readonly List<Shape> _shapes = [];

    private readonly Subject<Shape> _shapeAdded = new();
    private readonly Subject<Shape> _shapeRemoved = new();
    private readonly Subject<ShapeMovedEvent> _shapeMoved = new();
    private readonly Subject<ShapeColorChangedEvent> _shapeColorChanged = new();
    private readonly Subject<ShapeGeometryChangedEvent> _shapeGeometryChanged = new();

    private readonly Dictionary<string, List<IDisposable>> _shapeSubs = [];

    private bool _disposed;

    public IObservable<Shape> ShapeAdded => _shapeAdded;
    public IObservable<Shape> ShapeRemoved => _shapeRemoved;
    public IObservable<ShapeMovedEvent> ShapeMoved => _shapeMoved;
    public IObservable<ShapeColorChangedEvent> ShapeColorChanged => _shapeColorChanged;
    public IObservable<ShapeGeometryChangedEvent> ShapeGeometryChanged => _shapeGeometryChanged;

    public IDisposable SubscribeToShapeAdded(Action<Shape> handler)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(handler);
        return _shapeAdded.Subscribe(handler);
    }

    public IDisposable SubscribeToShapeRemoved(Action<Shape> handler)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(handler);
        return _shapeRemoved.Subscribe(handler);
    }

    public IDisposable SubscribeToShapeMoved(Action<Shape, double, double> handler)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(handler);
        return _shapeMoved.Subscribe(e => handler(e.Shape, e.Dx, e.Dy));
    }

    public IDisposable SubscribeToShapeColorChanged(Action<Shape, Color, Color> handler)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(handler);
        return _shapeColorChanged.Subscribe(e => handler(e.Shape, e.OldColor, e.NewColor));
    }

    public IDisposable SubscribeToShapeGeometryChanged(Action<Shape, IShapeGeometry> handler)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(handler);
        return _shapeGeometryChanged.Subscribe(e => handler(e.Shape, e.OldGeometry));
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

        List<IDisposable> subs = [];
        try
        {
            subs.Add(shape.Moved.Subscribe(e => _shapeMoved.OnNext(e)));
            subs.Add(shape.ColorChanged.Subscribe(e => _shapeColorChanged.OnNext(e)));
            subs.Add(shape.GeometryChanged.Subscribe(e => _shapeGeometryChanged.OnNext(e)));
        }
        catch
        {
            foreach (IDisposable sub in subs)
            {
                sub.Dispose();
            }
            throw;
        }

        _shapeSubs[shape.Id] = subs;
        _shapes.Add(shape);

        _shapeAdded.OnNext(shape);
    }

    public Shape? GetShape(string id)
    {
        ArgumentNullException.ThrowIfNull(id);
        return _shapes.FirstOrDefault(shape => shape.Id == id);
    }

    public void DeleteShape(string id)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(id);

        Shape? shape = GetShape(id) ?? throw new InvalidOperationException(
            $"Shape with id '{id}' does not exist."
        );

        if (_shapeSubs.Remove(id, out List<IDisposable>? subs))
        {
            foreach (IDisposable sub in subs)
            {
                sub.Dispose();
            }
        }

        _shapes.Remove(shape);

        _shapeRemoved.OnNext(shape);
    }

    public void CloneShape(string id, string newId)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(newId);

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
        ArgumentNullException.ThrowIfNull(canvas);

        foreach (Shape shape in _shapes)
        {
            shape.Draw(canvas);
        }
    }

    public void Dispose()
    {
        if (_disposed) return;

        _disposed = true;

        foreach (List<IDisposable> subs in _shapeSubs.Values)
        {
            foreach (IDisposable sub in subs)
            {
                sub.Dispose();
            }
        }
        _shapeSubs.Clear();
        _shapes.Clear();

        _shapeAdded.Dispose();
        _shapeRemoved.Dispose();
        _shapeMoved.Dispose();
        _shapeColorChanged.Dispose();
        _shapeGeometryChanged.Dispose();
    }
}
