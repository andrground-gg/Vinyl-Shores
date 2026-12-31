using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using VinylShores.Core;

namespace VinylShores.EditorTools
{
    /// <summary>
    /// Validation for the Mountain route blockout. It checks the shared layout
    /// graph and the saved scene: collision, player, camera confiner, spawn id
    /// and named landmark markers.
    /// </summary>
    public static class MountainRouteChecks
    {
        private static readonly string[] RequiredMarkers =
        {
            "Guardian_1",
            "Guardian_2",
            "Guardian_3",
            "Summit_Arena",
            "Summit_Boss",
            "Summit_DJ",
        };

        private static readonly Vector2Int[] RequiredMarkerCells =
        {
            MountainRouteLayout.Guardian1Cell,
            MountainRouteLayout.Guardian2Cell,
            MountainRouteLayout.Guardian3Cell,
            MountainRouteLayout.SummitArenaCell,
            MountainRouteLayout.SummitBossCell,
            MountainRouteLayout.SummitDjCell,
        };

        private static int failures;

        [MenuItem("Tools/Vinyl Shores/Check Mountain Route Setup")]
        public static void CheckMountainRouteSetup()
        {
            failures = 0;
            CheckLayout();
            CheckScene();
            if (failures == 0)
            {
                Debug.Log("[Mountain route] All checks passed.");
            }
            else
            {
                Debug.LogError("[Mountain route] " + failures + " check(s) failed.");
            }
        }

        public static void RunBatchChecks()
        {
            CheckMountainRouteSetup();
            EditorApplication.Exit(failures == 0 ? 0 : 1);
        }

        private static void CheckLayout()
        {
            Check(MountainRouteLayout.IsWalkable(MountainRouteLayout.SpawnCell),
                "Spawn cell is walkable.", ref failures);

            bool[,] reachable = MountainRouteLayout.ReachableFrom(MountainRouteLayout.SpawnCell);
            int reachableCount = MountainRouteLayout.ReachableCellCount(reachable);
            int walkableCount = MountainRouteLayout.WalkableCellCount();
            Check(reachableCount == walkableCount,
                "All " + walkableCount + " walkable cells are reachable from the spawn (reached " +
                reachableCount + ").", ref failures);

            for (int i = 0; i < RequiredMarkerCells.Length; i++)
            {
                Vector2Int cell = RequiredMarkerCells[i];
                Check(MountainRouteLayout.IsWalkable(cell) && reachable[cell.x, cell.y],
                    RequiredMarkers[i] + " is reachable from the spawn at " + cell + ".", ref failures);
            }
        }

        private static void CheckScene()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(MountainRouteLayout.ScenePath) == null)
            {
                Check(false, "Mountain scene exists at " + MountainRouteLayout.ScenePath + ".", ref failures);
                return;
            }

            Scene scene = EditorSceneManager.OpenScene(MountainRouteLayout.ScenePath, OpenSceneMode.Single);
            GameObject[] roots = scene.GetRootGameObjects();
            var lookup = new Dictionary<string, GameObject>();
            for (int i = 0; i < roots.Length; i++)
            {
                Transform[] children = roots[i].GetComponentsInChildren<Transform>(true);
                for (int j = 0; j < children.Length; j++)
                {
                    if (!lookup.ContainsKey(children[j].name))
                    {
                        lookup[children[j].name] = children[j].gameObject;
                    }
                }
            }

            CheckTilemaps(lookup);
            CheckPlayer(lookup);
            CheckCamera(lookup);
            CheckSpawnAndMarkers(lookup);
            Check(lookup.ContainsKey("Global Light 2D") &&
                  lookup["Global Light 2D"].GetComponent<Light2D>() != null &&
                  lookup["Global Light 2D"].GetComponent<Light2D>().lightType == Light2D.LightType.Global,
                "Scene has a Global Light 2D.", ref failures);
        }

        private static void CheckTilemaps(Dictionary<string, GameObject> lookup)
        {
            Check(lookup.ContainsKey("Grid"), "Scene has a Grid.", ref failures);
            if (!lookup.ContainsKey("Grid"))
            {
                return;
            }

            Transform grid = lookup["Grid"].transform;
            Check(grid.GetComponent<Grid>() != null && grid.GetComponent<Grid>().cellSize == new Vector3(1f, 1f, 0f),
                "Grid uses 1x1 cells.", ref failures);

            string[] visualLayers = { "Cliffs", "CliffEdges", "Ground", "FloorAccents", "Details", "Collision" };
            for (int i = 0; i < visualLayers.Length; i++)
            {
                Check(grid.Find(visualLayers[i]) != null,
                    "Grid has the " + visualLayers[i] + " tilemap.", ref failures);
            }

            Tilemap ground = FindTilemap(grid, "Ground");
            Tilemap cliffs = FindTilemap(grid, "Cliffs");
            Tilemap collision = FindTilemap(grid, "Collision");
            if (ground == null || cliffs == null || collision == null)
            {
                return;
            }

            int walkableWithoutGround = 0;
            int nonWalkableWithoutCliff = 0;
            int collisionOnWalkable = 0;
            int missingBoundaryCollision = 0;
            int boundaryCells = 0;

            for (int y = 0; y < MountainRouteLayout.Height; y++)
            {
                for (int x = 0; x < MountainRouteLayout.Width; x++)
                {
                    var cell = new Vector3Int(x, y, 0);
                    bool walkable = MountainRouteLayout.IsWalkable(x, y);
                    if (walkable)
                    {
                        if (ground.GetTile(cell) == null)
                        {
                            walkableWithoutGround++;
                        }

                        if (collision.GetTile(cell) != null)
                        {
                            collisionOnWalkable++;
                        }
                    }
                    else
                    {
                        if (cliffs.GetTile(cell) == null)
                        {
                            nonWalkableWithoutCliff++;
                        }

                        if (MountainRouteLayout.IsBoundaryNeighbor(x, y))
                        {
                            boundaryCells++;
                            if (collision.GetTile(cell) == null)
                            {
                                missingBoundaryCollision++;
                            }
                        }
                    }
                }
            }

            Check(walkableWithoutGround == 0, "Every walkable cell has a Ground tile.", ref failures);
            Check(nonWalkableWithoutCliff == 0, "Every cliff cell has a Cliff tile.", ref failures);
            Check(collisionOnWalkable == 0, "No walkable cell is blocked in the Collision tilemap.", ref failures);
            Check(boundaryCells > 0 && missingBoundaryCollision == 0,
                "All " + boundaryCells + " boundary cliff cells have collision tiles.", ref failures);

            TilemapRenderer collisionRenderer = collision.GetComponent<TilemapRenderer>();
            Check(collisionRenderer != null && !collisionRenderer.enabled,
                "Collision tilemap renderer is hidden.", ref failures);

            Rigidbody2D body = collision.GetComponent<Rigidbody2D>();
            Check(body != null && body.bodyType == RigidbodyType2D.Static && body.simulated,
                "Collision tilemap has a simulated static Rigidbody2D.", ref failures);

            TilemapCollider2D tileCollider = collision.GetComponent<TilemapCollider2D>();
            CompositeCollider2D composite = collision.GetComponent<CompositeCollider2D>();
            Check(tileCollider != null &&
                  tileCollider.compositeOperation == Collider2D.CompositeOperation.Merge,
                "TilemapCollider2D merges into the composite collider.", ref failures);
            Check(composite != null &&
                  composite.geometryType == CompositeCollider2D.GeometryType.Outlines &&
                  composite.shapeCount > 0,
                "CompositeCollider2D has generated outline shapes (shapes: " +
                (composite != null ? composite.shapeCount : 0) + ").", ref failures);
        }

        private static Tilemap FindTilemap(Transform grid, string name)
        {
            Transform child = grid.Find(name);
            return child != null ? child.GetComponent<Tilemap>() : null;
        }

        private static void CheckPlayer(Dictionary<string, GameObject> lookup)
        {
            Check(lookup.ContainsKey("Player"), "Scene has a Player object.", ref failures);
            if (!lookup.ContainsKey("Player"))
            {
                return;
            }

            GameObject player = lookup["Player"];
            Check(player.CompareTag("Player"), "Player has the Player tag.", ref failures);

            Rigidbody2D body = player.GetComponent<Rigidbody2D>();
            Check(body != null &&
                  body.bodyType == RigidbodyType2D.Dynamic &&
                  Mathf.Approximately(body.gravityScale, 0f) &&
                  body.freezeRotation,
                "Player has a top-down Dynamic Rigidbody2D.", ref failures);
            Check(player.GetComponent<Collider2D>() != null, "Player has a Collider2D.", ref failures);
            Check(player.GetComponent<PlayerMovement>() != null, "Player has PlayerMovement.", ref failures);
            Check(player.GetComponent<PlayerMovementLock>() != null, "Player has PlayerMovementLock.", ref failures);

            Vector2 spawn = MountainRouteLayout.CellCenter(MountainRouteLayout.SpawnCell);
            Vector3 position = player.transform.position;
            Check(Mathf.Approximately(position.x, spawn.x) && Mathf.Approximately(position.y, spawn.y),
                "Player starts at the Mountain entrance spawn cell.", ref failures);
        }

        private static void CheckCamera(Dictionary<string, GameObject> lookup)
        {
            Check(lookup.ContainsKey("Main Camera"), "Scene has a Main Camera.", ref failures);
            if (lookup.ContainsKey("Main Camera"))
            {
                GameObject cameraObject = lookup["Main Camera"];
                Camera camera = cameraObject.GetComponent<Camera>();
                Check(camera != null && camera.orthographic, "Main Camera is orthographic.", ref failures);
                Check(camera != null && Mathf.Approximately(camera.orthographicSize, 6f),
                    "Main Camera orthographic size is 6.", ref failures);
                Check(cameraObject.GetComponent<CinemachineBrain>() != null,
                    "Main Camera has a CinemachineBrain.", ref failures);
            }

            Check(lookup.ContainsKey("CinemachineCamera"), "Scene has a CinemachineCamera.", ref failures);
            if (!lookup.ContainsKey("CinemachineCamera"))
            {
                return;
            }

            GameObject vcamObject = lookup["CinemachineCamera"];
            CinemachineCamera vcam = vcamObject.GetComponent<CinemachineCamera>();
            CinemachineFollow follow = vcamObject.GetComponent<CinemachineFollow>();
            CinemachineConfiner2D confiner = vcamObject.GetComponent<CinemachineConfiner2D>();

            bool hasPlayer = lookup.ContainsKey("Player");
            Check(vcam != null && hasPlayer && vcam.Follow == lookup["Player"].transform,
                "CinemachineCamera follows the Player.", ref failures);
            Check(vcam != null && Mathf.Approximately(vcam.Lens.OrthographicSize, 6f),
                "CinemachineCamera lens matches the orthographic size.", ref failures);
            Check(follow != null && follow.FollowOffset == new Vector3(0f, 1f, -10f),
                "CinemachineFollow uses offset (0, 1, -10).", ref failures);

            Check(lookup.ContainsKey("CameraBorder"), "Scene has a CameraBorder object.", ref failures);
            PolygonCollider2D border = lookup.ContainsKey("CameraBorder")
                ? lookup["CameraBorder"].GetComponent<PolygonCollider2D>()
                : null;
            Check(border != null && border.isTrigger && border.pathCount == 1 &&
                  border.GetPath(0).Length == 4,
                "CameraBorder has a single rectangular polygon path.", ref failures);
            Check(confiner != null && border != null && confiner.BoundingShape2D == border,
                "CinemachineConfiner2D uses the CameraBorder polygon.", ref failures);

            if (border != null)
            {
                Vector2[] path = border.GetPath(0);
                var bounds = new Bounds();
                for (int i = 0; i < path.Length; i++)
                {
                    Vector3 worldPoint = lookup["CameraBorder"].transform.TransformPoint(path[i]);
                    if (i == 0)
                    {
                        bounds = new Bounds(worldPoint, Vector3.zero);
                    }
                    else
                    {
                        bounds.Encapsulate(worldPoint);
                    }
                }

                Check(Mathf.Approximately(bounds.min.x, 0f) && Mathf.Approximately(bounds.min.y, 0f) &&
                      Mathf.Approximately(bounds.max.x, MountainRouteLayout.Width) &&
                      Mathf.Approximately(bounds.max.y, MountainRouteLayout.Height),
                    "CameraBorder covers the whole 44x72 mountain map.", ref failures);
            }
        }

        private static void CheckSpawnAndMarkers(Dictionary<string, GameObject> lookup)
        {
            string spawnName = "Spawn_" + MountainRouteLayout.SpawnId;
            Check(lookup.ContainsKey(spawnName), "Scene has " + spawnName + ".", ref failures);
            if (lookup.ContainsKey(spawnName))
            {
                SpawnPoint spawnPoint = lookup[spawnName].GetComponent<SpawnPoint>();
                string serializedId = null;
                if (spawnPoint != null)
                {
                    SerializedObject serialized = new SerializedObject(spawnPoint);
                    SerializedProperty property = serialized.FindProperty("spawnId");
                    if (property != null)
                    {
                        serializedId = property.stringValue;
                    }
                }

                Check(spawnPoint != null && serializedId == MountainRouteLayout.SpawnId,
                    "SpawnPoint id is '" + MountainRouteLayout.SpawnId + "'.", ref failures);

                Vector2 spawn = MountainRouteLayout.CellCenter(MountainRouteLayout.SpawnCell);
                Vector3 spawnPosition = lookup[spawnName].transform.position;
                Check(Mathf.Approximately(spawnPosition.x, spawn.x) &&
                      Mathf.Approximately(spawnPosition.y, spawn.y),
                    "SpawnPoint is at the entrance spawn cell.", ref failures);
            }

            Check(lookup.ContainsKey("Landmarks"), "Scene has a Landmarks parent.", ref failures);
            Transform landmarks = lookup.ContainsKey("Landmarks")
                ? lookup["Landmarks"].transform
                : null;

            for (int i = 0; i < RequiredMarkers.Length; i++)
            {
                GameObject marker = landmarks != null ? landmarks.Find(RequiredMarkers[i])?.gameObject : null;
                if (marker == null)
                {
                    marker = lookup.ContainsKey(RequiredMarkers[i]) ? lookup[RequiredMarkers[i]] : null;
                }

                Check(marker != null, "Marker " + RequiredMarkers[i] + " exists.", ref failures);
                if (marker == null)
                {
                    continue;
                }

                Vector2 expected = MountainRouteLayout.CellCenter(RequiredMarkerCells[i]);
                Vector3 actual = marker.transform.position;
                Check(Mathf.Approximately(actual.x, expected.x) &&
                      Mathf.Approximately(actual.y, expected.y),
                    "Marker " + RequiredMarkers[i] + " sits on its layout cell.", ref failures);
            }
        }

        private static void Check(bool condition, string message, ref int failureCount)
        {
            if (condition)
            {
                Debug.Log("[Mountain route] OK: " + message);
            }
            else
            {
                failureCount++;
                Debug.LogError("[Mountain route] FAIL: " + message);
            }
        }
    }
}
