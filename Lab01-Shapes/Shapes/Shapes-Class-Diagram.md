# UML Диаграмма классов проекта Shapes

Данный документ содержит актуальную архитектуру проекта (Задание 5 — использование готовой библиотеки сигналов и слотов System.Reactive):
1. **Каноническую схему паттерна «Стратегия» (Strategy, GoF)** и её проекцию на кодовую базу.
2. **Схему паттерна «Наблюдатель» в модели Reactive / Signals & Slots (System.Reactive / Rx.NET)** и её проекцию на кодовую базу.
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

## 2. Паттерн проектирования «Наблюдатель» в модели Signals & Slots (System.Reactive)

### 2.1. Схема интеграции System.Reactive (Rx.NET)

```mermaid
classDiagram
    direction LR

    class IObservable~TEvent~ {
        <<interface>>
        +Subscribe(IObserver~TEvent~ observer) IDisposable
    }

    class IObserver~TEvent~ {
        <<interface>>
        +OnNext(TEvent value) void
        +OnError(Exception error) void
        +OnCompleted() void
    }

    class Subject~TEvent~ {
        +OnNext(TEvent value) void
        +Subscribe(IObserver~TEvent~ observer) IDisposable
        +Dispose() void
    }

    class IDisposable {
        <<interface>>
        +Dispose() void
    }

    IObservable <|.. Subject
    IObserver <|.. Subject
    Subject ..> IDisposable : returns connection
```

### 2.2. Проекция на кодовую базу Shapes (Задание 5)

В Задании 5 собственная инфраструктура событий (`Signal<T>`, `ListenerList<T>`, `Subscription`) была заменена на промышленную библиотеку **System.Reactive (Rx.NET)**:
1. **`Shape` (Subject / Signal Emitter):** Содержит три экземпляра `Subject<TEvent>`: `_moved`, `_colorChanged`, `_geometryChanged`. Предоставляет свойства `IObservable<...>` и методы подписки `SubscribeTo...`, возвращающие стандартный `IDisposable`.
2. **`Picture` (Observer & Signal Emitter):** 
   - **Observer для `Shape`:** При `AddShape` подписывается на потоки событий фигуры (`shape.Moved`, `shape.ColorChanged`, `shape.GeometryChanged`), сохраняя токены `IDisposable` в `_shapeSubs`. При изменении фигуры `Picture` ретранслирует события в собственные `Subject`. При `DeleteShape` подписки уничтожаются.
   - **Subject для внешних подписчиков:** Предоставляет 5 раздельных потоков (`IObservable`) и удобные точки подключения `SubscribeToShape...`.
3. **`PictureLogger` (Slot / Handler):** Предоставляет методы-слоты (`OnShapeAdded`, `OnShapeMoved` и т.д.), подключаемые в качестве обработчиков `Action<TEvent>`.

| Элемент архитектуры | C++ (Boost.Signals2) | Реализация в проекте (System.Reactive) | Описание |
|---|---|---|---|
| **Сигнал (Signal)** | `boost::signals2::signal<Sig>` | `Subject<TEvent>` / `IObservable<TEvent>` | Источник событий с методами `Subscribe` и `OnNext`. |
| **Слот (Slot)** | Вызываемый объект (лямбда, метод) | Делегат `Action<TEvent>` / `IObserver<TEvent>` | Обработчик событий. |
| **Соединение (Connection)** | `boost::signals2::connection` | `IDisposable` | Стандартный интерфейс BCL для управления временем жизни связи. |
| **Scoped-соединение** | `boost::signals2::scoped_connection` | `using (IDisposable sub = ...)` | Автоматическая RAII-отписка при выходе из блока `using`. |

---

## 3. Архитектура рабочих классов (Production)

```mermaid
classDiagram
    direction TB

    namespace Shapes_Core_Events {
        class ShapeMovedEvent {
            <<record struct>>
            +Shape Shape
            +double Dx
            +double Dy
        }

        class ShapeColorChangedEvent {
            <<record struct>>
            +Shape Shape
            +Color OldColor
            +Color NewColor
        }

        class ShapeGeometryChangedEvent {
            <<record struct>>
            +Shape Shape
            +IShapeGeometry OldGeometry
        }
    }

    namespace Shapes_Core {
        class Picture {
            -List~Shape~ _shapes
            -Subject~Shape~ _shapeAdded
            -Subject~Shape~ _shapeRemoved
            -Subject~ShapeMovedEvent~ _shapeMoved
            -Subject~ShapeColorChangedEvent~ _shapeColorChanged
            -Subject~ShapeGeometryChangedEvent~ _shapeGeometryChanged
            -Dictionary~string_List_IDisposable~~ _shapeSubs
            -bool _disposed
            +IObservable~Shape~ ShapeAdded
            +IObservable~Shape~ ShapeRemoved
            +IObservable~ShapeMovedEvent~ ShapeMoved
            +IObservable~ShapeColorChangedEvent~ ShapeColorChanged
            +IObservable~ShapeGeometryChangedEvent~ ShapeGeometryChanged
            +SubscribeToShapeAdded(Action~Shape~ handler) IDisposable
            +SubscribeToShapeRemoved(Action~Shape~ handler) IDisposable
            +SubscribeToShapeMoved(Action~Shape_double_double~ handler) IDisposable
            +SubscribeToShapeColorChanged(Action~Shape_Color_Color~ handler) IDisposable
            +SubscribeToShapeGeometryChanged(Action~Shape_IShapeGeometry~ handler) IDisposable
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
            -Subject~ShapeMovedEvent~ _moved
            -Subject~ShapeColorChangedEvent~ _colorChanged
            -Subject~ShapeGeometryChangedEvent~ _geometryChanged
            +IObservable~ShapeMovedEvent~ Moved
            +IObservable~ShapeColorChangedEvent~ ColorChanged
            +IObservable~ShapeGeometryChangedEvent~ GeometryChanged
            +Move(double dx, double dy) void
            +Draw(ICanvas canvas) void
            +ReplaceGeometry(IShapeGeometry newGeometry) void
            +GetTypeName() string
            +GetParamsString() string
            +Clone(string newId) Shape
            +SubscribeToMoved(Action~Shape_double_double~ handler) IDisposable
            +SubscribeToColorChanged(Action~Shape_Color_Color~ handler) IDisposable
            +SubscribeToGeometryChanged(Action~Shape_IShapeGeometry~ handler) IDisposable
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

    %% Связи внутри Core
    Picture "1" *-- "0..*" Shape
    Picture ..> IDisposable : manages
    Shape "1" *-- "1" IShapeGeometry
    Shape ..> ICanvas : uses
    Registry ..> IShapeGeometry : creates

    %% Использование System.Reactive событий
    Shape ..> ShapeMovedEvent : emits
    Shape ..> ShapeColorChangedEvent : emits
    Shape ..> ShapeGeometryChangedEvent : emits
    Picture ..> ShapeMovedEvent : relays
    Picture ..> ShapeColorChangedEvent : relays
    Picture ..> ShapeGeometryChangedEvent : relays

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

        class ReactiveLibraryTests {
            +Subject_MultipleSubscribers_AllReceiveNotificationInOrder() void
            +Subject_UnsubscribeAnotherDuringOnNext_UnsubscribedObserverNotCalledInCurrentRound() void
            +Subject_SubscribeDuringOnNext_NewObserverNotCalledInCurrentEmission() void
            +Subject_SelfUnsubscribeDuringOnNext_NotCalledOnNextEmission() void
            +Subject_DisposedTwice_IsIdempotentAndSafe() void
            +Subject_Dispose_DisallowsFurtherEmissions_ThrowsObjectDisposedException() void
            +Subject_OnCompleted_SignalsCompletionWithoutDisposing() void
        }

        class PictureLoggerTests {
            +OnShapeAdded_LogsAddedShape() void
            +OnShapeRemoved_LogsRemovedShape() void
            +OnShapeMoved_LogsMovedShapeWithOffsets() void
            +OnShapeColorChanged_LogsOldAndNewColor() void
            +OnShapeGeometryChanged_LogsOldGeometryTypeName() void
            +Integration_PictureEvents_LoggedCorrectly() void
            +EndToEnd_PictureAddShape_LoggerWritesAddedLine() void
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
