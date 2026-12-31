# Mountain Route — Blockout Notes

Standalone Mountain exploration blockout on branch `feature/mountain-route`.
The scene is a walkable uphill route with three guardian clearings and a
summit arena, built from the existing Ninja Adventure tiles and sprites.

This document covers the **route blockout**. The content pass has since added
the guide, three guardians, Summit DJ, temporary Mountain songs/charts, dialogue
UI, the Forest → Mountain transition and Build Settings entry; see
`documents/Mountain_Dialogue_Script.md` and `documents/Mountain_Transition.md`.

- `SpawnPoint` uses the convention `FromForest` and is now targeted by
  `ForestToMountain` in `Forest.unity`; `Mountain.unity` is enabled in Build
  Settings.
- The `Landmarks` markers remain empty transforms for placement; the NPCs are
  separate root objects at those cells.

## Files

| Path | Purpose |
| --- | --- |
| `Assets/Editor/MountainRouteLayout.cs` | Shared 44×72 grid layout, walkable regions, marker cells and connectivity helpers. |
| `Assets/Editor/MountainRouteBuilder.cs` | Rebuilds the scene (`Tools > Vinyl Shores > Build Mountain Route Scene`). |
| `Assets/Editor/MountainRouteChecks.cs` | Validates layout, tiles, collision, player, camera and markers (`Tools > Vinyl Shores > Check Mountain Route Setup`). |
| `Assets/Scenes/Mountain_Level/Mountain.unity` | The standalone Mountain blockout scene. |
| `Assets/Tiles/Mountain/TilesetRelief_53..55,65..67.asset` | Cliff rim/fill Tile assets created from the existing `TilesetRelief.png` sprites. |
| `documents/Mountain_Route.md` | This document. |

## Map layout

The Grid uses 1×1 cells. Map bounds are `x: 0..44`, `y: 0..72`; the route
climbs in switchbacks from the bottom entrance to the top summit arena.
All walkable regions overlap so they form one connected corridor.

| Region | Cell rectangle (x, y, width, height) |
| --- | --- |
| Entrance room | `17, 2, 10, 7` |
| Entrance corridor | `20, 8, 5, 7` |
| Guardian 1 clearing (left) | `8, 13, 16, 9` |
| East corridor | `23, 15, 14, 5` |
| Right vertical corridor | `32, 15, 5, 17` |
| Guardian 2 clearing (right) | `23, 27, 15, 10` |
| West corridor | `4, 29, 20, 5` |
| Left vertical corridor | `4, 29, 5, 18` |
| Guardian 3 clearing (left) | `4, 43, 17, 10` |
| Final vertical corridor | `18, 45, 5, 15` |
| Summit arena (snow) | `11, 58, 21, 11` |

Named points (cell → world position; a cell centre is `x + 0.5, y + 0.5`):

| Object | Cell | World position |
| --- | --- | --- |
| `Spawn_FromForest` / `Player` start | `21, 4` | `21.5, 4.5` |
| `Guardian_1` marker | `15, 17` | `15.5, 17.5` |
| `Guardian_2` marker | `29, 31` | `29.5, 31.5` |
| `Guardian_3` marker | `12, 47` | `12.5, 47.5` |
| `Summit_Arena` marker | `21, 63` | `21.5, 63.5` |
| `Summit_Boss` marker | `21, 64` | `21.5, 64.5` |
| `Summit_DJ` marker | `21, 66` | `21.5, 66.5` |

## Scene setup

- **Visuals**: `Grid` children `Cliffs`, `CliffEdges`, `Ground`, `FloorAccents`
  and `Details`. Walkable ground uses brown floor tiles; the summit uses snow
  tiles with brown accents for the entry path, boss dais and DJ dais. Cliffs
  use the relief fill/rim tiles, with scattered 2×2 trees and rocks from the
  nature tileset.
- **Collision**: hidden `Collision` tilemap using the existing
  `Assets/Tiles/Beach/Collision/Blocked.asset`. Every non-walkable cell
  touching the route is painted, with a `TilemapCollider2D`
  (`CompositeOperation.Merge`), `CompositeCollider2D` (outlines) and static
  `Rigidbody2D`.
- **Player**: tagged `Player`, Dynamic `Rigidbody2D` with gravity 0 and frozen
  rotation, capsule collider, `PlayerMovement` and `PlayerMovementLock`.
- **Camera**: `Main Camera` (orthographic size 6, `CinemachineBrain`) driven by
  `CinemachineCamera` with `CinemachineFollow` offset `(0, 1, -10)` and
  `CinemachineConfiner2D` bound to the `CameraBorder` polygon covering
  `0..44 × 0..72`.
- **Lighting**: `Global Light 2D`.
- **Spawn**: `Spawn_FromForest` with `SpawnPoint` id `FromForest`.
- **Markers**: `Landmarks/Guardian_1`, `Guardian_2`, `Guardian_3`,
  `Summit_Arena`, `Summit_Boss`, `Summit_DJ` — empty transforms only.

## Manual Play Mode check (local)

1. Open the project in Unity `6000.3.12f1` and open
   `Assets/Scenes/Mountain_Level/Mountain.unity`.
2. In the Hierarchy confirm `Grid` has `Cliffs`, `CliffEdges`, `Ground`,
   `FloorAccents`, `Details` and `Collision`; check `Player`,
   `Spawn_FromForest`, `Landmarks` markers, `CameraBorder`,
   `CinemachineCamera`, `Main Camera` and `Global Light 2D` exist.
3. Press **Play**. The player starts in the bottom entrance room at
   `(21.5, 4.5)`.
4. Move with **WASD** or **arrow keys** (no diagonal movement) and follow the
   route uphill:
   - Go north through the entrance corridor into the first left clearing and
     reach `Guardian_1` around `(15.5, 17.5)`.
   - Head east across the corridor, north up the right side, and reach
     `Guardian_2` around `(29.5, 31.5)`.
   - Head west across the middle corridor, north up the left side, and reach
     `Guardian_3` around `(12.5, 47.5)`.
   - Head east to the final corridor, north into the snowy summit arena, and
     reach `Summit_Arena` around `(21.5, 63.5)`; `Summit_Boss` and
     `Summit_DJ` are just above it at `(21.5, 64.5)` and `(21.5, 66.5)`.
   - You can inspect the marker transforms in the Hierarchy while playing to
     compare positions if needed.
5. **Collision check**: at each clearing and corridor, walk into the cliff
   edges (top, bottom and sides). The player should stop and never pass through
   cliffs, leave the walkable route, or escape the map boundary. Check the
   entrance room walls and the walls of the summit arena too.
6. **Camera check**: while walking, the camera should follow smoothly without
   revealing the void outside the 44×72 map. In long corridors and at the
   entrance/summit edges the camera should clamp inside the map bounds, with
   the player staying visible.
7. Stop Play Mode and confirm the Console has no errors.
8. Optional: run `Tools > Vinyl Shores > Check Mountain Route Setup` to
   re-run the automated setup checks.

## Automated validation

Menu: `Tools > Vinyl Shores > Check Mountain Route Setup`.

Batch mode (from the repository root; adjust `Unity.exe` path if needed):

```bash
UNITY="/mnt/c/Program Files/Unity/Hub/Editor/6000.3.12f1/Editor/Unity.exe"
PROJ="$(wslpath -w "$PWD/VinylShoresSource")"
"$UNITY" -batchmode -nographics -quit -projectPath "$PROJ" \
  -executeMethod VinylShores.EditorTools.MountainRouteBuilder.BuildMountainRouteScene
"$UNITY" -batchmode -nographics -projectPath "$PROJ" \
  -executeMethod VinylShores.EditorTools.MountainRouteChecks.RunBatchChecks
```

The check verifies the full route graph is reachable from the spawn, all
landmark markers are reachable, every walkable cell has ground, every cliff
cell has a cliff tile, boundary collision covers the whole route with a
non-empty composite outline, the player/camera/spawn wiring and marker
positions.
