using Life.Domain.World;
using UnityEngine;

namespace Life.UnityClient.World
{
    /// <summary>
    /// Exact 2:1 Isometric projection matching Unity Tilemap CellLayout.Isometric (cellSize = 1.0 x 0.5).
    /// Unity's CellToWorld(x, y) returns the bottom corner of tile (x,y), so tile CENTER is at +0.25f on Y.
    /// Aligning GridToWorld / WorldToGrid to the exact tile center fixes tap-to-move & sprite offsets.
    /// </summary>
    public static class IsometricCoordinateHelper
    {
        public const float CellWidth = 1.0f;
        public const float CellHeight = 0.5f;
        public const float TileCenterYOffset = CellHeight * 0.5f; // +0.25f

        public static Vector3 GridToWorld(GridCoord coord)
        {
            return GridToWorld(coord.X, coord.Y);
        }

        public static Vector3 GridToWorld(float gx, float gy)
        {
            float wx = (gx - gy) * (CellWidth * 0.5f);
            float wy = (gx + gy) * (CellHeight * 0.5f) + TileCenterYOffset;
            return new Vector3(wx, wy, 0f);
        }

        public static GridCoord WorldToGrid(Vector3 worldPos)
        {
            float halfW = CellWidth * 0.5f;
            float halfH = CellHeight * 0.5f;
            float adjY = worldPos.y - TileCenterYOffset;
            float gx = (worldPos.x / halfW + adjY / halfH) * 0.5f;
            float gy = (adjY / halfH - worldPos.x / halfW) * 0.5f;
            return new GridCoord(Mathf.RoundToInt(gx), Mathf.RoundToInt(gy));
        }

        public static int ComputeSortingOrder(Vector3 worldPos, int offset)
        {
            return Mathf.RoundToInt(-worldPos.y * 100f) + offset;
        }
    }
}
