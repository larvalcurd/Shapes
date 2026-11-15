using Shapes.Core.Listeners;
using Shapes.Gfx;

namespace Shapes.Core;

public class Shape : IDisposable
{
    private readonly ListenerList<IShapeListener> _listeners;

    private readonly Signal<Shape, double, double> _moved = new();
    private readonly Signal<Shape, Color, Color> _colorChanged = new();
    private readonly Signal<Shape, IShapeGeometry> _geometryChanged = new();

    private Color _color;

    // TODO: провести аналогию с ptr в C++, разобраться, какой тип владения геометрией
    // В C# это управляемая ссылка (GC). Shape не управляет детерминированным
    // освобождением геометрии: он не вызывает у нее Dispose и не знает, есть ли
    // у нее другие владельцы. Но, удерживая ссылку в поле _geometry, Shape продлевает
    // жизнь объекта: пока жив Shape, геометрия не будет собрана GC.
    // Ближайший аналог в C++ по смыслу это std::shared_ptr<IShapeGeometry>
    // (разделяемое удержание: объект живет, пока на него есть ссылки), но с двумя
    // отличиями: нет счетчика ссылок и нет детерминированного разрушения —
    // освобождение делает GC, и циклы он тоже умеет собирать.
    private IShapeGeometry _geometry;

    public Shape(string id, Color color, IShapeGeometry geometry)
    {
        Id = id ?? throw new ArgumentNullException(nameof(id));
        _color = color;
        _geometry = geometry ?? throw new ArgumentNullException(nameof(geometry));
        _listeners = new ListenerList<IShapeListener>(listener => listener.OnShapeChanged(this)
        );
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
            _listeners.Notify();
            _colorChanged.Raise(this, old, value);
        }
    }

    public void Dispose()
    {
        _listeners.Dispose();
        _moved.Dispose();
        _colorChanged.Dispose();
        _geometryChanged.Dispose();
    }

    public void Move(double dx, double dy)
    {
        if (dx == 0 && dy == 0) return;
        _geometry.Move(dx, dy);
        _listeners.Notify();
        _moved.Raise(this, dx, dy);
    }

    public void Draw(ICanvas canvas)
    {
        canvas.SetColor(Color);
        _geometry.Draw(canvas);
    }

    public void ReplaceGeometry(IShapeGeometry newGeometry)
    {
        ArgumentNullException.ThrowIfNull(newGeometry);

        IShapeGeometry old = _geometry;
        _geometry = newGeometry;
        _listeners.Notify();
        _geometryChanged.Raise(this, old);
    }

    public string GetTypeName() => _geometry.TypeName;

    public string GetParamsString() => _geometry.GetParamsString();

    // TODO: паттерн "прототип"
    // Используется для создания копии объекта на основе уже существующего экземпляра.
    // В данном случае реализуется глубокое копирование, так как сложный внутренний
    // объект _geometry тоже клонируется, а не просто копируется по ссылке. Это предотвращает
    // ситуацию, когда изменение геометрии у клона меняет геометрию у оригинала.
    public Shape Clone(string newId) => new(newId, Color, _geometry.Clone());

    public void AddListener(IShapeListener listener) => _listeners.Add(listener);

    public void RemoveListener(IShapeListener listener) => _listeners.Remove(listener);

    public Subscription Subscribe(IShapeListener listener) => _listeners.Subscribe(listener);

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
