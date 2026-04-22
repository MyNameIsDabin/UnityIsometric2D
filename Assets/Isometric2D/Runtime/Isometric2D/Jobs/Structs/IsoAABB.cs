using System.Runtime.CompilerServices;
using UnityEngine;

namespace Isometric2D.Jobs.Structs
{
    public struct IsoAABB
    {
        public float minX;
        public float minY;
        public float maxX;
        public float maxY;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static IsoAABB FromCorners4(in Vector2Corners4 c)
        {
            var minX = c.v0.x; var maxX = c.v0.x;
            var minY = c.v0.y; var maxY = c.v0.y;

            if (c.v1.x < minX) minX = c.v1.x; else if (c.v1.x > maxX) maxX = c.v1.x;
            if (c.v1.y < minY) minY = c.v1.y; else if (c.v1.y > maxY) maxY = c.v1.y;
            if (c.v2.x < minX) minX = c.v2.x; else if (c.v2.x > maxX) maxX = c.v2.x;
            if (c.v2.y < minY) minY = c.v2.y; else if (c.v2.y > maxY) maxY = c.v2.y;
            if (c.v3.x < minX) minX = c.v3.x; else if (c.v3.x > maxX) maxX = c.v3.x;
            if (c.v3.y < minY) minY = c.v3.y; else if (c.v3.y > maxY) maxY = c.v3.y;

            return new IsoAABB { minX = minX, minY = minY, maxX = maxX, maxY = maxY };
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static IsoAABB FromCorners6(in Vector2Corners6 c)
        {
            var minX = c.v0.x; var maxX = c.v0.x;
            var minY = c.v0.y; var maxY = c.v0.y;

            if (c.v1.x < minX) minX = c.v1.x; else if (c.v1.x > maxX) maxX = c.v1.x;
            if (c.v1.y < minY) minY = c.v1.y; else if (c.v1.y > maxY) maxY = c.v1.y;
            if (c.v2.x < minX) minX = c.v2.x; else if (c.v2.x > maxX) maxX = c.v2.x;
            if (c.v2.y < minY) minY = c.v2.y; else if (c.v2.y > maxY) maxY = c.v2.y;
            if (c.v3.x < minX) minX = c.v3.x; else if (c.v3.x > maxX) maxX = c.v3.x;
            if (c.v3.y < minY) minY = c.v3.y; else if (c.v3.y > maxY) maxY = c.v3.y;
            if (c.v4.x < minX) minX = c.v4.x; else if (c.v4.x > maxX) maxX = c.v4.x;
            if (c.v4.y < minY) minY = c.v4.y; else if (c.v4.y > maxY) maxY = c.v4.y;
            if (c.v5.x < minX) minX = c.v5.x; else if (c.v5.x > maxX) maxX = c.v5.x;
            if (c.v5.y < minY) minY = c.v5.y; else if (c.v5.y > maxY) maxY = c.v5.y;

            return new IsoAABB { minX = minX, minY = minY, maxX = maxX, maxY = maxY };
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Overlaps(in IsoAABB other)
        {
            return !(maxX < other.minX || minX > other.maxX || maxY < other.minY || minY > other.maxY);
        }
    }
}
