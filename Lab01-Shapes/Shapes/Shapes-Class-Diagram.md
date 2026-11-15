# UML Диаграмма классов проекта Shapes

Данный документ содержит актуальную архитектуру проекта (Задание 4 — типизированные события и сигналы):
1. **Каноническую схему паттерна «Стратегия» (Strategy, GoF)** и её проекцию на кодовую базу.
2. **Каноническую схему паттерна «Наблюдатель» (Observer, GoF / Signals & Slots)** и её проекцию на кодовую базу.
3. **Полную диаграмму рабочих классов (Production)** — структура работающей системы с разделением на слои и подсистемы.
4. **Диаграмму тестов и моков (Tests & Mocks)** — модульное тестирование и тестовые дублёры.

---

## 1. Паттерн проектирования «Стратегия» (Strategy, GoF)

### 1.1. Абстрактная схема паттерна (в общем виде)

```mermaid
classDiagram
    direction LR

    class Context {
        -Strategy _strategy
        +ContextInterface() void
        +SetStrategy(Strategy s) void
    }

    class Strategy {
        <<interface>>
        +AlgorithmInterface() void
    }

    class ConcreteStrategyA {
        +AlgorithmInterface() void
    }

    class ConcreteStrategyB {
        +AlgorithmInterface() void
    }

    Context o-- "1" Strategy : aggregates
    Strategy <|.. ConcreteStrategyA
    Strategy <|.. ConcreteStrategyB
```

### 1.2. Проекция на кодовую базу Shapes

| Роль в паттерне GoF | Класс в проекте Shapes | Описание роли |
|---|---|---|
| **Context** | `Shape` | Хранит состояние фигуры (`Id`, `Color`) и ссылку на интерфейс стратегии `_geometry`. Делегирует выполнение алгоритмов (`Move`, `Draw`, `GetParamsString`, `Clone`) объекту стратегии. Позволяет динамически подменять стратегию через `ReplaceGeometry`. |
| **Strategy** | `IShapeGeometry` | Общий интерфейс алгоритмов геометрического представления. Задает единый контракт для перемещения, отрисовки на холсте и вычисления параметров. |
| **ConcreteStrategy** | `CircleGeometry`, `RectangleGeometry`, `LineGeometry`, `TriangleGeometry`, `TextGeometry` | Конкретные реализации алгоритмов под каждую фигуру (математика координат, вызовы методов `ICanvas`). |
| **Client** | `Picture` / Команды CLI | Создаёт контекст `Shape`, передавая ему нужную геометрию, созданную через `Registry`. |

---

## 2. Паттерн проектирования «Наблюдатель» (Observer / Signals & Slots)

### 2.1. Схема механизма сигналов и слотов

```mermaid
classDiagram
    direction LR

    class Signal~TArgs~ {
        -ListenerList~Action~TArgs~~ _handlers
        +Connect(Action~TArgs~ handler) Subscription
        +Raise(TArgs args) void
        +Dispose() void
    }

    class ListenerList~T~ {
        -List~Tuple~T_long~~ _listeners
        -HashSet~long~ _activeIds
        +Subscribe(T listener) Subscription
        +Notify(Action~T~ invoke) void
        +Dispose() void
    }

    class Subscription {
        -Action _unsubscribe
        +Take() Subscription
        +Dispose() void
    }

    class Slot {
        <<delegate Action>>
        +Invoke(TArgs args) void
    }

    Signal o-- "1" ListenerList~T~ : wraps
    ListenerList ..> Subscription : creates
    Signal ..> Slot : notifies
```

### 2.2. Проекция на кодовую базу Shapes (Задание 4)

В Задании 4 классический `IObserver` с универсальным `Update()` эволюционировал в **типизированные события (Signals & Slots)**:
1. **`Shape` (Subject / Signal Emitter):** Содержит независимые сигналы `_moved`, `_colorChanged`, `_geometryChanged`. Предоставляет клиентам публичные методы подписки `SubscribeToMoved`, `SubscribeToColorChanged`, `SubscribeToGeometryChanged`.
2. **`Picture` (Observer & Signal Emitter):** 
   - **Observer для `Shape`:** При вызове `AddShape` картина подписывается на сигналы фигуры, сохраняя токены `Subscription` в `_shapeSubs`. При изменении фигуры `Picture` транслирует это в собственные сигналы. При `DeleteShape` подписки уничтожаются.
   - **Subject / Signal Emitter для внешних подписчиков:** Предоставляет 5 раздельных точек подписки (`SubscribeToShapeAdded`, `SubscribeToShapeRemoved`, `SubscribeToShapeMoved`, `SubscribeToShapeColorChanged`, `SubscribeToShapeGeometryChanged`).
3. **`PictureLogger` (Slot / Handler):** Не реализует жестких интерфейсов, а предоставляет методы-слоты (`OnShapeAdded`, `OnShapeMoved` и т.д.), передаваемые в качестве делегатов `Action<...>`.

| Элемент архитектуры | Реализация в проекте | Описание |
|---|---|---|
| **Сигналы (Signals)** | `Signal<T1>`, `Signal<T1, T2>`, `Signal<T1, T2, T3>` | Источники событий с методами `Connect` и `Raise`. |
| **Слоты (Slots)** | Делегаты `Action<...>`, методы `PictureLogger` | Обработчики событий (лямбды, функции, методы классов). |
| **Соединение (Connection)** | `Subscription` (`IDisposable`) | RAII-объект, управляющий временем жизни подписки с поддержкой семантики перемещения через `Take()`. |
| **Диспетчер подписчиков** | `ListenerList<T>` | Безопасная рассылка со снимком (`snapshot`), защита от модификации списка на лету через `_activeIds`. |

---

## 3. Архитектура рабочих классов (Production)

```mermaid
classDiagram
    direction TB

    namespace Shapes_Core {
        class Picture {
            -List~Shape~ _shapes
            -Signal~Shape~ _shapeAdded
            -Signal~Shape~ _shapeRemoved
            -Signal~Shape_double_double~ _shapeMoved
            -Signal~Shape_Color_Color~ _shapeColorChanged
            -Signal~Shape_IShapeGeometry~ _shapeGeometryChanged
            -Dictionary~string_List_Subscription~~ _shapeSubs
            -bool _disposed
            +SubscribeToShapeAdded(Action~Shape~ handler) Subscription
            +SubscribeToShapeRemoved(Action~Shape~ handler) Subscription
            +SubscribeToShapeMoved(Action~Shape_double_double~ handler) Subscription
            +SubscribeToShapeColorChanged(Action~Shape_Color_Color~ handler) Subscription
            +SubscribeToShapeGeometryChanged(Action~Shape_IShapeGeometry~ handler) Subscription
            +AddShape(Shape shape) void
            +GetShape(string id) Shape
            +DeleteShape(string id) void
            +CloneShape(string id, string newId) void
            +GetShapes() IReadOnlyList~Shape~
            +MovePicture(double dx, double dy) void
            +DrawPicture(ICanvas canvas) void
            +Dispose() void
        }

        class Shape {
            +string Id
            +Color Color
            -IShapeGeometry _geometry
            -Signal~Shape_double_double~ _moved
            -Signal~Shape_Color_Color~ _colorChanged
            -Signal~Shape_IShapeGeometry~ _geometryChanged
            +Move(double dx, double dy) void
            +Draw(ICanvas canvas) void
            +ReplaceGeometry(IShapeGeometry newGeometry) void
            +GetTypeName() string
            +GetParamsString() string
            +Clone(string newId) Shape
            +SubscribeToMoved(Action~Shape_double_double~ handler) Subscription
            +SubscribeToColorChanged(Action~Shape_Color_Color~ handler) Subscription
            +SubscribeToGeometryChanged(Action~Shape_IShapeGeometry~ handler) Subscription
            +Dispose() void
        }

        class Signal~T1~ {
            -ListenerList~Action~T1~~~ _handlers
            +Connect(Action~T1~ handler) Subscription
            +Raise(T1 a) void
            +Dispose() void
        }

        class IShapeGeometry {
            <<interface>>
            +string TypeName
            +Move(double dx, double dy) void
            +Draw(ICanvas canvas) void
            +GetParamsString() string
            +Clone() IShapeGeometry
        }

        class Registry {
            -Dictionary~string_Func~ _factories
            +Register(string typeName, Func factory) void
            +Create(string typeName, string rawParams) IShapeGeometry
        }
    }

    namespace Shapes_Core_Listeners {
        class ListenerList~T~ {
            -List~Tuple~T_long~~ _listeners
            -HashSet~long~ _activeIds
            -long _nextId
            -bool _disposed
            +Subscribe(T listener) Subscription
            +Notify(Action~T~ invoke) void
            +Dispose() void
        }

        class Subscription {
            -Action _unsubscribe
            +Take() Subscription
            +Dispose() void
        }
    }

    namespace Shapes_Core_Geometries {
        class LineGeometry {
            -double _x1, _y1, _x2, _y2
            +string TypeName
            +Move(double dx, double dy) void
            +Draw(ICanvas canvas) void
            +GetParamsString() string
            +Clone() IShapeGeometry
            +Parse(string raw)$ LineGeometry
        }

        class CircleGeometry {
            -double _x, _y, _r
            +string TypeName
            +Move(double dx, double dy) void
            +Draw(ICanvas canvas) void
            +GetParamsString() string
            +Clone() IShapeGeometry
            +Parse(string raw)$ CircleGeometry
        }

        class RectangleGeometry {
            -double _left, _top, _width, _height
            +string TypeName
            +Move(double dx, double dy) void
            +Draw(ICanvas canvas) void
            +GetParamsString() string
            +Clone() IShapeGeometry
            +Parse(string raw)$ RectangleGeometry
        }

        class TriangleGeometry {
            -double _x1, _y1, _x2, _y2, _x3, _y3
            +string TypeName
            +Move(double dx, double dy) void
            +Draw(ICanvas canvas) void
            +GetParamsString() string
            +Clone() IShapeGeometry
            +Parse(string raw)$ TriangleGeometry
        }

        class TextGeometry {
            -double _left, _top, _fontSize
            -string _text
            +string TypeName
            +Move(double dx, double dy) void
            +Draw(ICanvas canvas) void
            +GetParamsString() string
            +Clone() IShapeGeometry
            +Parse(string raw)$ TextGeometry
        }
    }

    namespace Shapes_Observers {
        class PictureLogger {
            -TextWriter _output
            +OnShapeAdded(Shape shape) void
            +OnShapeRemoved(Shape shape) void
            +OnShapeMoved(Shape shape, double dx, double dy) void
            +OnShapeColorChanged(Shape shape, Color oldColor, Color newColor) void
            +OnShapeGeometryChanged(Shape shape, IShapeGeometry oldGeometry) void
        }
    }

    namespace Shapes_Gfx_and_Formatting {
        class ICanvas {
            <<interface>>
            +SetColor(Color color) void
            +MoveTo(double x, double y) void
            +LineTo(double x, double y) void
            +DrawEllipse(double cx, double cy, double rx, double ry) void
            +DrawText(double left, double top, double fontSize, string text) void
        }

        class SvgCanvas {
            -List~string~ _elements
            -double _width, _height
            -double _currentX, _currentY
            -string _currentColor
            +SetColor(Color color) void
            +MoveTo(double x, double y) void
            +LineTo(double x, double y) void
            +DrawEllipse(double cx, double cy, double rx, double ry) void
            +DrawText(double left, double top, double fontSize, string text) void
            +Save(string path) void
        }

        class ConsoleDebugCanvas {
            +SetColor(Color color) void
            +MoveTo(double x, double y) void
            +LineTo(double x, double y) void
            +DrawEllipse(double cx, double cy, double rx, double ry) void
            +DrawText(double left, double top, double fontSize, string text) void
        }

        class Color {
            <<record struct>>
            +byte R
            +byte G
            +byte B
            +ToString() string
        }

        class NumberFormat {
            <<static>>
            +Parse(string s)$ double
            +Format(double v)$ string
        }
    }

    namespace Shapes_Commands {
        class ICommand {
            <<interface>>
            +Execute(string argsRaw) string
        }

        class CommandDispatcher {
            -Dictionary~string_ICommand~ _commands
            -TextWriter _output
            +Register(string name, ICommand command) void
            +Dispatch(string line) void
        }

        class ColorParser {
            <<static>>
            +Parse(string value)$ Color
        }

        class AddShapeCommand {
            -Picture _picture
            -Registry _registry
            +Execute(string args) string
        }

        class ChangeShapeCommand {
            -Picture _picture
            -Registry _registry
            +Execute(string args) string
        }

        class ChangeColorCommand {
            -Picture _picture
            +Execute(string args) string
        }

        class MoveShapeCommand {
            -Picture _picture
            +Execute(string args) string
        }

        class MovePictureCommand {
            -Picture _picture
            +Execute(string args) string
        }

        class DeleteShapeCommand {
            -Picture _picture
            +Execute(string args) string
        }

        class CloneShapeCommand {
            -Picture _picture
            +Execute(string args) string
        }

        class DrawShapeCommand {
            -Picture _picture
            -ICanvas _canvas
            +Execute(string args) string
        }

        class DrawPictureCommand {
            -Picture _picture
            -ICanvas _canvas
            +Execute(string args) string
        }

        class ListCommand {
            -Picture _picture
            -TextWriter _output
            +Execute(string args) string
        }
    }

    namespace ShapesApp {
        class Bootstrap {
            <<static>>
            +Create()$ Tuple
        }

        class Program {
            <<static>>
            +Main(string[] args)$ void
        }
    }

    %% Реализации IDisposable
    IDisposable <|.. Picture
    IDisposable <|.. Shape
    IDisposable <|.. ListenerList~T~
    IDisposable <|.. Subscription
    IDisposable <|.. Signal~T1~

    %% Связи внутри Core
    Picture "1" *-- "0..*" Shape
    Picture *-- "5" Signal~T1~ : events
    Picture ..> Subscription : manages
    Shape "1" *-- "1" IShapeGeometry
    Shape *-- "3" Signal~T1~ : events
    Shape ..> ICanvas : uses
    Registry ..> IShapeGeometry : creates

    %% Реализация сигналов поверх ListenerList
    Signal~T1~ *-- "1" ListenerList~T~
    ListenerList~T~ ..> Subscription : creates

    %% Реализация стратегий геометрии
    IShapeGeometry <|.. LineGeometry
    IShapeGeometry <|.. CircleGeometry
    IShapeGeometry <|.. RectangleGeometry
    IShapeGeometry <|.. TriangleGeometry
    IShapeGeometry <|.. TextGeometry

    %% Связи внутри Gfx
    ICanvas <|.. SvgCanvas
    ICanvas <|.. ConsoleDebugCanvas

    %% Связи в слое Commands
    ColorParser ..> Color
    CommandDispatcher --> ICommand : registers 0..*
    ICommand ..> Picture : operates on

    ICommand <|.. AddShapeCommand
    ICommand <|.. ChangeShapeCommand
    ICommand <|.. ChangeColorCommand
    ICommand <|.. MoveShapeCommand
    ICommand <|.. MovePictureCommand
    ICommand <|.. DeleteShapeCommand
    ICommand <|.. CloneShapeCommand
    ICommand <|.. DrawShapeCommand
    ICommand <|.. DrawPictureCommand
    ICommand <|.. ListCommand

    AddShapeCommand ..> Registry : uses
    ChangeShapeCommand ..> Registry : uses
    DrawShapeCommand ..> ICanvas : uses
    DrawPictureCommand ..> ICanvas : uses

    %% Связи в ShapesApp
    Bootstrap ..> CommandDispatcher : creates & configures
    Bootstrap ..> Registry : configures
    Bootstrap ..> PictureLogger : attaches as slots
    Program ..> Bootstrap : calls
```

---

## 4. Тестовые классы и моки (Tests & Mocks)

```mermaid
classDiagram
    direction TB

    namespace Shapes_Tests {
        class PictureEventsTests {
            +AddShape_WhenShapeIsAdded_HandlerCalledWithShape() void
            +ShapeMoved_DoesNotCallShapeAddedHandler() void
            +MoveShape_WhenShapeIsMoved_PassesCorrectArgumentsToHandler() void
            +OneObject_SubscribedToMultipleEvents_EachHandlerReceivesItsOwnEvent() void
            +Subscriptions_DisposingOneEventType_DoesNotAffectOtherEventTypes() void
            +ShapeAdded_TwoSubscribers_BothHandlersCalledWithSameShape() void
            +ShapeFromPicture_DirectColorChange_RaisesPictureEvent() void
            +ShapeFromPicture_DirectMove_RaisesPictureMovedEvent() void
            +ShapeFromPicture_DirectReplaceGeometry_RaisesPictureGeometryChangedEvent() void
        }

        class ShapeEventsTests {
            +Move_NonZeroDelta_RaisesMovedEvent() void
            +Move_ZeroDelta_DoesNotRaiseMovedEvent() void
            +Color_WhenChanged_RaisesColorChangedEvent() void
            +Color_WhenSetToSameValue_DoesNotRaiseEvent() void
            +ReplaceGeometry_RaisesGeometryChangedEventWithOldGeometry() void
            +Subscription_Disposed_StopsReceivingEvents() void
        }

        class ListenerListTests {
            +Listener_RemovesAnother_SecondDoesNotGetNotified() void
            +Listener_RemovesOne_OthersStillNotified() void
            +Listener_AddsNew_NewDoesNotGetCurrent() void
            +Listener_RemovedThenReadded_DoesNotGetCurrent() void
            +SelfRemoving_NoDoubleCall() void
            +Dispose_DuringNotification_StopsDispatch() void
        }

        class PictureLoggerTests {
            +OnShapeAdded_LogsAddedShape() void
            +OnShapeRemoved_LogsRemovedShape() void
            +OnShapeMoved_LogsMovedShapeWithOffsets() void
            +OnShapeColorChanged_LogsOldAndNewColor() void
            +OnShapeGeometryChanged_LogsOldGeometryTypeName() void
            +Integration_PictureEvents_LoggedCorrectly() void
        }

        class ShapeTests {
            +Move_ChangesCoordinates_AndPreserveShapeProperties() void
            +ReplaceGeometry_ChangesTypeName_AndPreservesIdAndColor() void
            +Draw_SetsColorAndPassesSameCanvasBeforeDrawingGeometry() void
            +Clone_CreatesIndependentCopy_AndPreservesOriginalProperties() void
            +Move_OnClone_DoesNotAffectOriginal() void
        }

        class PictureTests {
            +AddShape_DuplicateId_ThrowsInvalidOperationException() void
        }
    }

    namespace Shapes_Tests_Mocks {
        class FakeCanvas {
            -List~CanvasCall~ _calls
            +IReadOnlyList~CanvasCall~ Calls
            +SetColor(Color color) void
            +MoveTo(double x, double y) void
            +LineTo(double x, double y) void
            +DrawEllipse(double cx, double cy, double rx, double ry) void
            +DrawText(double left, double top, double fontSize, string text) void
        }

        class FakeGeometry {
            +IReadOnlyList~double_double~ MoveCalls
            +int DrawCallCount
            +int DrawOrder
            +ICanvas LastCanvas
            +FakeGeometry LastClonedResult
            +int CloneCallCount
            +string TypeName
            +Move(double dx, double dy) void
            +Draw(ICanvas canvas) void
            +GetParamsString() string
            +Clone() IShapeGeometry
        }

        class OrderCounter {
            -int _next
            +Next() int
        }

        class CanvasCall {
            <<record>>
            +int Order
            +string Method
            +object[] Args
        }
    }

    class ICanvas {
        <<interface>>
    }

    class IShapeGeometry {
        <<interface>>
    }

    %% Реализации интерфейсов моками
    ICanvas <|.. FakeCanvas
    IShapeGeometry <|.. FakeGeometry

    FakeCanvas *-- "0..*" CanvasCall
    FakeCanvas ..> OrderCounter
    FakeGeometry ..> OrderCounter

    %% Использование в тестах
    ShapeTests ..> FakeGeometry : uses
    ShapeTests ..> FakeCanvas : uses
    ShapeEventsTests ..> FakeGeometry : uses
    PictureEventsTests ..> FakeGeometry : uses
    PictureLoggerTests ..> FakeGeometry : uses
```
