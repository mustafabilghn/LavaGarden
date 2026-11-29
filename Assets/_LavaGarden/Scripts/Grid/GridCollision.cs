using System;
using UnityEngine;

namespace LavaGarden.World
{
    /// <summary>
    /// Moves a square footprint across a tile grid without physics. Each axis is resolved on its own,
    /// so the mover slides along lava and island edges. Cell (x, y) is centred at (x, y) * tileSize.
    /// </summary>
    public static class GridCollision
    {
        private const float Skin = 0.001f;

        public static int ToIndex(float coordinate, float tileSize)
        {
            return Mathf.FloorToInt(coordinate / tileSize + 0.5f);
        }

        public static bool IsAreaWalkable(Vector2 centre, float halfExtent, float tileSize, Func<Vector2Int, bool> walkable)
        {
            int minX = ToIndex(centre.x - halfExtent, tileSize);
            int maxX = ToIndex(centre.x + halfExtent, tileSize);
            int minY = ToIndex(centre.y - halfExtent, tileSize);
            int maxY = ToIndex(centre.y + halfExtent, tileSize);

            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    if (!walkable(new Vector2Int(x, y))) return false;
                }
            }

            return true;
        }

        /// <param name="position">Footprint centre in grid-local XZ.</param>
        public static Vector2 Move(Vector2 position, Vector2 delta, float halfExtent, float tileSize,
            Func<Vector2Int, bool> walkable)
        {
            // Sub-steps keep a long frame from jumping over a blocked tile.
            float longest = Mathf.Max(Mathf.Abs(delta.x), Mathf.Abs(delta.y));
            int steps = Mathf.Max(1, Mathf.CeilToInt(longest / Mathf.Max(0.01f, halfExtent * 0.5f)));
            Vector2 step = delta / steps;

            for (int i = 0; i < steps; i++)
            {
                position = MoveAxis(position, step.x, 0, halfExtent, tileSize, walkable);
                position = MoveAxis(position, step.y, 1, halfExtent, tileSize, walkable);
            }

            return position;
        }

        private static Vector2 MoveAxis(Vector2 position, float amount, int axis, float halfExtent, float tileSize,
            Func<Vector2Int, bool> walkable)
        {
            if (Mathf.Approximately(amount, 0f)) return position;

            Vector2 candidate = position;
            candidate[axis] += amount;
            if (IsAreaWalkable(candidate, halfExtent, tileSize, walkable)) return candidate;

            // Blocked: close the remaining gap up to the edge of the blocking tile.
            float direction = Mathf.Sign(amount);
            int blockingIndex = ToIndex(candidate[axis] + direction * halfExtent, tileSize);
            float edge = (blockingIndex - direction * 0.5f) * tileSize;
            float snapped = edge - direction * (halfExtent + Skin);

            if ((snapped - position[axis]) * direction <= 0f) return position;

            Vector2 flush = position;
            flush[axis] = snapped;
            return IsAreaWalkable(flush, halfExtent, tileSize, walkable) ? flush : position;
        }
    }
}
