using Life.Domain.World;
using UnityEngine;

namespace Life.UnityClient.World
{
    /// <summary>
    /// Exact 2:1 Isometric projection matching 64x32 px tiles at PPU = 64 (cellSize = 1.0 x 0.5).
    /// </summary>
    public static class IsometricCoordinateHelper
    {
        public const float CellWidth = 1.0f;
        public const float CellHeight = 0.5f;

        public static Vector3 GridToWorld(GridCoord coord)
        {
            return GridToWorld(coord.X, coord.Y);
        }

        public static Vector3 GridToWorld(float gx, float gy)
        {
            float wx = (gx - gy) * (CellWidth * 0.5f);
            float wy = (gx + gy) * (CellHeight * 0.5f);
            return new Vector3(wx, wy, 0f);
        }

        public static GridCoord WorldToGrid(Vector3 worldPos)
        {
            float halfW = CellWidth * 0.5f;
            float halfH = CellHeight * 0.5f;
            float gx = (worldPos.x / halfW + worldPos.y / halfH) * 0.5f;
            float gy = (worldPos.y / halfH - worldPos.x / halfW) * 0.5f;
            return new GridCoord(Mathf.RoundToInt(gx), Mathf.RoundToInt(gy));
        }

        public static int ComputeSortingOrder(Vector3 worldPos, int offset)
        {
            return Mathf.RoundToInt(-worldPos.y * 100f) + offset;
        }
    }
}
