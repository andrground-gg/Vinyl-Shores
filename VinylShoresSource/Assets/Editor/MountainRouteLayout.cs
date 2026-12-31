using System.Collections.Generic;
using UnityEngine;

namespace VinylShores.EditorTools
{
    /// <summary>
    /// Pure grid description of the Mountain blockout route, shared by the
    /// scene builder and the setup checks. Cell coordinates use the usual
    /// tilemap convention: x grows to the right and y grows uphill (up).
    /// </summary>
    public static class MountainRouteLayout
    {
        public const int Width = 44;
        public const int Height = 72;

        public const string ScenePath = "Assets/Scenes/Mountain_Level/Mountain.unity";
        public const string TileFolder = "Assets/Tiles/Mountain";
        public const string SpawnId = "FromForest";

        // Walkable regions. They overlap so the route is a single connected
        // corridor from the entrance, through the three guardian clearings,
        // to the summit arena.
        public static readonly RectInt Entrance = new RectInt(17, 2, 10, 7);
        public static readonly RectInt EntranceCorridor = new RectInt(20, 8, 5, 7);
        public static readonly RectInt Guardian1Clearing = new RectInt(8, 13, 16, 9);
        public static readonly RectInt EastCorridor = new RectInt(23, 15, 14, 5);
        public static readonly RectInt RightCorridor = new RectInt(32, 15, 5, 17);
        public static readonly RectInt Guardian2Clearing = new RectInt(23, 27, 15, 10);
        public static readonly RectInt WestCorridor = new RectInt(4, 29, 20, 5);
        public static readonly RectInt LeftCorridor = new RectInt(4, 29, 5, 18);
        public static readonly RectInt Guardian3Clearing = new RectInt(4, 43, 17, 10);
        public static readonly RectInt FinalCorridor = new RectInt(18, 45, 5, 15);
        public static readonly RectInt SummitArena = new RectInt(11, 58, 21, 11);

        public static readonly RectInt[] WalkableRects =
        {
            Entrance,
            EntranceCorridor,
            Guardian1Clearing,
            EastCorridor,
            RightCorridor,
            Guardian2Clearing,
            WestCorridor,
            LeftCorridor,
            Guardian3Clearing,
            FinalCorridor,
            SummitArena,
        };

        // Named gameplay points. Every point sits in the centre of a walkable
        // cell so later tasks can place NPCs or triggers without touching the
        // route geometry.
        public static readonly Vector2Int SpawnCell = new Vector2Int(21, 4);
        public static readonly Vector2Int GuideCell = new Vector2Int(23, 4);
        public static readonly Vector2Int Guardian1Cell = new Vector2Int(15, 17);
        public static readonly Vector2Int Guardian2Cell = new Vector2Int(29, 31);
        public static readonly Vector2Int Guardian3Cell = new Vector2Int(12, 47);
        public static readonly Vector2Int SummitArenaCell = new Vector2Int(21, 63);
        public static readonly Vector2Int SummitBossCell = new Vector2Int(21, 64);
        public static readonly Vector2Int SummitDjCell = new Vector2Int(21, 66);

        public static bool IsWalkable(int x, int y)
        {
            if (x < 0 || x >= Width || y < 0 || y >= Height)
            {
                return false;
            }

            for (int i = 0; i < WalkableRects.Length; i++)
            {
                RectInt rect = WalkableRects[i];
                if (x >= rect.xMin && x < rect.xMax && y >= rect.yMin && y < rect.yMax)
                {
                    return true;
                }
            }

            return false;
        }

        public static bool IsWalkable(Vector2Int cell)
        {
            return IsWalkable(cell.x, cell.y);
        }

        public static bool IsSummit(int x, int y)
        {
            return SummitArena.Contains(new Vector2Int(x, y));
        }

        public static bool IsBoundaryNeighbor(int x, int y)
        {
            if (IsWalkable(x, y))
            {
                return false;
            }

            for (int dy = -1; dy <= 1; dy++)
            {
                for (int dx = -1; dx <= 1; dx++)
                {
                    if (dx == 0 && dy == 0)
                    {
                        continue;
                    }

                    if (IsWalkable(x + dx, y + dy))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        /// <summary>
        /// Chebyshev distance from a cell to the nearest walkable cell, capped
        /// at <paramref name="maxDistance"/> + 1.
        /// </summary>
        public static int DistanceToWalkable(int x, int y, int maxDistance = 3)
        {
            int best = maxDistance + 1;
            for (int dy = -maxDistance; dy <= maxDistance; dy++)
            {
                for (int dx = -maxDistance; dx <= maxDistance; dx++)
                {
                    if (IsWalkable(x + dx, y + dy))
                    {
                        int distance = Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy));
                        if (distance < best)
                        {
                            best = distance;
                        }
                    }
                }
            }

            return best;
        }

        public static Vector2 CellCenter(int x, int y)
        {
            return new Vector2(x + 0.5f, y + 0.5f);
        }

        public static Vector2 CellCenter(Vector2Int cell)
        {
            return CellCenter(cell.x, cell.y);
        }

        public static int WalkableCellCount()
        {
            int count = 0;
            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    if (IsWalkable(x, y))
                    {
                        count++;
                    }
                }
            }

            return count;
        }

        public static bool[,] ReachableFrom(Vector2Int start)
        {
            bool[,] visited = new bool[Width, Height];
            if (!IsWalkable(start))
            {
                return visited;
            }

            var queue = new Queue<Vector2Int>();
            visited[start.x, start.y] = true;
            queue.Enqueue(start);

            Vector2Int[] directions =
            {
                new Vector2Int(1, 0),
                new Vector2Int(-1, 0),
                new Vector2Int(0, 1),
                new Vector2Int(0, -1),
            };

            while (queue.Count > 0)
            {
                Vector2Int current = queue.Dequeue();
                for (int i = 0; i < directions.Length; i++)
                {
                    Vector2Int next = current + directions[i];
                    if (!IsWalkable(next) || visited[next.x, next.y])
                    {
                        continue;
                    }

                    visited[next.x, next.y] = true;
                    queue.Enqueue(next);
                }
            }

            return visited;
        }

        public static int ReachableCellCount(bool[,] reachable)
        {
            int count = 0;
            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    if (reachable[x, y])
                    {
                        count++;
                    }
                }
            }

            return count;
        }
    }
}
