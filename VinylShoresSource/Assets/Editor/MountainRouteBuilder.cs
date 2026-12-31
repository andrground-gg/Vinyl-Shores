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
    /// Builds the standalone Mountain route blockout. The scene uses tiles and
    /// sprites from the existing Ninja Adventure pack, a collision tilemap
    /// around the whole walkable route, and a Cinemachine camera confined to
    /// the map bounds. NPCs, dialogue, songs and progression are intentionally
    /// left for the follow-up Mountain tasks; only named landmarks are placed.
    /// </summary>
    public static class MountainRouteBuilder
    {
        private const string BeachTileFolder = "Assets/Tiles/Beach";
        private const string BlockedTilePath = "Assets/Tiles/Beach/Collision/Blocked.asset";
        private const string BeachPrefabPath = "Assets/Tiles/Beach/Beach.prefab";
        private const string ReliefTexturePath =
            "Assets/Sprites/NinjaAdventure/Backgrounds/Tilesets/TilesetRelief.png";

        private const float CameraOrthographicSize = 6f;

        // Each tree is a 2x2 sprite from TilesetNature: top-left, top-right,
        // bottom-left, bottom-right.
        private static readonly string[][] TreeTileSets =
        {
            new[] { "TilesetNature_0", "TilesetNature_1", "TilesetNature_20", "TilesetNature_21" },
            new[] { "TilesetNature_2", "TilesetNature_3", "TilesetNature_22", "TilesetNature_23" },
            new[] { "TilesetNature_4", "TilesetNature_5", "TilesetNature_24", "TilesetNature_25" },
            new[] { "TilesetNature_6", "TilesetNature_7", "TilesetNature_26", "TilesetNature_27" },
            new[] { "TilesetNature_8", "TilesetNature_9", "TilesetNature_28", "TilesetNature_29" },
            new[] { "TilesetNature_10", "TilesetNature_11", "TilesetNature_30", "TilesetNature_31" },
        };

        private static readonly string[] RockTileNames =
        {
            "TilesetNature_338",
            "TilesetNature_339",
            "TilesetNature_340",
        };

        private static readonly string[] CliffFillSpriteNames =
        {
            "TilesetRelief_65",
            "TilesetRelief_66",
            "TilesetRelief_67",
        };

        private static readonly string[] CliffRimSpriteNames =
        {
            "TilesetRelief_53",
            "TilesetRelief_54",
            "TilesetRelief_55",
        };

        private static readonly Color CliffColor = new Color(0.50f, 0.50f, 0.64f, 1f);
        private static readonly Color CliffRimColor = new Color(0.95f, 0.84f, 0.76f, 1f);

        [MenuItem("Tools/Vinyl Shores/Build Mountain Route Scene")]
        public static void BuildMountainRouteScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Exit Play mode before building the Mountain route scene.");
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(MountainRouteLayout.ScenePath) != null &&
                !Application.isBatchMode)
            {
                bool overwrite = EditorUtility.DisplayDialog(
                    "Mountain Route Scene",
                    MountainRouteLayout.ScenePath + " already exists. Overwrite it?",
                    "Overwrite",
                    "Cancel");
                if (!overwrite)
                {
                    return;
                }
            }

            DialogueArtLibrary.EnsureFolder("Assets/Scenes/Mountain_Level");
            DialogueArtLibrary.EnsureFolder(MountainRouteLayout.TileFolder);

            // Start the new scene before loading tile and sprite assets so the
            // scene switch cannot unload the native asset references we paint with.
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            TileBase[] cliffFillTiles = EnsureReliefTiles(CliffFillSpriteNames);
            TileBase[] cliffRimTiles = EnsureReliefTiles(CliffRimSpriteNames);
            if (!AllTilesValid(cliffFillTiles) || !AllTilesValid(cliffRimTiles))
            {
                Debug.LogError("Could not load the Mountain cliff tiles. Scene generation aborted.");
                return;
            }

            TileBase[] groundTiles = LoadTileAssets(
                BuildFloorTileNames(new[] { 273, 294, 316 }, 10));
            TileBase[] snowTiles = LoadTileAssets(
                BuildFloorTileNames(new[] { 243, 263, 283, 305 }, 10));
            TileBase[] rockTiles = LoadTileAssets(RockTileNames);
            TileBase blockedTile = AssetDatabase.LoadAssetAtPath<TileBase>(BlockedTilePath);
            if (!AllTilesValid(groundTiles) || !AllTilesValid(snowTiles) ||
                !AllTilesValid(rockTiles) || blockedTile == null)
            {
                Debug.LogError("Could not load the Mountain floor, decor or collision tiles. Scene generation aborted.");
                return;
            }

            var treeTiles = new TileBase[TileTileSetsCount()][];
            for (int i = 0; i < treeTiles.Length; i++)
            {
                treeTiles[i] = LoadTileAssets(TreeTileSets[i]);
                if (!AllTilesValid(treeTiles[i]))
                {
                    Debug.LogError("Could not load Mountain tree tiles. Scene generation aborted.");
                    return;
                }
            }

            Sprite playerSprite = DialogueArtLibrary.LoadSpriteFrame(
                DialogueArtLibrary.PlayerSpritePath,
                DialogueArtLibrary.PlayerSpriteFrame);
            if (playerSprite == null)
            {
                Debug.LogWarning("Player sprite not found. Using the placeholder sprite.");
                playerSprite = DialogueArtLibrary.GetOrCreatePlaceholderSprite(
                    DialogueArtLibrary.PlayerPlaceholderPath,
                    new Color(0.20f, 0.55f, 1.00f, 1f),
                    new Color(0.06f, 0.18f, 0.42f, 1f));
            }

            if (playerSprite == null)
            {
                Debug.LogError("Could not create the player sprite. Scene generation aborted.");
                return;
            }

            GameObject gridObject = new GameObject("Grid");
            Grid grid = gridObject.AddComponent<Grid>();
            grid.cellSize = new Vector3(1f, 1f, 0f);

            Material tileMaterial = LoadTemplateTileMaterial();
            Tilemap cliffs = CreateTilemap("Cliffs", gridObject.transform, -20, CliffColor, true, tileMaterial);
            Tilemap cliffEdges = CreateTilemap("CliffEdges", gridObject.transform, -15, CliffRimColor, true, tileMaterial);
            Tilemap ground = CreateTilemap("Ground", gridObject.transform, 0, Color.white, true, tileMaterial);
            Tilemap floorAccents = CreateTilemap("FloorAccents", gridObject.transform, 2, Color.white, true, tileMaterial);
            Tilemap details = CreateTilemap("Details", gridObject.transform, 5, Color.white, true, tileMaterial);
            Tilemap collision = CreateTilemap("Collision", gridObject.transform, 0, Color.white, false, tileMaterial);

            PaintRoute(cliffs, cliffEdges, ground, floorAccents, details, collision,
                cliffFillTiles, cliffRimTiles, groundTiles, snowTiles, rockTiles, treeTiles, blockedTile);

            ConfigureCollision(collision);

            Vector2 spawnPosition = MountainRouteLayout.CellCenter(MountainRouteLayout.SpawnCell);
            GameObject player = CreatePlayer(playerSprite, spawnPosition);
            CreateCamera(player.transform, spawnPosition);
            CreateGlobalLight();

            CreateSpawnPoint(spawnPosition);
            CreateLandmarkMarkers();

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, MountainRouteLayout.ScenePath))
            {
                Debug.LogError("Could not save " + MountainRouteLayout.ScenePath + ".");
                return;
            }

            AssetDatabase.SaveAssets();
            Debug.Log("Mountain route scene created at " + MountainRouteLayout.ScenePath + ".");
        }

        private static int TileTileSetsCount()
        {
            return TreeTileSets.Length;
        }

        private static string[] BuildFloorTileNames(int[] starts, int count)
        {
            var names = new List<string>();
            for (int i = 0; i < starts.Length; i++)
            {
                for (int offset = 0; offset < count; offset++)
                {
                    names.Add("TilesetFloor_" + (starts[i] + offset));
                }
            }

            return names.ToArray();
        }

        private static TileBase[] LoadTileAssets(string[] names)
        {
            var tiles = new TileBase[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                string path = BeachTileFolder + "/" + names[i] + ".asset";
                tiles[i] = AssetDatabase.LoadAssetAtPath<TileBase>(path);
                if (tiles[i] == null)
                {
                    Debug.LogError("Missing tile asset at " + path + ".");
                }
            }

            return tiles;
        }

        private static bool AllTilesValid(TileBase[] tiles)
        {
            for (int i = 0; i < tiles.Length; i++)
            {
                if (tiles[i] == null)
                {
                    return false;
                }
            }

            return true;
        }

        private static TileBase[] EnsureReliefTiles(string[] spriteNames)
        {
            var tiles = new TileBase[spriteNames.Length];
            for (int i = 0; i < spriteNames.Length; i++)
            {
                string assetPath = MountainRouteLayout.TileFolder + "/" + spriteNames[i] + ".asset";
                TileBase existing = AssetDatabase.LoadAssetAtPath<TileBase>(assetPath);
                if (existing != null)
                {
                    tiles[i] = existing;
                    continue;
                }

                Sprite sprite = FindSprite(ReliefTexturePath, spriteNames[i]);
                if (sprite == null)
                {
                    Debug.LogError("Sprite '" + spriteNames[i] + "' was not found in " + ReliefTexturePath + ".");
                    continue;
                }

                Tile tile = ScriptableObject.CreateInstance<Tile>();
                tile.sprite = sprite;
                tile.color = Color.white;
                tile.colliderType = Tile.ColliderType.None;
                AssetDatabase.CreateAsset(tile, assetPath);
                tiles[i] = tile;
            }

            return tiles;
        }

        private static Sprite FindSprite(string texturePath, string spriteName)
        {
            Object[] assets = AssetDatabase.LoadAllAssetsAtPath(texturePath);
            for (int i = 0; i < assets.Length; i++)
            {
                Sprite sprite = assets[i] as Sprite;
                if (sprite != null && sprite.name == spriteName)
                {
                    return sprite;
                }
            }

            return null;
        }

        private static Material LoadTemplateTileMaterial()
        {
            GameObject beachPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BeachPrefabPath);
            if (beachPrefab != null)
            {
                TilemapRenderer templateRenderer = beachPrefab.GetComponentInChildren<TilemapRenderer>(true);
                if (templateRenderer != null && templateRenderer.sharedMaterial != null)
                {
                    return templateRenderer.sharedMaterial;
                }
            }

            return AssetDatabase.GetBuiltinExtraResource<Material>("Sprites-Default.mat");
        }

        private static Tilemap CreateTilemap(
            string name,
            Transform parent,
            int sortingOrder,
            Color color,
            bool rendererEnabled,
            Material material)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Tilemap tilemap = go.AddComponent<Tilemap>();
            TilemapRenderer renderer = go.AddComponent<TilemapRenderer>();
            renderer.sortingOrder = sortingOrder;
            renderer.enabled = rendererEnabled;
            if (material != null)
            {
                renderer.sharedMaterial = material;
            }

            tilemap.color = color;
            return tilemap;
        }

        private static void PaintRoute(
            Tilemap cliffs,
            Tilemap cliffEdges,
            Tilemap ground,
            Tilemap floorAccents,
            Tilemap details,
            Tilemap collision,
            TileBase[] cliffFillTiles,
            TileBase[] cliffRimTiles,
            TileBase[] groundTiles,
            TileBase[] snowTiles,
            TileBase[] rockTiles,
            TileBase[][] treeTiles,
            TileBase blockedTile)
        {
            for (int y = 0; y < MountainRouteLayout.Height; y++)
            {
                for (int x = 0; x < MountainRouteLayout.Width; x++)
                {
                    var cell = new Vector3Int(x, y, 0);
                    if (MountainRouteLayout.IsWalkable(x, y))
                    {
                        if (MountainRouteLayout.IsSummit(x, y))
                        {
                            ground.SetTile(cell, snowTiles[(int)(Hash(x, y, 7) % (uint)snowTiles.Length)]);
                            if (IsSummitAccent(x, y))
                            {
                                floorAccents.SetTile(
                                    cell,
                                    groundTiles[(int)(Hash(x, y, 7) % (uint)groundTiles.Length)]);
                            }
                        }
                        else
                        {
                            ground.SetTile(cell, groundTiles[(int)(Hash(x, y, 7) % (uint)groundTiles.Length)]);
                        }

                        continue;
                    }

                    cliffs.SetTile(cell, cliffFillTiles[(int)(Hash(x, y, 11) % (uint)cliffFillTiles.Length)]);
                    if (MountainRouteLayout.IsBoundaryNeighbor(x, y))
                    {
                        cliffEdges.SetTile(cell, cliffRimTiles[(int)(Hash(x, y, 13) % (uint)cliffRimTiles.Length)]);
                        collision.SetTile(cell, blockedTile);
                    }
                }
            }

            PlaceCliffDecor(details, rockTiles, treeTiles);

            // Flush the batched SetTile calls and mark the tilemaps dirty so the
            // tile data and composite collision geometry are serialized.
            FlushTilemap(cliffs);
            FlushTilemap(cliffEdges);
            FlushTilemap(ground);
            FlushTilemap(floorAccents);
            FlushTilemap(details);
            FlushTilemap(collision);
        }

        private static void FlushTilemap(Tilemap tilemap)
        {
            tilemap.RefreshAllTiles();
            EditorUtility.SetDirty(tilemap);
            TilemapRenderer renderer = tilemap.GetComponent<TilemapRenderer>();
            if (renderer != null)
            {
                EditorUtility.SetDirty(renderer);
            }
        }

        private static bool IsSummitAccent(int x, int y)
        {
            bool bossDais = x >= 17 && x <= 25 && y >= 61 && y <= 65;
            bool entryPath = x >= 20 && x <= 22 && y >= 58 && y <= 60;
            bool djDais = x >= 19 && x <= 24 && y >= 66 && y <= 67;
            return bossDais || entryPath || djDais;
        }

        private static void PlaceCliffDecor(
            Tilemap details,
            TileBase[] rockTiles,
            TileBase[][] treeTiles)
        {
            var occupied = new HashSet<Vector2Int>();

            // 2x2 trees scattered on the cliff mass, keeping two cells of
            // clearance from the walkable route so canopies stay off the path.
            int[] normalTreeTypes = { 0, 0, 0, 1, 3, 3 };
            for (int ty = MountainRouteLayout.Height - 2; ty >= 0; ty--)
            {
                for (int tx = 0; tx <= MountainRouteLayout.Width - 2; tx++)
                {
                    if (Hash(tx, ty, 17) % 5u != 0u)
                    {
                        continue;
                    }

                    Vector2Int[] cells =
                    {
                        new Vector2Int(tx, ty),
                        new Vector2Int(tx + 1, ty),
                        new Vector2Int(tx, ty + 1),
                        new Vector2Int(tx + 1, ty + 1),
                    };

                    if (!CanPlaceTree(cells, occupied))
                    {
                        continue;
                    }

                    int treeType;
                    if (ty >= 56)
                    {
                        treeType = Hash(tx, ty, 3) % 2u == 0u ? 4 : 5;
                    }
                    else
                    {
                        treeType = normalTreeTypes[(int)(Hash(tx, ty, 5) % (uint)normalTreeTypes.Length)];
                    }

                    TileBase[] set = treeTiles[treeType];
                    details.SetTile(new Vector3Int(tx, ty + 1, 0), set[0]);
                    details.SetTile(new Vector3Int(tx + 1, ty + 1, 0), set[1]);
                    details.SetTile(new Vector3Int(tx, ty, 0), set[2]);
                    details.SetTile(new Vector3Int(tx + 1, ty, 0), set[3]);

                    for (int i = 0; i < cells.Length; i++)
                    {
                        occupied.Add(cells[i]);
                    }
                }
            }

            // Small grey rocks on the second ring of cliff cells.
            for (int y = 0; y < MountainRouteLayout.Height; y++)
            {
                for (int x = 0; x < MountainRouteLayout.Width; x++)
                {
                    if (MountainRouteLayout.IsWalkable(x, y))
                    {
                        continue;
                    }

                    if (MountainRouteLayout.DistanceToWalkable(x, y, 3) != 2)
                    {
                        continue;
                    }

                    var cell = new Vector2Int(x, y);
                    if (occupied.Contains(cell) || Hash(x, y, 29) % 13u != 0u)
                    {
                        continue;
                    }

                    occupied.Add(cell);
                    details.SetTile(
                        new Vector3Int(x, y, 0),
                        rockTiles[(int)(Hash(x, y, 31) % (uint)rockTiles.Length)]);
                }
            }
        }

        private static bool CanPlaceTree(Vector2Int[] cells, HashSet<Vector2Int> occupied)
        {
            for (int i = 0; i < cells.Length; i++)
            {
                Vector2Int cell = cells[i];
                if (cell.x < 0 || cell.x >= MountainRouteLayout.Width ||
                    cell.y < 0 || cell.y >= MountainRouteLayout.Height)
                {
                    return false;
                }

                if (MountainRouteLayout.IsWalkable(cell) ||
                    MountainRouteLayout.DistanceToWalkable(cell.x, cell.y, 3) < 2)
                {
                    return false;
                }

                for (int dy = -1; dy <= 1; dy++)
                {
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        if (occupied.Contains(new Vector2Int(cell.x + dx, cell.y + dy)))
                        {
                            return false;
                        }
                    }
                }
            }

            return true;
        }

        private static void ConfigureCollision(Tilemap collision)
        {
            TilemapRenderer renderer = collision.GetComponent<TilemapRenderer>();
            if (renderer != null)
            {
                renderer.enabled = false;
            }

            Rigidbody2D body = collision.gameObject.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Static;

            TilemapCollider2D tileCollider = collision.gameObject.AddComponent<TilemapCollider2D>();
            // 1 = Merge, matching the Forest collision tilemap setup.
            tileCollider.compositeOperation = (Collider2D.CompositeOperation)1;

            CompositeCollider2D composite = collision.gameObject.AddComponent<CompositeCollider2D>();
            composite.geometryType = CompositeCollider2D.GeometryType.Outlines;
            composite.GenerateGeometry();
        }

        private static GameObject CreatePlayer(Sprite sprite, Vector2 spawnPosition)
        {
            GameObject player = new GameObject("Player");
            player.tag = "Player";
            player.transform.position = new Vector3(spawnPosition.x, spawnPosition.y, 0f);

            Rigidbody2D body = player.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Dynamic;
            body.gravityScale = 0f;
            body.freezeRotation = true;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            body.sleepMode = RigidbodySleepMode2D.NeverSleep;

            CapsuleCollider2D collider = player.AddComponent<CapsuleCollider2D>();
            collider.direction = CapsuleDirection2D.Vertical;
            collider.size = new Vector2(0.5f, 0.5f);
            collider.offset = new Vector2(0f, 0.25f);

            DialogueArtLibrary.CreateVisualChild(player, sprite, 10);

            player.AddComponent<PlayerMovement>();
            player.AddComponent<PlayerMovementLock>();
            return player;
        }

        private static void CreateCamera(Transform player, Vector2 spawnPosition)
        {
            GameObject cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            cameraObject.transform.position = new Vector3(spawnPosition.x, spawnPosition.y + 1f, -10f);

            Camera camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = CameraOrthographicSize;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.07f, 0.06f, 0.11f, 1f);
            camera.nearClipPlane = 0.3f;
            camera.farClipPlane = 1000f;

            cameraObject.AddComponent<AudioListener>();
            cameraObject.AddComponent<CinemachineBrain>();

            GameObject borderObject = new GameObject("CameraBorder");
            PolygonCollider2D border = borderObject.AddComponent<PolygonCollider2D>();
            border.isTrigger = true;
            border.pathCount = 1;
            border.SetPath(0, new[]
            {
                new Vector2(0f, 0f),
                new Vector2(MountainRouteLayout.Width, 0f),
                new Vector2(MountainRouteLayout.Width, MountainRouteLayout.Height),
                new Vector2(0f, MountainRouteLayout.Height),
            });

            GameObject vcamObject = new GameObject("CinemachineCamera");
            vcamObject.transform.position = cameraObject.transform.position;

            CinemachineCamera vcam = vcamObject.AddComponent<CinemachineCamera>();
            vcam.Follow = player;

            LensSettings lens = vcam.Lens;
            lens.OrthographicSize = CameraOrthographicSize;
            lens.NearClipPlane = 0.3f;
            lens.FarClipPlane = 1000f;
            vcam.Lens = lens;

            CinemachineFollow follow = vcamObject.AddComponent<CinemachineFollow>();
            follow.FollowOffset = new Vector3(0f, 1f, -10f);

            CinemachineConfiner2D confiner = vcamObject.AddComponent<CinemachineConfiner2D>();
            confiner.BoundingShape2D = border;
            confiner.Damping = 0.94f;
            confiner.SlowingDistance = 5f;
        }

        private static void CreateGlobalLight()
        {
            GameObject lightObject = new GameObject("Global Light 2D");
            Light2D light2D = lightObject.AddComponent<Light2D>();
            light2D.lightType = Light2D.LightType.Global;
            light2D.color = Color.white;
            light2D.intensity = 1f;
        }

        private static void CreateSpawnPoint(Vector2 spawnPosition)
        {
            GameObject spawnObject = new GameObject("Spawn_" + MountainRouteLayout.SpawnId);
            spawnObject.transform.position = new Vector3(spawnPosition.x, spawnPosition.y, 0f);

            SpawnPoint spawnPoint = spawnObject.AddComponent<SpawnPoint>();
            SerializedObject serialized = new SerializedObject(spawnPoint);
            SerializedProperty property = serialized.FindProperty("spawnId");
            if (property == null)
            {
                Debug.LogError("SpawnPoint.spawnId property was not found.");
                return;
            }

            property.stringValue = MountainRouteLayout.SpawnId;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void CreateLandmarkMarkers()
        {
            GameObject landmarks = new GameObject("Landmarks");
            CreateMarker("Guardian_1", landmarks.transform, MountainRouteLayout.Guardian1Cell);
            CreateMarker("Guardian_2", landmarks.transform, MountainRouteLayout.Guardian2Cell);
            CreateMarker("Guardian_3", landmarks.transform, MountainRouteLayout.Guardian3Cell);
            CreateMarker("Summit_Arena", landmarks.transform, MountainRouteLayout.SummitArenaCell);
            CreateMarker("Summit_Boss", landmarks.transform, MountainRouteLayout.SummitBossCell);
            CreateMarker("Summit_DJ", landmarks.transform, MountainRouteLayout.SummitDjCell);
        }

        private static void CreateMarker(string name, Transform parent, Vector2Int cell)
        {
            Vector2 position = MountainRouteLayout.CellCenter(cell);
            GameObject marker = new GameObject(name);
            marker.transform.SetParent(parent, false);
            marker.transform.position = new Vector3(position.x, position.y, 0f);
        }

        private static uint Hash(int x, int y, int salt)
        {
            unchecked
            {
                uint n = (uint)((x * 73856093) ^ (y * 19349663) ^ (salt * 83492791));
                n = (n ^ (n >> 13)) * 1274126177u;
                n ^= n >> 16;
                return n & 0x7fffffffu;
            }
        }
    }
}
