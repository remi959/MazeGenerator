# MazeGenerator - Technical Documentation

This document provides comprehensive technical documentation for the MazeGenerator project.

---

## Table of Contents

1. [Project Overview](#1-project-overview)
2. [Architectural Overview](#2-architectural-overview)
3. [Class-by-Class Documentation](#3-class-by-class-documentation)
4. [Data Flow & Control Flow](#4-data-flow--control-flow)
5. [Design Principles & Patterns](#5-design-principles--patterns)

---

## 1. Project Overview

### 1.1 Purpose

MazeGenerator is a Unity-based procedural maze generation system that supports:

- **Multiple topologies**: Rectangular (square cells), Hexagonal (6-sided cells), and Triangular (3-sided cells)
- **Multiple algorithms**: Recursive Backtracker, Prim's Algorithm, and Hunt-and-Kill
- **Multiple visualizers**: Vector (2D smooth), Texture (2D pixel), and Isometric (2.5D)

The system is designed as a demonstration of clean architecture, separation of concerns, and topology-agnostic design patterns.

### 1.2 Core System Loop

```mermaid
flowchart LR
    A[User Configures Settings] --> B[Generate Maze]
    B --> C[Create Topology]
    C --> D[Run Algorithm]
    D --> E[Emit Geometry]
    E --> F[Visualize]
    F --> A
```

1. **User Configuration**: Set dimensions, topology type, algorithm, and seed
2. **Topology Creation**: Build cell graph with neighbor relationships
3. **Algorithm Execution**: Carve passages by linking cells
4. **Geometry Emission**: Topology provides wall segments, floor polygons, and wall quads
5. **Visualization**: Renderer consumes geometry primitives (no topology-specific code)

### 1.3 Key Design Principles

| Principle                        | Application                                                                        |
| -------------------------------- | ---------------------------------------------------------------------------------- |
| **Single Responsibility**        | Each class has one reason to change (e.g., `ZoomController` only manages zoom)     |
| **Open/Closed**                  | New topologies/algorithms/visualizers can be added without modifying existing code |
| **Dependency Inversion**         | Visualizers depend on `IMazeGeometry` interface, not concrete topologies           |
| **Separation of Concerns**       | UI, business logic, and visualization are in separate layers                       |
| **Composition over Inheritance** | Managers coordinate components rather than deep inheritance hierarchies            |

---

## 2. Architectural Overview

### 2.1 System Architecture

The project is organized into distinct layers:

```mermaid
flowchart LR
    subgraph UI["UI Layer"]
        direction TB
        UC[UIController]
        ZC[ZoomController]
        VM[VisualizationManager]
    end

    subgraph Controllers["Controller Layer"]
        direction TB
        MC[MazeController]
        VR[VisualizerRegistry]
    end

    subgraph Generation["Generation"]
        direction TB
        subgraph Topologies["Topologies"]
            RT[Rectangular]
            HT[Hexagonal]
            TT[Triangular]
        end
        subgraph Algorithms["Algorithms"]
            RB[RecursiveBacktracker]
            PA[Prims]
            HK[HuntAndKill]
        end
    end

    subgraph Visualization["Visualization Layer"]
        direction TB
        VV[VectorVisualizer]
        TV[TextureVisualizer]
        IV[IsometricVisualizer]
    end

    UI --> Controllers
    Controllers --> Generation
    Controllers --> Visualization
```

**Core Abstractions**:

```mermaid
flowchart LR
    subgraph Core["Core Classes"]
        CB[CellBase]
        TB[TopologyBase]
        AB[AlgorithmBase]
    end

    subgraph Interfaces["Interfaces"]
        IMT[IMazeTopology]
        IMG[IMazeGeometry]
        IMV[IMazeVisualizer]
    end

    subgraph Helpers["Shared Helpers"]
        COL[Colors]
        MTH[MathConstants]
        STR[Strings]
        DH[DirectionHelper]
    end

    TB --> IMT
    IMT --> IMG
    Core --> Helpers
```

**Dependency Rules**:

- UI Layer depends on Controllers and Visualization
- Controllers coordinate Core and Visualization
- Core and Visualization both depend on Shared interfaces
- No circular dependencies between layers

### 2.3 Data Flow Summary

| Stage               | Source              | Data                  | Destination              |
| ------------------- | ------------------- | --------------------- | ------------------------ |
| Configuration       | UI                  | `MazeSettings`        | `MazeController`         |
| Topology Creation   | `MazeController`    | Settings              | `TopologyBase` subclass  |
| Algorithm Execution | `MazeController`    | `IMazeTopology`       | `AlgorithmBase` subclass |
| Cell Linking        | Algorithm           | `CellBase` pairs      | Cell graph               |
| Geometry Query      | Visualizer          | Interface call        | `IMazeGeometry`          |
| Rendering           | Geometry primitives | `WallSegment[]`, etc. | Visualizer output        |

---

## 3. Class-by-Class Documentation

### 3.1 Core Layer

#### 3.1.1 CellBase

**Purpose**: Abstract representation of a single cell in the maze graph. Manages neighbor relationships and passage links.

**Responsibility**: Store cell connectivity data; provide methods for linking/unlinking cells; track visitation state for algorithms.

**Why This Class Exists**: Centralizes the maze data model so algorithms and topologies share a common cell abstraction.

```mermaid
classDiagram
    class CellBase {
        <<abstract>>
        +int Id
        +abstract int EdgeCount
        +bool Visited
        #Dictionary~int,CellBase~ neighbors
        #Dictionary~int,CellBase~ links
        +IEnumerable~CellBase~ Neighbors
        +IEnumerable~CellBase~ Links
        +SetNeighbor(int direction, CellBase neighbor)
        +GetNeighbor(int direction) CellBase
        +Link(CellBase other)
        +Unlink(CellBase other)
        +IsLinkedTo(CellBase other) bool
        +HasWall(int direction) bool
        +IsBorder(int direction) bool
        +GetUnvisitedNeighbors() IEnumerable~CellBase~
        +Reset()
        #GetDirectionTo(CellBase other) int?
    }

    class SquareCell {
        +int EdgeCount = 4
        +int X
        +int Y
        +CellBase North
        +CellBase East
        +CellBase South
        +CellBase West
    }

    class HexCell {
        +int EdgeCount = 6
        +int Q
        +int R
        +CellBase North
        +CellBase NorthEast
        +CellBase SouthEast
        +CellBase South
        +CellBase SouthWest
        +CellBase NorthWest
    }

    class TriangleCell {
        +int EdgeCount = 4
        +int X
        +int Y
        +bool IsUpward
        +CellBase East
        +CellBase West
        +CellBase North
        +CellBase South
    }

    CellBase <|-- SquareCell
    CellBase <|-- HexCell
    CellBase <|-- TriangleCell
```

**Dependencies**:

- None (pure data class)

**Public API**:

| Method                    | Purpose                            | When Called             |
| ------------------------- | ---------------------------------- | ----------------------- |
| `SetNeighbor(dir, cell)`  | Establishes adjacency              | Topology initialization |
| `Link(other)`             | Creates passage (removes wall)     | Algorithm carving       |
| `Unlink(other)`           | Removes passage (adds wall)        | Maze modification       |
| `IsLinkedTo(other)`       | Checks if passage exists           | Geometry generation     |
| `HasWall(dir)`            | Checks if wall exists in direction | Geometry generation     |
| `GetUnvisitedNeighbors()` | Gets unvisited adjacent cells      | Algorithm exploration   |

**Internal Logic**:

The key insight is the distinction between **neighbors** and **links**:

- `neighbors[direction]` = "a cell exists in that direction"
- `links[direction]` = "there's a passage to that cell"

A **wall** exists when `neighbor != null && !IsLinkedTo(neighbor)`.

**Key Algorithm** (`Link` method):

```text
1. Find direction from this cell to other cell
2. Find direction from other cell to this cell
3. If both directions exist:
   a. Add other to this.links[directionToOther]
   b. Add this to other.links[directionToThis]
```

This ensures **bidirectional linking** - both cells must agree they're neighbors.

---

#### 3.1.2 TopologyBase

**Purpose**: Abstract base class for maze topologies. Defines the contract for cell management and geometry emission.

**Responsibility**: Manage cell collection; provide geometry primitives via `IMazeGeometry`; abstract away topology-specific details from visualizers.

**Why This Class Exists**: Enables topology-agnostic visualization. Any visualizer can render any topology through the common geometry interface.

```mermaid
classDiagram
    class TopologyBase {
        <<abstract>>
        #List~CellBase~ allCells
        +int CellCount
        +IEnumerable~CellBase~ Cells
        +abstract TopologyType Type
        +abstract Initialize(MazeSettings settings)
        +GetCell(int id) CellBase
        +GetRandomCell(Random random) CellBase
        +Reset()
        +abstract GetBounds() Bounds
        +abstract GetWallSegments() IEnumerable~WallSegment~
        +abstract GetFloorPolygons() IEnumerable~FloorPolygon~
        +abstract GetWallQuads(float wallHeight) IEnumerable~WallQuad~
        #InitializeCellList(int expectedCount)
        #AddCell(CellBase cell)
        #ClearCells()
    }

    class IMazeTopology {
        <<interface>>
        +int CellCount
        +IEnumerable~CellBase~ Cells
        +TopologyType Type
        +Initialize(MazeSettings settings)
        +GetCell(int id) CellBase
        +GetRandomCell(Random random) CellBase
        +Reset()
    }

    class IMazeGeometry {
        <<interface>>
        +GetBounds() Bounds
        +GetWallSegments() IEnumerable~WallSegment~
        +GetFloorPolygons() IEnumerable~FloorPolygon~
        +GetWallQuads(float wallHeight) IEnumerable~WallQuad~
    }

    IMazeTopology --|> IMazeGeometry
    TopologyBase ..|> IMazeTopology
```

**Dependencies**:

- `MazeSettings`: Configuration data
- `CellBase`: Cell instances

**Geometry Contract**:

| Method                 | Returns                 | Used By                                 |
| ---------------------- | ----------------------- | --------------------------------------- |
| `GetBounds()`          | `Bounds` (Unity struct) | All visualizers (for scaling/centering) |
| `GetWallSegments()`    | `WallSegment[]`         | Vector, Texture visualizers             |
| `GetFloorPolygons()`   | `FloorPolygon[]`        | Isometric                               |
| `GetWallQuads(height)` | `WallQuad[]`            | Isometric                               |

---

#### 3.1.3 AlgorithmBase

**Purpose**: Abstract base class for maze generation algorithms.

**Responsibility**: Define algorithm lifecycle; provide utility methods for random element selection; manage random number generator state.

**Why This Class Exists**: Ensures all algorithms follow a consistent pattern and work with any topology.

```mermaid
classDiagram
    class AlgorithmBase {
        <<abstract>>
        +abstract AlgorithmType Type
        +abstract string DisplayName
        #Random Random
        +Generate(IMazeTopology topology, MazeSettings settings)
        +GenerateSteps(IMazeTopology topology, MazeSettings settings) IEnumerable~MazeStep~
        #abstract ExecuteAlgorithm(IMazeTopology topology)
        #virtual ExecuteAlgorithmSteps(IMazeTopology topology) IEnumerable~MazeStep~
        #GetRandomElement~T~(IList~T~ list) T
    }

    class RecursiveBacktracker {
        +AlgorithmType Type = RecursiveBacktracker
        #ExecuteAlgorithm(IMazeTopology)
        #ExecuteAlgorithmSteps(IMazeTopology) IEnumerable~MazeStep~
    }

    class PrimsAlgorithm {
        +AlgorithmType Type = Prims
        -List~CellBase~ tempVisitedNeighbors
        #ExecuteAlgorithm(IMazeTopology)
        #ExecuteAlgorithmSteps(IMazeTopology) IEnumerable~MazeStep~
    }

    class HuntAndKillAlgorithm {
        +AlgorithmType Type = HuntAndKill
        -List~CellBase~ tempUnvisitedNeighbors
        #ExecuteAlgorithm(IMazeTopology)
        #ExecuteAlgorithmSteps(IMazeTopology) IEnumerable~MazeStep~
        -PerformKillPhase(CellBase current) CellBase
        -PerformHuntPhase(IMazeTopology) tuple
    }

    AlgorithmBase <|-- RecursiveBacktracker
    AlgorithmBase <|-- PrimsAlgorithm
    AlgorithmBase <|-- HuntAndKillAlgorithm
```

**Public API**:

| Method                              | Purpose                                         |
| ----------------------------------- | ----------------------------------------------- |
| `Generate(topology, settings)`      | Runs algorithm to completion                    |
| `GenerateSteps(topology, settings)` | Returns iterator for step-by-step visualization |

**Algorithm Comparison**:

| Algorithm             | Time Complexity | Corridor Length | Dead Ends | Best For          |
| --------------------- | --------------- | --------------- | --------- | ----------------- |
| Recursive Backtracker | O(n)            | Long            | Few       | Winding paths     |
| Prim's                | O(n log n)      | Short           | Many      | Organic branching |
| Hunt-and-Kill         | O(n²) worst     | Medium          | Medium    | Balanced mazes    |

---

### 3.2 Topology Implementations

#### 3.2.1 RectangularTopology

**Purpose**: Standard grid of square cells with 4 neighbors each (N, E, S, W).

```mermaid
classDiagram
    class RectangularTopology {
        -SquareCell[,] grid
        -int width
        -int height
        -float cellSize
        +TopologyType Type = Rectangular
        +int Width
        +int Height
        +Initialize(MazeSettings settings)
        +GetCellAt(int x, int y) SquareCell
        +GetBounds() Bounds
        +GetWallSegments() IEnumerable~WallSegment~
        +GetFloorPolygons() IEnumerable~FloorPolygon~
        +GetWallQuads(float wallHeight) IEnumerable~WallQuad~
        -CreateCells()
        -ConfigureNeighbors()
        -IsInBounds(int x, int y) bool
    }
```

**Coordinate System**: Standard Cartesian grid where (0,0) is bottom-left.

**Wall Deduplication Strategy**: Only emit East and North internal walls to avoid drawing shared edges twice.

---

#### 3.2.2 HexagonalTopology

**Purpose**: Grid of hexagonal cells with 6 neighbors each.

**Coordinate System**: Uses axial coordinates (q, r) internally.

- Row increases **downward** (r=0 is top)
- In geometry output, Vector2.y maps to world Z, so +Z points down

**Vertex Layout**:

```text
       3
     /   \
    4     2
    |     |
    5     1
     \   /
       0
```

**Direction-to-Edge Mapping**:

| Direction | Axial Offset | Edge Vertices |
| --------- | ------------ | ------------- |
| North     | (0, -1)      | v3 -> v4      |
| NorthEast | (1, -1)      | v2 -> v3      |
| SouthEast | (1, 0)       | v1 -> v2      |
| South     | (0, 1)       | v0 -> v1      |
| SouthWest | (-1, 1)      | v5 -> v0      |
| NorthWest | (-1, 0)      | v4 -> v5      |

**Wall Deduplication**: Uses `neighbor.Id < cell.Id` check to draw internal walls only once.

---

#### 3.2.3 TriangularTopology

**Purpose**: Grid of alternating upward and downward triangles.

**Orientation Rule**: `(x + y) % 2 == 0` is Upward triangle

**Coordinate System**: y increases **upward**.

**Direction Availability**:

- Upward triangles: East, West, South
- Downward triangles: East, West, North

**Wall Deduplication**: Uses bit-packed `long` edge keys instead of strings to avoid allocations:

```csharp
// Packs 4 coordinates into a single long
long key = ((ax + offset) << 48) | ((ay + offset) << 32) | 
           ((bx + offset) << 16) | (by + offset);
```

---

### 3.3 Controller Layer

#### 3.3.1 MazeController

**Purpose**: Main orchestrator for maze generation. Creates topologies, runs algorithms, and manages the visualizer registry.

**Responsibility**: Coordinate the generation pipeline; expose settings API; manage step-by-step generation coroutines.

```mermaid
classDiagram
    class MazeController {
        -MazeSettings settings
        -TopologyType topologyType
        -AlgorithmType algorithmType
        -Dictionary~TopologyType,Func~ topologyFactories
        -Dictionary~AlgorithmType,AlgorithmBase~ algorithms
        -IMazeTopology currentTopology
        -Coroutine generationCoroutine
        -VisualizerRegistry visualizerRegistry
        +MazeSettings Settings
        +TopologyType CurrentTopologyType
        +AlgorithmType CurrentAlgorithmType
        +IMazeTopology CurrentTopology
        +VisualizerRegistry VisualizerRegistry
        +bool IsGenerating
        +MazeStep LastStep
        +GenerateMaze() bool
        +StartGenerateMazeStepwise() bool
        +StartGenerateMazeStepwiseSpeed() bool
        +RequestSkipGeneration()
        +SetWidth(int)
        +SetHeight(int)
        +SetSeed(int)
        +SetTopologyType(TopologyType)
        +SetAlgorithmType(AlgorithmType)
        +ClearMaze()
        -InitializeTopologyFactories()
        -InitializeAlgorithms()
        -InitializeVisualizerRegistry()
        -ValidateSettings() bool
        -CreateTopology() IMazeTopology
        -ExecuteAlgorithm()
    }
```

**Unity Lifecycle**:

- `Awake()`: Initializes topology factories, algorithms, and visualizer registry

**Dependencies**:

- `MazeSettings`: Serialized configuration
- `VisualizerRegistry`: Component on same GameObject
- Topology and algorithm implementations (via dictionaries)

**Step-by-Step Generation Flow**:

```mermaid
sequenceDiagram
    participant UI as UIController
    participant MC as MazeController
    participant Algo as Algorithm
    participant Coroutine as Coroutine

    UI->>MC: StartGenerateMazeStepwiseSpeed(speed, callbacks)
    MC->>MC: CreateTopology()
    MC->>Coroutine: Start GenerateMazeStepwiseSpeedCoroutine

    loop Each Frame
        Coroutine->>Coroutine: Calculate step budget
        loop Steps this frame
            Coroutine->>Algo: MoveNext()
            Algo-->>Coroutine: MazeStep
            Coroutine->>MC: Update LastStep
        end
        Coroutine->>UI: onProgress callback
    end

    Coroutine->>UI: onComplete callback
```

---

#### 3.3.2 VisualizerRegistry

**Purpose**: Centralized management of visualizer components.

**Responsibility**: Cache `GetComponent` calls at startup; provide typed access to visualizers; ensure visualizer components exist.

**Why This Class Exists**: Extracted from `MazeController` to follow Single Responsibility Principle. Caches `GetComponent` calls in `Awake()` instead of at runtime.

```mermaid
classDiagram
    class VisualizerRegistry {
        -bool ensureVisualizersOnAwake
        -VectorMazeVisualizer vectorVisualizer
        -TextureMazeVisualizer textureVisualizer
        -IsometricMazeVisualizer isometricVisualizer
        -bool isInitialized
        +VectorMazeVisualizer VectorVisualizer
        +TextureMazeVisualizer TextureVisualizer
        +IsometricMazeVisualizer IsometricVisualizer
        +bool IsInitialized
        +Initialize()
        +TryGetVisualizer~T~(out T) bool
        +ClearAll()
        -GetOrAddComponent~T~() T
    }
```

**Unity Lifecycle**:

- `Awake()`: Calls `Initialize()` if `ensureVisualizersOnAwake` is true

---

### 3.4 UI Layer

#### 3.4.1 UIController

**Purpose**: Binds UI Toolkit elements to maze generation functionality.

**Responsibility**: Handle UI events; coordinate between `MazeController`, `ZoomController`, and `VisualizationManager`; manage safe area.

```mermaid
classDiagram
    class UIController {
        -UIDocument uiDocument
        -MazeController mazeController
        -ZoomController zoomController
        -VisualizationManager visualizationManager
        -Dictionary~string,TopologyType~ topologyTypeMap
        -Dictionary~string,HighlightColorMode~ colorModeMap
        -Awake()
        -OnEnable()
        -Update()
        -OnDisable()
        -SetupUI()
        -ValidateRequiredReferences()
        -QueryUIElements()
        -SetupDropdowns()
        -RegisterCallbacks()
        -ApplySafeArea()
        -GetPanelPixelsPerPoint() float
        -GenerateMaze()
        -ClearMaze()
        -VisualizeCurrentMaze()
        -FitToView()
    }
```

**Unity Lifecycle**:

- `Awake()`: Validates required references
- `OnEnable()`: Schedules UI setup after root element is ready
- `Update()`: Monitors safe area changes (for device rotation)
- `OnDisable()`: Unregisters callbacks

**Safe Area Handling**:

UI Toolkit uses scaled points, not raw screen pixels. The conversion:

```csharp
float pixelsPerPoint = root.panel.scaledPixelsPerPoint;
float left = Screen.safeArea.x / pixelsPerPoint;
float top = (Screen.height - Screen.safeArea.yMax) / pixelsPerPoint;
```

---

#### 3.4.2 ZoomController

**Purpose**: Manages zoom state and calculations for maze visualization.

**Responsibility**: Track current zoom level; provide zoom operations; calculate fit-to-view zoom.

```mermaid
classDiagram
    class ZoomController {
        -float minZoom
        -float maxZoom
        -float zoomStep
        -float currentZoom
        +event Action~float~ OnZoomChanged
        +float CurrentZoom
        +float MinZoom
        +float MaxZoom
        +string ZoomPercentageText
        +SetZoom(float zoom) float
        +ZoomIn() float
        +ZoomOut() float
        +ResetZoom() float
        +ApplyDelta(float delta) float
        +FitToView(Vector2 contentSize, Vector2 viewportSize) float
        +CalculateFitZoom(Vector2 contentSize, Vector2 viewportSize) float
    }
```

**Why Serializable**: Marked `[Serializable]` so it can be embedded in `UIController` as a serialized field, allowing Inspector configuration.

---

#### 3.4.3 VisualizationManager

**Purpose**: Manages visualization mode switching and rendering.

**Responsibility**: Create and manage `MazeVisualElement` and texture elements; switch between visualization modes;

```mermaid
classDiagram
    class VisualizationManager {
        -VisualizerRegistry registry
        -VisualElement mazeContainer
        -MazeVisualElement mazeVisualElement
        -VisualElement textureElement
        -VisualizationMode currentMode
        +event Action~VisualizationMode~ OnModeChanged
        +VisualizationMode CurrentMode
        +bool IsVectorMode
        +SetMode(VisualizationMode mode)
        +SetModeByIndex(int index)
        +Visualize(IMazeTopology topology)
        +ApplyZoom(float zoom)
        +GetContentSize() Vector2
        +ClearAll()
        +MarkDirtyRepaint()
        +ShowVectorView()
        -ShowTextureView(Texture2D texture)
        -SetTextureBackground(Texture2D texture)
    }
```

---

### 3.5 Visualization Layer

#### 3.5.1 VectorMazeVisualizer

**Purpose**: Vector-based maze rendering using UI Toolkit's `Painter2D`.

**Responsibility**: Transform topology geometry into screen-space segments; manage cell highlighting for step-by-step visualization.

```mermaid
classDiagram
    class VectorMazeVisualizer {
        -Color wallColor
        -Color pathColor
        -Color highlightColor
        -Color trailColor
        -float cellSize
        -float wallThickness
        -int trailLength
        -List~WallSegment~ wallSegments
        -List~CellPolygon~ cellPolygons
        -Dictionary~int,float~ cellHighlights
        -Queue~int~ recentCells
        -HighlightColorMode colorMode
        +IReadOnlyList~WallSegment~ WallSegments
        +IReadOnlyList~CellPolygon~ CellPolygons
        +IReadOnlyDictionary~int,float~ CellHighlights
        +HighlightColorMode ColorMode
        +Visualize(IMazeTopology topology)
        +Clear()
        +HighlightCell(int cellId)
        +ClearHighlights()
        +GetColorForIntensity(float intensity) Color
    }
```

**Highlighting System**:

The trail system maintains a queue of recently visited cell IDs:

1. New cells are added to `recentCells` queue
2. Oldest cells are removed when queue exceeds `trailLength`
3. Each cell gets an intensity value: `intensity = (index + 1) / count`
4. Color is computed via `HighlightColorCalculator`

---

#### 3.5.2 HighlightColorCalculator

**Purpose**: Static utility for computing highlight colors based on intensity and color mode. Only for Vector maze.

**Why This Class Exists**: Extracted from `VectorMazeVisualizer` to follow Single Responsibility Principle.

```mermaid
classDiagram
    class HighlightColorCalculator {
        <<static>>
        +GetColor(mode, intensity, trailColor, highlightColor) Color
        -GetSolidColor(intensity, trailColor, highlightColor) Color
        -GetRainbowColor(intensity) Color
        -GetHeatColor(intensity) Color
        -GetOceanColor(intensity) Color
        -GetNeonColor(intensity) Color
        -GetGrayscaleColor(intensity) Color
    }
```

**Color Mode Implementations**:

| Mode      | Algorithm                                                                                           |
| --------- | --------------------------------------------------------------------------------------------------- |
| Solid     | `Color.Lerp(trailColor, highlightColor, intensity)`                                                 |
| Rainbow   | `Color.HSVToRGB(intensity * Colors.RainbowHueRange, Colors.RainbowSaturation, Colors.RainbowValue)` |
| Heat      | 4-segment gradient using `Colors.Heat*` constants                                                   |
| Ocean     | 2-segment using `Colors.Ocean*` constants                                                           |
| Neon      | 2-segment using `Colors.Neon*` constants                                                            |
| Grayscale | `Lerp(Colors.GrayscaleMin, Colors.GrayscaleMax, intensity)`                                         |

---

#### 3.5.3 MazeVisualElement

**Purpose**: Custom UI Toolkit `VisualElement` that renders vector mazes using `Painter2D`.

**Responsibility**: Handle visual content generation; render background, cell highlights, and walls; support zoom scaling.

```mermaid
classDiagram
    class MazeVisualElement {
        +VectorMazeVisualizer Visualizer
        +float Zoom
        -OnGenerateVisualContent(MeshGenerationContext)
        -DrawBackground(Painter2D, width, height)
        -DrawCellHighlights(Painter2D)
        -DrawWalls(Painter2D)
        -DrawPlaceholder(MeshGenerationContext)
    }
```

**Rendering Pipeline**:

```mermaid
flowchart TD
    A[OnGenerateVisualContent] --> B{Has Visualizer?}
    B -->|No| C[DrawPlaceholder]
    B -->|Yes| D[DrawBackground]
    D --> E[DrawCellHighlights]
    E --> F[DrawWalls in Batches]
```

**Wall Batching**: Walls are drawn in batches of `MAX_WALLS_PER_BATCH` (2000) to prevent UI Toolkit from choking on very large mazes.

---

#### 3.5.4 TextureMazeVisualizer

**Purpose**: Rasterizes maze walls into a `Texture2D` for fast pixel-based rendering.

**When to Use**: Large mazes where vector rendering is too slow, or when a bitmap output is needed.

---

#### 3.5.5 IsometricMazeVisualizer

**Purpose**: Renders mazes in isometric (2.5D) perspective.

**Algorithm**:

1. Project 3D floor polygons to 2D isometric coordinates
2. Project 3D wall quads to 2D isometric coordinates
3. Sort all shapes back-to-front by depth key
4. Fill shapes with scanline rasterization

---

### 3.6 Shared Helpers

#### 3.6.1 Colors

**Purpose**: Centralized color constants for visualization, eliminating magic numbers throughout the codebase.

**Why This Class Exists**: Consolidates all color definitions into a single location for easy theming and maintenance.

```mermaid
classDiagram
    class Colors {
        <<static>>
        +Color 1
        +Color 2
        +Color X
    }
```

**Color Categories**:

| Category       | Constants                                                                       | Used By                    |
| -------------- | ------------------------------------------------------------------------------- | -------------------------- |
| Heat Gradient  | `HeatBlue`, `HeatCyan`, `HeatGreen`, `HeatYellow`, `HeatRed`                    | `HighlightColorCalculator` |
| Ocean Gradient | `OceanDeepBlue`, `OceanMidBlue`, `OceanSeafoam`                                 | `HighlightColorCalculator` |
| Neon Gradient  | `NeonDeepPurple`, `NeonViolet`, `NeonMagenta`                                   | `HighlightColorCalculator` |
| Rainbow        | `RainbowHueRange`, `RainbowSaturation`, `RainbowValue`                          | `HighlightColorCalculator` |
| Grayscale      | `GrayscaleMin`, `GrayscaleMax`                                                  | `HighlightColorCalculator` |
| Isometric      | `IsometricLeftWall`, `IsometricRightWall`, `IsometricFloor`, `IsometricOutline` | `IsometricMazeVisualizer`  |
| Vector         | `VectorHighlight`, `VectorTrail`                                                | `VectorMazeVisualizer`     |
| Placeholder    | `PlaceholderBackground`, `PlaceholderCross`                                     | `MazeVisualElement`        |

---

#### 3.6.2 MathConstants

**Purpose**: Centralized mathematical constants for geometry calculations, avoiding repeated `Mathf.Sqrt()` calls and magic numbers.

**Why This Class Exists**: Pre-computed values improve performance and make geometric relationships explicit.

```mermaid
classDiagram
    class MathConstants {
        <<static>>
        +float Sqrt3
        +float HalfSqrt3
        +float Cos30
        +float Sin30
        +float HexVerticalSpacing
        +float HexOddRowOffset
    }
```

**Constant Definitions**:

| Constant             | Value          | Purpose                      |
| -------------------- | -------------- | ---------------------------- |
| `Sqrt3`              | `√3 ≈ 1.732`   | Hexagonal horizontal spacing |
| `HalfSqrt3`          | `√3/2 ≈ 0.866` | Triangle height calculation  |
| `Cos30`              | `0.8660254`    | Isometric X projection       |
| `Sin30`              | `0.5`          | Isometric Y projection       |
| `HexVerticalSpacing` | `1.5`          | Hex row spacing multiplier   |
| `HexOddRowOffset`    | `0.5`          | Odd row horizontal offset    |

**Usage Examples**:

```csharp
// HexagonalTopology - hex center calculation
float horizSpacing = MathConstants.Sqrt3 * cellSize;
float vertSpacing = MathConstants.HexVerticalSpacing * cellSize;

// TriangularTopology - triangle height
triHeight = cellSize * MathConstants.HalfSqrt3;

// IsometricMazeVisualizer - 2.5D projection
float isoX = (worldPos.x - worldPos.z) * MathConstants.Cos30;
float isoY = worldPos.y - (worldPos.x + worldPos.z) * MathConstants.Sin30;
```

---

## 4. Data Flow & Control Flow

### 4.1 Maze Generation Flow

```mermaid
sequenceDiagram
    participant User
    participant UI as UIController
    participant MC as MazeController
    participant Topo as TopologyBase
    participant Algo as AlgorithmBase
    participant Cell as CellBase

    User->>UI: Click "Generate"
    UI->>MC: GenerateMaze()
    MC->>MC: ValidateSettings()

    MC->>Topo: Create (via factory)
    MC->>Topo: Initialize(settings)
    Topo->>Topo: CreateCells()
    Topo->>Topo: ConfigureNeighbors()

    MC->>Algo: Generate(topology, settings)
    Algo->>Topo: Reset()
    Algo->>Topo: GetRandomCell()

    loop Until all cells visited
        Algo->>Cell: GetUnvisitedNeighbors()
        Cell-->>Algo: neighbors[]
        Algo->>Cell: Link(chosen)
        Cell->>Cell: links[dir] = chosen
    end

    MC-->>UI: CurrentTopology set
    UI->>UI: VisualizeCurrentMaze()
```

### 4.2 Visualization Flow

```mermaid
sequenceDiagram
    participant UI as UIController
    participant VM as VisualizationManager
    participant Vis as Visualizer
    participant Topo as IMazeTopology
    participant Geo as IMazeGeometry

    UI->>VM: Visualize(topology)
    VM->>Vis: Visualize(topology)

    Vis->>Geo: GetBounds()
    Geo-->>Vis: Bounds

    alt Vector/Texture Mode
        Vis->>Geo: GetWallSegments()
        Geo-->>Vis: WallSegment[]
    else Isometric/3D Mode
        Vis->>Geo: GetFloorPolygons()
        Geo-->>Vis: FloorPolygon[]
        Vis->>Geo: GetWallQuads(height)
        Geo-->>Vis: WallQuad[]
    end

    Vis->>Vis: Render geometry
    VM->>VM: ApplyZoom()
```

### 4.3 Update Loop Execution Order

| Phase | Component           | Method                    | Purpose                  |
| ----- | ------------------- | ------------------------- | ------------------------ |
| 1     | Unity               | `Update()`                | Frame start              |
| 2     | `UIController`      | `Update()`                | Check safe area changes  |
| 3     | `MazeController`    | Coroutine                 | Process generation steps |
| 4     | `MazeVisualElement` | `OnGenerateVisualContent` | Render on dirty          |

---

## 5. Design Principles & Patterns

### 5.1 Separation of Concerns

The codebase is organized into distinct layers:

| Layer             | Concern          | Example Classes                             |
| ----------------- | ---------------- | ------------------------------------------- |
| **UI**            | User interaction | `UIController`, `ZoomController`            |
| **Controller**    | Orchestration    | `MazeController`, `VisualizerRegistry`      |
| **Core**          | Domain logic     | `CellBase`, `TopologyBase`, `AlgorithmBase` |
| **Visualization** | Rendering        | `VectorMazeVisualizer`, `MazeVisualElement` |
| **Shared**        | Contracts        | `IMazeTopology`, `IMazeGeometry`            |

### 5.2 Single Responsibility Principle

Each class has one reason to change:

| Class                      | Single Responsibility       |
| -------------------------- | --------------------------- |
| `CellBase`                 | Store cell connectivity     |
| `ZoomController`           | Manage zoom state           |
| `VisualizationManager`     | Switch visualization modes  |
| `HighlightColorCalculator` | Compute highlight colors    |
| `VisualizerRegistry`       | Manage visualizer lifecycle |

### 5.3 Strategy Pattern

**Algorithms**: Different maze generation strategies implementing `AlgorithmBase`:

- `RecursiveBacktracker` — Depth-first search
- `PrimsAlgorithm` — Minimum spanning tree
- `HuntAndKillAlgorithm` — Hybrid approach

**Visualizers**: Different rendering strategies implementing `IMazeVisualizer`:

- `VectorMazeVisualizer` — Painter2D vector graphics
- `TextureMazeVisualizer` — Pixel rasterization
- `IsometricMazeVisualizer` — 2.5D projection

### 5.4 Template Method Pattern

`AlgorithmBase.Generate()` defines the skeleton:

1. Initialize random
2. Reset topology
3. Call `ExecuteAlgorithm()` (abstract — implemented by subclasses)

### 5.5 Factory Pattern

`MazeController` uses factory functions for topology creation:

```csharp
topologyFactories = new Dictionary<TopologyType, Func<IMazeTopology>>
{
    { TopologyType.Rectangular, () => new RectangularTopology() },
    { TopologyType.Hexagonal, () => new HexagonalTopology() },
    { TopologyType.Triangular, () => new TriangularTopology() }
};
```

### 5.6 Observer Pattern

Events for loose coupling:

- `ZoomController.OnZoomChanged` — Notifies UI of zoom changes
- `VisualizationManager.OnModeChanged` — Notifies of mode switches

---
