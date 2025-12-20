# Copilot instructions (MazeGenerator / Unity)

## Big picture
- Runtime entry point is [Assets/Scripts/Controllers/MazeController.cs](../Assets/Scripts/Controllers/MazeController.cs): creates a topology, runs an algorithm, then UI/visualizers consume the result.
- Core abstraction is **topology-agnostic geometry**:
  - Topologies implement `IMazeTopology : IMazeGeometry` ([Assets/Scripts/Shared/Interfaces/IMazeTopology.cs](../Assets/Scripts/Shared/Interfaces/IMazeTopology.cs), [Assets/Scripts/Shared/Interfaces/IMazeGeometry.cs](../Assets/Scripts/Shared/Interfaces/IMazeGeometry.cs)).
  - Visualizers render via `GetBounds()`, `GetWallSegments()`, `GetFloorPolygons()`, `GetWallQuads()` and should not contain topology-specific logic.

## Key concepts & data flow
- Cell connectivity is modeled via `CellBase` neighbors + links ([Assets/Scripts/Core/CellBase.cs](../Assets/Scripts/Core/CellBase.cs)):
  - `SetNeighbor(dir, cell)` defines adjacency; `Link(other)` removes the wall (adds passage).
  - `HasWall(dir)` is true when a neighbor exists but there is no link in that direction.
- Algorithms inherit `AlgorithmBase` and only manipulate cells via `Visited`, `GetUnvisitedNeighbors()`, and `Link()` ([Assets/Scripts/Core/AlgorithmBase.cs](../Assets/Scripts/Core/AlgorithmBase.cs), [Assets/Scripts/Algorithms/RecursiveBackTracker.cs](../Assets/Scripts/Algorithms/RecursiveBackTracker.cs)).
- `MazeSettings` clamps width/height (10..250) and supports seeded generation (`seed < 0` means random) ([Assets/Scripts/Data/MazeSettings.cs](../Assets/Scripts/Data/MazeSettings.cs)).

## Project conventions
- Namespaces are `Assets.Scripts.*` and folders mirror namespaces (e.g., `Assets/Scripts/Topologies/*`).
- Direction math lives in `DirectionHelper` (offsets + opposites) and is reused by topologies ([Assets/Scripts/Shared/Helpers/DirectionHelper.cs](../Assets/Scripts/Shared/Helpers/DirectionHelper.cs)).
- Geometry deduping is topology-specific; follow existing patterns:
  - Rectangular draws only internal East/North walls (see [Assets/Scripts/Topologies/RectangularTopology.cs](../Assets/Scripts/Topologies/RectangularTopology.cs)).
  - Hex uses `neighbor.Id < cell.Id` to draw internal edges once (see [Assets/Scripts/Topologies/HexagonalTopology.cs](../Assets/Scripts/Topologies/HexagonalTopology.cs)).
  - Triangular uses a hashed edge key to dedupe (see [Assets/Scripts/Topologies/TriangularTopology.cs](../Assets/Scripts/Topologies/TriangularTopology.cs)).

## Coordinate gotchas (read before editing geometry)
- Hex topology treats **row as increasing downward**; its `Vector2.y` maps to Unity world `Z` and therefore `+Z` points down for that topology (docstring in [Assets/Scripts/Topologies/HexagonalTopology.cs](../Assets/Scripts/Topologies/HexagonalTopology.cs)).
- Triangular topology treats **y as increasing upward** in maze space (docstring in [Assets/Scripts/Topologies/TriangularTopology.cs](../Assets/Scripts/Topologies/TriangularTopology.cs)).

## Extending the system
- Add a new algorithm:
  - Implement `AlgorithmBase.ExecuteAlgorithm(IMazeTopology)`.
  - Register in `MazeController.InitializeAlgorithms()` and add an enum value in [Assets/Scripts/Shared/Enums/AlgorithmType.cs](../Assets/Scripts/Shared/Enums/AlgorithmType.cs).
- Add a new topology:
  - Derive from `TopologyBase` ([Assets/Scripts/Core/TopologyBase.cs](../Assets/Scripts/Core/TopologyBase.cs)).
  - Implement `Initialize(settings)` + all `IMazeGeometry` methods.
  - Register factory in `MazeController.InitializeTopologyFactories()` and add enum value in [Assets/Scripts/Shared/Enums/TopologyType.cs](../Assets/Scripts/Shared/Enums/TopologyType.cs).
- Add a new visualizer:
  - Implement `IMazeVisualizer` and consume only `IMazeGeometry` data (example: [Assets/Scripts/Visualization/VectorMazeVisualizer.cs](../Assets/Scripts/Visualization/VectorMazeVisualizer.cs)).

## UI wiring
- UI uses UI Toolkit; `UIController` queries elements by string IDs from `Strings` and drives `MazeController` ([Assets/Scripts/UI/UIController.cs](../Assets/Scripts/UI/UIController.cs), [Assets/Scripts/Shared/Helpers/Strings.cs](../Assets/Scripts/Shared/Helpers/Strings.cs)).

## Developer workflow (Windows / VS Code)
- Unity version: `6000.3.0f1` (see [ProjectSettings/ProjectVersion.txt](../ProjectSettings/ProjectVersion.txt)). Open the folder in Unity Hub, enter Play Mode, and use the UI to generate/visualize.
- Compile/check C# from VS Code: run the task `build` (msbuild) via VS Code tasks ([.vscode/tasks.json](../.vscode/tasks.json)).
- Debug: use VS Code launch config “Attach to Unity” (requires `visualstudiotoolsforunity.vstuc`) ([.vscode/launch.json](../.vscode/launch.json), [.vscode/extensions.json](../.vscode/extensions.json)).
- Note: `.vscode/settings.json` hides `ProjectSettings/`, `Library/`, `*.unity`, `*.prefab`, etc. If you need to inspect them, temporarily adjust the exclude list.
