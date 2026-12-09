using System.Collections.Generic;
using UnityEngine;

namespace TodayIQuit.AI
{
    /// <summary>
    /// 2D 網格 A* 尋路器：在場景啟動時掃描障礙物碰撞體，為主管 AI 計算繞過牆壁與家具的可行路徑。
    /// </summary>
    public class GridPathfinder2D
    {
        private readonly Vector2 _gridOrigin;
        private readonly float _cellSize;
        private readonly int _width;
        private readonly int _height;
        private readonly bool[,] _walkable;

        private static readonly Vector2Int[] Directions =
        {
            new Vector2Int(1, 0),
            new Vector2Int(-1, 0),
            new Vector2Int(0, 1),
            new Vector2Int(0, -1),
            new Vector2Int(1, 1),
            new Vector2Int(1, -1),
            new Vector2Int(-1, 1),
            new Vector2Int(-1, -1)
        };

        /// <summary>
        /// 建立並烘焙 2D 可行走網格。
        /// </summary>
        public GridPathfinder2D(Vector2 minBounds, Vector2 maxBounds, float cellSize, float agentRadius, Transform selfTransform)
        {
            _gridOrigin = minBounds;
            _cellSize = cellSize;
            _width = Mathf.CeilToInt((maxBounds.x - minBounds.x) / cellSize);
            _height = Mathf.CeilToInt((maxBounds.y - minBounds.y) / cellSize);
            _walkable = new bool[_width, _height];

            BakeGrid(agentRadius, selfTransform);
        }

        private void BakeGrid(float agentRadius, Transform selfTransform)
        {
            for (int x = 0; x < _width; x++)
            {
                for (int y = 0; y < _height; y++)
                {
                    Vector2 worldPos = GridToWorld(new Vector2Int(x, y));
                    Collider2D[] hits = Physics2D.OverlapCircleAll(worldPos, agentRadius);
                    bool blocked = false;

                    for (int i = 0; i < hits.Length; i++)
                    {
                        Collider2D col = hits[i];
                        if (col == null || col.isTrigger) continue;
                        if (col.transform == selfTransform || col.CompareTag("Player")) continue;

                        blocked = true;
                        break;
                    }

                    _walkable[x, y] = !blocked;
                }
            }
        }

        /// <summary>
        /// 計算起點至終點的可行 A* 路徑；若無可行路徑則回傳 false。
        /// </summary>
        public bool TryFindPath(Vector2 startWorld, Vector2 endWorld, List<Vector2> outPath)
        {
            outPath.Clear();

            Vector2Int start = FindNearestWalkableCell(WorldToGrid(startWorld));
            Vector2Int goal = FindNearestWalkableCell(WorldToGrid(endWorld));

            if (!IsValidCell(start) || !IsValidCell(goal)) return false;

            if (start == goal)
            {
                outPath.Add(endWorld);
                return true;
            }

            List<Vector2Int> openList = new List<Vector2Int> { start };
            HashSet<Vector2Int> closedSet = new HashSet<Vector2Int>();
            Dictionary<Vector2Int, Vector2Int> cameFrom = new Dictionary<Vector2Int, Vector2Int>();
            Dictionary<Vector2Int, float> gScore = new Dictionary<Vector2Int, float> { [start] = 0f };
            Dictionary<Vector2Int, float> fScore = new Dictionary<Vector2Int, float> { [start] = Heuristic(start, goal) };

            while (openList.Count > 0)
            {
                Vector2Int current = GetLowestFScore(openList, fScore);
                if (current == goal)
                {
                    ReconstructPath(cameFrom, current, outPath);
                    return true;
                }

                openList.Remove(current);
                closedSet.Add(current);

                for (int i = 0; i < Directions.Length; i++)
                {
                    Vector2Int dir = Directions[i];
                    Vector2Int neighbor = current + dir;

                    if (!IsWalkable(neighbor) || closedSet.Contains(neighbor)) continue;

                    // 斜向移動時檢查相鄰兩側正交格，避免切牆角卡住
                    if (dir.x != 0 && dir.y != 0)
                    {
                        if (!IsWalkable(new Vector2Int(current.x + dir.x, current.y)) ||
                            !IsWalkable(new Vector2Int(current.x, current.y + dir.y)))
                        {
                            continue;
                        }
                    }

                    float stepCost = (dir.x != 0 && dir.y != 0) ? 1.414f : 1f;
                    float tentativeG = gScore[current] + stepCost;

                    if (!gScore.TryGetValue(neighbor, out float oldG) || tentativeG < oldG)
                    {
                        cameFrom[neighbor] = current;
                        gScore[neighbor] = tentativeG;
                        fScore[neighbor] = tentativeG + Heuristic(neighbor, goal);

                        if (!openList.Contains(neighbor))
                        {
                            openList.Add(neighbor);
                        }
                    }
                }
            }

            return false;
        }

        private Vector2Int WorldToGrid(Vector2 worldPos)
        {
            int x = Mathf.Clamp(Mathf.FloorToInt((worldPos.x - _gridOrigin.x) / _cellSize), 0, _width - 1);
            int y = Mathf.Clamp(Mathf.FloorToInt((worldPos.y - _gridOrigin.y) / _cellSize), 0, _height - 1);
            return new Vector2Int(x, y);
        }

        private Vector2 GridToWorld(Vector2Int cell)
        {
            return new Vector2(
                _gridOrigin.x + (cell.x + 0.5f) * _cellSize,
                _gridOrigin.y + (cell.y + 0.5f) * _cellSize
            );
        }

        private bool IsValidCell(Vector2Int c) => c.x >= 0 && c.x < _width && c.y >= 0 && c.y < _height;

        private bool IsWalkable(Vector2Int c) => IsValidCell(c) && _walkable[c.x, c.y];

        private Vector2Int FindNearestWalkableCell(Vector2Int origin)
        {
            if (IsWalkable(origin)) return origin;

            for (int radius = 1; radius <= 4; radius++)
            {
                for (int dx = -radius; dx <= radius; dx++)
                {
                    for (int dy = -radius; dy <= radius; dy++)
                    {
                        Vector2Int candidate = new Vector2Int(origin.x + dx, origin.y + dy);
                        if (IsWalkable(candidate)) return candidate;
                    }
                }
            }

            return origin;
        }

        private static float Heuristic(Vector2Int a, Vector2Int b)
        {
            return Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y);
        }

        private static Vector2Int GetLowestFScore(List<Vector2Int> openList, Dictionary<Vector2Int, float> fScore)
        {
            Vector2Int best = openList[0];
            float bestVal = fScore.TryGetValue(best, out float v) ? v : float.MaxValue;

            for (int i = 1; i < openList.Count; i++)
            {
                Vector2Int candidate = openList[i];
                float val = fScore.TryGetValue(candidate, out float cv) ? cv : float.MaxValue;
                if (val < bestVal)
                {
                    best = candidate;
                    bestVal = val;
                }
            }

            return best;
        }

        private void ReconstructPath(Dictionary<Vector2Int, Vector2Int> cameFrom, Vector2Int current, List<Vector2> outPath)
        {
            List<Vector2> reversed = new List<Vector2> { GridToWorld(current) };
            while (cameFrom.TryGetValue(current, out Vector2Int prev))
            {
                current = prev;
                reversed.Add(GridToWorld(current));
            }

            for (int i = reversed.Count - 2; i >= 0; i--)
            {
                outPath.Add(reversed[i]);
            }
        }
    }
}
