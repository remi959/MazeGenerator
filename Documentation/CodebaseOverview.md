# MazeGenerator — Codebase Documentation

This document explains how the MazeGenerator project is structured and how maze generation + rendering works.

The goal of this write-up is to be **step-by-step**: if you start at the UI and follow the call chain, you should be able to understand exactly which data structures are created, how passages are carved, and how each visualizer turns the result into pixels/meshes.

## High-level architecture

The project is split into four main layers:

- **Core model**: generic maze `CellBase` and topology base.
- **Topologies**: create cells, wire neighbors, and *emit geometry* (walls/floors) for rendering.
- **Algorithms**: carve passages by linking cells (works for any topology).
- **Visualization + UI**: render geometry in multiple ways and provide a UI to drive generation.

### Key design choice: topology-agnostic rendering

Topologies implement `IMazeTopology : IMazeGeometry` so they can provide rendering instructions via:

- `GetBounds()`
- `GetWallSegments()`
- `GetFloorPolygons()`
- `GetWallQuads(float wallHeight)`

Visualizers only consume those geometry primitives, so they never need to know whether a maze is rectangular/hex/triangular.

```mermaid
flowchart LR
  UI["UIController"] --> MC["MazeController"]
  MC -->|"creates and initializes"| Topo["IMazeTopology"]
  MC -->|"runs"| Algo["AlgorithmBase"]
  Algo -->|"uses"| Cells["CellBase graph"]

  Topo -->|"IMazeGeometry"| Geo["Bounds / Segments / Polygons / Quads"]

  Geo --> V1["VectorMazeVisualizer"]
  Geo --> V2["TextureMazeVisualizer"]
  Geo --> V3["IsometricMazeVisualizer"]
  Geo --> V4["Mesh3DMazeVisualizer"]

  V1 --> UI2["MazeVisualElement - UI Toolkit"]
  V2 --> T1["Texture2D"]
  V3 --> T2["Texture2D"]
  V4 --> M1["Mesh + preview Texture2D"]
```

## Core concepts

### Cells (`CellBase`)

A `CellBase` is a node in the maze graph.

- **Neighbors**: which cells exist adjacent to this cell (topology wires these).
- **Links**: which neighbors are connected by a passage (algorithm carves these).

Important methods/properties:

- `EdgeCount`: number of directional slots for this cell type.
- `SetNeighbor(dir, cell)` / `GetNeighbor(dir)`
- `Link(other)` / `Unlink(other)`
- `IsLinkedTo(other)`
- `HasWall(dir)` and `IsBorder(dir)`

#### How “walls” work in this project

This is the most important mental model:

- **Neighbors** are potential adjacencies ("a cell exists over there").
- **Links** are carved passages ("no wall between us").

So a wall exists on an edge when:

- there *is* a neighbor in that direction, and
- there is *not* a link to that neighbor.

In code terms (conceptually):

- Border edge: `neighbor == null`
- Internal wall: `neighbor != null && !IsLinkedTo(neighbor)`

### Topologies (`TopologyBase` + concrete topologies)

A topology:

1. Builds the set of cells.
2. Establishes neighbor relationships.
3. Emits geometry based on **borders** and **walls** (missing links).

Implemented topologies:

- `RectangularTopology` using `SquareCell`
- `HexagonalTopology` using `HexCell`
- `TriangularTopology` using `TriangleCell`

#### Step-by-step: what a topology does during Initialize

Every topology follows the same lifecycle:

1. Read `MazeSettings` (width/height/seed).
2. Allocate internal storage for cells.
3. Create the correct cell type and assign IDs.
4. Wire the neighbor graph by direction.
5. From this point onward, algorithms only care about `CellBase`.

At the end of `Initialize`, the topology has created a grid/collection where:

- Each cell’s `neighbors[direction]` points to the adjacent cell, or is missing/`null` at borders.
- No passages are carved yet; `links` is empty until an algorithm runs.

### Algorithms (`AlgorithmBase`)

Algorithms are topology-independent: they operate only on `IMazeTopology` and `CellBase`.

Implemented algorithms:

- `RecursiveBacktracker` (depth-first search carving) — produces long corridors
- `PrimsAlgorithm` (randomized Prim's / minimum spanning tree) — produces more branching
- `HuntAndKillAlgorithm` (hunt-and-kill) — hybrid of random walk and systematic search

All algorithms support both instant generation (`Generate()`) and step-by-step generation (`GenerateSteps()`) for visualization.

#### Algorithm Comparison

| Algorithm | Corridor Length | Dead Ends | Speed | Character |
|-----------|----------------|-----------|-------|-----------|
| Recursive Backtracker | Long | Few | Fast | Winding paths |
| Prim's | Short | Many | Medium | Organic branching |
| Hunt-and-Kill | Medium | Medium | Medium | Balanced |

#### Step-by-step: how `RecursiveBacktracker` carves a perfect maze

At a high level, it builds a spanning tree over the neighbor graph:

1. Choose a random start cell.
2. Mark it visited.
3. While there is work on the stack:
   - Look at the current cell.
   - Pick a random unvisited neighbor.
   - `Link` current ↔ neighbor (this removes the wall).
   - Push neighbor and continue.
   - If there is no unvisited neighbor: pop (backtrack).

The output is *perfect* (one unique path between any two cells) as long as the neighbor graph is connected.

## Runtime flow

### Generate a maze

`UIController` drives `MazeController.GenerateMaze()`, which:

1. Creates the selected topology.
2. Initializes it with `MazeSettings` (width/height/seed).
3. Runs the selected algorithm.
4. Leaves you with a fully linked cell graph inside `CurrentTopology`.

#### What “GenerateMaze” produces

After generation:

- Every cell has a stable `Id`.
- The topology still owns the cells.
- The algorithm has filled in `links` to represent passages.
- Visualizers do *not* modify the maze; they only read geometry emitted by the topology.
### Step-by-step (Animated) Generation

For vector visualization, the UI supports animated step-by-step generation:

1. `UIController` calls `MazeController.StartGenerateMazeStepwiseSpeed()` with:
   - `stepsPerSecond`: User-controlled speed (via speed slider)
   - `maxStepsPerFrame`: Cap to prevent frame drops
   - `onProgress`: Callback to refresh the visualization
   - `onComplete`: Callback when generation finishes

2. `MazeController` runs a coroutine that:
   - Yields `MazeStep` objects from the algorithm's `GenerateSteps()` iterator
   - Accumulates a "step budget" based on elapsed time
   - Calls `onProgress` to trigger visualization refresh

3. The user can click "Skip" to complete generation instantly.

This architecture decouples generation speed from frame rate and allows smooth visualization even for large mazes.
```mermaid
sequenceDiagram
  participant UI as UIController
  participant MC as MazeController
  participant T as IMazeTopology
  participant A as AlgorithmBase
  participant C as CellBase

  UI->>MC: GenerateMaze()
  MC->>MC: ValidateSettings()
  MC->>T: Create and Initialize(settings)
  MC->>A: Generate(T, settings)
  A->>T: Reset()
  A->>T: GetRandomCell(random)
  loop DFS carving
    A->>C: GetUnvisitedNeighbors()
    A->>C: Link(chosen)
  end
  MC-->>UI: CurrentTopology set
```

### Visualize a maze

After generation, `UIController` chooses a visualizer and calls `Visualize(topology)`.

- Vector: draws wall segments via UI Toolkit (`Painter2D`).
- Texture: rasterizes wall segments into a `Texture2D`.
- Isometric: projects floor polygons + wall quads to isometric 2D and rasterizes.
- Mesh3D: builds meshes from polygons/quads and also generates a 2D preview texture.

#### The key rule visualizers follow

Visualizers never inspect cells directly (no per-topology branching). Instead, they do:

1. Ask for bounds (to scale/center / choose texture size).
2. Ask for geometry primitives.
3. Render those primitives.

```mermaid
flowchart TD
  UI["UIController"] -->|"VisualizeCurrentMaze"| Topo["IMazeTopology"]
  Topo -->|"GetWallSegments"| Segs["WallSegment list"]
  Topo -->|"GetFloorPolygons"| Floors["FloorPolygon list"]
  Topo -->|"GetWallQuads"| Quads["WallQuad list"]

  Segs --> Vector["VectorMazeVisualizer"]
  Segs --> Tex["TextureMazeVisualizer"]

  Floors --> Iso["IsometricMazeVisualizer"]
  Quads --> Iso

  Floors --> Mesh["Mesh3DMazeVisualizer"]
  Quads --> Mesh
```

## Geometry contracts (`IMazeGeometry`)

### Wall segments (2D)

Used by Vector and Texture visualizers.

- Each `WallSegment` is `(Start, End)` in topology units.
- Visualizers scale/translate these into pixels.

Step-by-step wall segment generation (topology side):

1. Iterate all cells.
2. For each directional edge:
   - Compute the edge endpoints in topology units.
   - Decide if that edge is a wall:
     - border edge (`neighbor == null`) OR
     - internal edge with no passage (`!IsLinkedTo(neighbor)`)
3. (Optional) Deduplicate internal walls so shared edges aren’t emitted twice.

### Floor polygons (3D)

Used by Isometric and 3D mesh visualizers.

- Each `FloorPolygon` provides a vertex array (3, 4, 6 vertices depending on topology).
- Mesh visualizer assumes polygons are convex and uses fan triangulation.

Why polygons instead of “cells”? Because it makes renderers generic: a renderer doesn’t care if the shape has 3/4/6 sides, it just fills/triangulates the vertices.

### Wall quads (3D)

Used by Isometric and 3D mesh visualizers.

- Each `WallQuad` is four vertices: bottom-left, bottom-right, top-right, top-left.

This contract intentionally keeps walls as quads, even when the topologies aren’t axis-aligned. Visualizers can shade/sort/draw quads without understanding the topology.

## Important implementation notes

### Coordinate conventions

- Geometry is emitted in topology units.
- 2D wall segments use `Vector2 (x,y)` where `y` is mapped to **world Z** for 3D.
- Some topologies may treat their grid “row” direction differently (e.g. downward vs upward). The important rule is:
  - **Walls are derived from** `neighbor == null` (border) **or** `!IsLinkedTo(neighbor)` (closed wall).

If you add a new topology, pick a convention and document it clearly in that topology file. Visualizers rely on consistent use of `GetBounds()` and the geometry outputs, not on any particular grid orientation.

### Step-by-step: what each visualizer does

#### VectorMazeVisualizer (UI Toolkit Painter2D)

1. Reads `GetBounds()` to compute scale and padding.
2. Reads `GetWallSegments()`.
3. Converts each segment from topology units → pixels.
4. Stores the pixel-space segments for the `MazeVisualElement` to draw.
5. `MazeVisualElement` batches drawing calls via `Painter2D`.

This is the best option for crisp, resolution-independent 2D lines.

#### TextureMazeVisualizer (2D raster)

1. Reads `GetBounds()` and chooses pixels-per-unit (fixed or auto-scale).
2. Creates a `Texture2D` and clears the buffer.
3. Reads `GetWallSegments()`.
4. Converts each segment to pixel coordinates.
5. Draws thick lines into a pixel buffer.
6. Uploads the buffer to the texture.

This is typically faster than isometric for large sizes because it draws only lines, not filled polygons.

#### IsometricMazeVisualizer (2.5D raster)

1. Reads `GetBounds()` for origin and scale.
2. Reads `GetFloorPolygons()` and projects them into isometric screen space.
3. Reads `GetWallQuads()` and projects them into isometric screen space.
4. Builds a list of “shapes to draw” (floors + walls) with a sort key.
5. Sorts shapes back-to-front.
6. Fills polygons and optionally draws outlines.
7. Uploads the buffer to a `Texture2D`.

This is the most expensive renderer because it fills many polygons (lots of pixel writes).

#### Mesh3DMazeVisualizer (3D mesh)

1. Reads `GetBounds()` for origin.
2. Reads `GetFloorPolygons()` and triangulates them into a floor mesh.
3. Reads `GetWallQuads()` and adds quads into a wall mesh.
4. Assigns meshes to `MeshFilter` + `MeshRenderer`.
5. Optionally generates a 2D preview texture from wall segments.

This is the best option if you want a navigable 3D maze.

### Adding a new topology

To add a new topology that works with all current visualizers:

1. Create a new `CellBase` subclass (set `EdgeCount`, store coordinates).
2. Create a `TopologyBase` subclass that:
   - builds cells in `Initialize(settings)`
   - wires neighbors consistently in all directions
   - implements `GetBounds`, `GetWallSegments`, `GetFloorPolygons`, `GetWallQuads`
3. Register it in `MazeController.InitializeTopologyFactories()`.

### Adding a new visualizer

To add a visualizer that works with all current topologies:

1. Implement `IMazeVisualizer`.
2. Use only `IMazeTopology` geometry methods (no topology-specific types).
3. Add it to the UI selection logic if needed.

## File map (entry points)

- `Assets/Scripts/Controllers/MazeController.cs` — orchestration: creates topology, runs algorithm, hosts visualizers.
- `Assets/Scripts/UI/UIController.cs` — UI Toolkit driver for generation + visualization selection.
- `Assets/Scripts/Core/CellBase.cs` — cell graph representation (neighbors + links).
- `Assets/Scripts/Core/TopologyBase.cs` — base topology + geometry contract.
- `Assets/Scripts/Shared/Interfaces/IMazeGeometry.cs` — geometry primitives.
- `Assets/Scripts/Visualization/*Visualizer.cs` — rendering implementations.
- `Assets/Scripts/Algorithms/*.cs` — maze generation algorithms.

## UI Features

The UI (`UIController`) provides the following features:

### Generation Controls
- **Width/Height fields**: Set maze dimensions (10-250)
- **Size slider**: Quickly adjust square maze size
- **Algorithm dropdown**: Choose generation algorithm (Recursive Backtracker, Prim's, Hunt-and-Kill)
- **Topology dropdown**: Choose cell shape (Rectangular, Hexagonal, Triangular)
- **Seed field**: Set random seed (-1 for random)

### Visualization Controls
- **Visualizer dropdown**: Switch between Vector, Texture, Isometric, and 3D Mesh views
- **Zoom controls**: Zoom in/out, reset, fit-to-view
- **Mouse wheel zoom**: Ctrl+scroll to zoom

### Animation Controls (Vector mode)
- **Speed slider**: Control generation animation speed (steps per second)
- **Skip button**: Complete generation instantly during animation

### Layout Controls
- **Settings toggle**: Show/hide the settings panel
- **Safe area support**: Respects device notches and safe areas on mobile

## Troubleshooting

### “Walls are missing” or “closed pockets appear”

1. Verify topology neighbor wiring is symmetric (if A has neighbor B in direction d, B should have A in opposite direction).
2. Verify the topology’s direction→edge mapping: wall geometry must be emitted on the correct edge for each direction.
3. Confirm that internal wall deduplication logic is stable and not removing the wrong walls.

### “Maze is generated but looks clipped / scaled weird”

1. `GetBounds()` must include the outermost vertices, not just cell centers.
2. If bounds are too small, textures will crop and vector drawing will be offset.

### Isometric is slow for large mazes

That is expected: it fills polygons (lots of pixel writes). Common ways to keep it responsive:

- Lower `_cellSize` or `_scale`.
- Disable outlines (`_drawOutlines = false`).
- Consider switching to `Mesh3DMazeVisualizer` for large sizes.

---

If you want, I can also add a short “Troubleshooting” section (common causes of missing walls / wrong bounds / slow rendering) tailored to your current topologies and visualizers.
