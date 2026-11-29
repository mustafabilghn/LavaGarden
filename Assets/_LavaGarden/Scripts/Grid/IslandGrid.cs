using System;
using System.Collections.Generic;
using UnityEngine;

namespace LavaGarden.World
{
    /// <summary>Lookup and queries for the island tiles. The grid lies on the XZ plane starting at this transform.</summary>
    public sealed class IslandGrid : MonoBehaviour
    {
        [SerializeField, Min(1)] private int width = 1;
        [SerializeField, Min(1)] private int height = 1;
        [SerializeField, Min(0.1f)] private float tileSize = 1f;
        [Tooltip("Row-major; empty entries are open sea.")]
        [SerializeField] private Tile[] tiles = new Tile[0];

        private Func<Vector2Int, bool> walkableQuery;

        public int Width => width;
        public int Height => height;
        public float TileSize => tileSize;

        public void Configure(int newWidth, int newHeight, float newTileSize, Tile[] newTiles)
        {
            width = newWidth;
            height = newHeight;
            tileSize = newTileSize;
            tiles = newTiles;
        }

        public Tile GetTile(Vector2Int cell)
        {
            if (cell.x < 0 || cell.y < 0 || cell.x >= width || cell.y >= height) return null;
            return tiles[cell.y * width + cell.x];
        }

        public bool IsWalkable(Vector2Int cell)
        {
            Tile tile = GetTile(cell);
            return tile != null && tile.IsWalkable;
        }

        public Vector2Int WorldToCell(Vector3 world)
        {
            Vector3 local = world - transform.position;
            return new Vector2Int(GridCollision.ToIndex(local.x, tileSize), GridCollision.ToIndex(local.z, tileSize));
        }

        public Vector3 CellToWorld(Vector2Int cell)
        {
            return transform.position + new Vector3(cell.x * tileSize, 0f, cell.y * tileSize);
        }

        /// <summary>Flat distance from a point to the nearest edge of a tile square (0 when inside).</summary>
        public float DistanceToCell(Vector3 world, Vector2Int cell)
        {
            Vector3 centre = CellToWorld(cell);
            float half = tileSize * 0.5f;
            float dx = Mathf.Max(0f, Mathf.Abs(world.x - centre.x) - half);
            float dz = Mathf.Max(0f, Mathf.Abs(world.z - centre.z) - half);
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        public bool IsAreaWalkable(Vector3 world, float halfExtent)
        {
            return GridCollision.IsAreaWalkable(ToLocal(world), halfExtent, tileSize, WalkableQuery);
        }

        /// <summary>Applies a movement to a walker and returns where it ends up (height is preserved).</summary>
        public Vector3 Move(Vector3 world, Vector3 delta, float halfExtent)
        {
            Vector2 result = GridCollision.Move(ToLocal(world), new Vector2(delta.x, delta.z), halfExtent, tileSize,
                WalkableQuery);
            return new Vector3(result.x + transform.position.x, world.y, result.y + transform.position.z);
        }

        public IEnumerable<Tile> AllTiles()
        {
            foreach (Tile tile in tiles)
            {
                if (tile != null) yield return tile;
            }
        }

        public int CountTiles(TileType type)
        {
            int count = 0;
            foreach (Tile tile in tiles)
            {
                if (tile != null && tile.Type == type) count++;
            }

            return count;
        }

        private Func<Vector2Int, bool> WalkableQuery => walkableQuery ?? (walkableQuery = IsWalkable);

        private Vector2 ToLocal(Vector3 world)
        {
            return new Vector2(world.x - transform.position.x, world.z - transform.position.z);
        }
    }
}
