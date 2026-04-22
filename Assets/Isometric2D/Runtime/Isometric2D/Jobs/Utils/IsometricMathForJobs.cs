using System.Runtime.CompilerServices;
using Isometric2D.Jobs.Structs;
using Unity.Burst;
using UnityEngine;

namespace Isometric2D
{
    [BurstCompile]
    public static class IsometricMathForJobs
    {
        private const float Epsilon = 1e-6f;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool IsInFrontOf(in Vector2Corners4 obj1, in Vector2Corners4 obj2)
        {
            var obj1ToObj2 = obj1.v0.y - obj2.v2.y;
            var obj2ToObj1 = obj2.v0.y - obj1.v2.y;

            var range = obj1ToObj2 > obj2ToObj1 ? obj1ToObj2 : obj2ToObj1;
            var negRange = -range;

            if (obj1.v3.x > obj2.v3.x && obj1.v1.x < obj2.v1.x)
            {
                var leftCornerX = obj1.v3.x;
                var leftCornerY = obj1.v3.y;
                var bottomCornerX = obj1.v2.x;
                var bottomCornerY = obj1.v2.y;
                var rightCornerX = obj1.v1.x;
                var rightCornerY = obj1.v1.y;

                var rightToTopX = obj2.v0.x - obj2.v1.x;
                var rightToTopY = obj2.v0.y - obj2.v1.y;
                var leftToTopX = obj2.v0.x - obj2.v3.x;
                var leftToTopY = obj2.v0.y - obj2.v3.y;

                if (LineSegmentsIntersect(leftCornerX, leftCornerY, leftCornerX, leftCornerY + negRange,
                        obj2.v1.x, obj2.v1.y, obj2.v1.x + rightToTopX, obj2.v1.y + rightToTopY)
                    || LineSegmentsIntersect(leftCornerX, leftCornerY, leftCornerX, leftCornerY + negRange,
                        obj2.v3.x, obj2.v3.y, obj2.v3.x + leftToTopX, obj2.v3.y + leftToTopY))
                    return false;

                if (LineSegmentsIntersect(bottomCornerX, bottomCornerY, bottomCornerX, bottomCornerY + negRange,
                        obj2.v1.x, obj2.v1.y, obj2.v1.x + rightToTopX, obj2.v1.y + rightToTopY)
                    || LineSegmentsIntersect(bottomCornerX, bottomCornerY, bottomCornerX, bottomCornerY + negRange,
                        obj2.v3.x, obj2.v3.y, obj2.v3.x + leftToTopX, obj2.v3.y + leftToTopY))
                    return false;

                if (LineSegmentsIntersect(rightCornerX, rightCornerY, rightCornerX, rightCornerY + negRange,
                        obj2.v1.x, obj2.v1.y, obj2.v1.x + rightToTopX, obj2.v1.y + rightToTopY)
                    || LineSegmentsIntersect(rightCornerX, rightCornerY, rightCornerX, rightCornerY + negRange,
                        obj2.v3.x, obj2.v3.y, obj2.v3.x + leftToTopX, obj2.v3.y + leftToTopY))
                    return false;
            }
            else
            {
                Vector2Corners4 rightFaceCorners;
                rightFaceCorners.v0 = obj1.v2;
                rightFaceCorners.v1 = obj1.v1;
                rightFaceCorners.v2.x = obj1.v1.x; rightFaceCorners.v2.y = obj1.v1.y + negRange;
                rightFaceCorners.v3.x = obj1.v2.x; rightFaceCorners.v3.y = obj1.v2.y + negRange;

                if (IsPointInPolygon4(obj2.v3, in rightFaceCorners)
                    || IsPointInPolygon4(obj2.v1, in rightFaceCorners)
                    || IsPointInPolygon4(obj2.v0, in rightFaceCorners)
                    || IsPointInPolygon4(obj2.v2, in rightFaceCorners))
                    return false;

                Vector2Corners4 leftFaceCorners;
                leftFaceCorners.v0 = obj1.v3;
                leftFaceCorners.v1 = obj1.v2;
                leftFaceCorners.v2.x = obj1.v2.x; leftFaceCorners.v2.y = obj1.v2.y + negRange;
                leftFaceCorners.v3.x = obj1.v3.x; leftFaceCorners.v3.y = obj1.v3.y + negRange;

                if (IsPointInPolygon4(obj2.v3, in leftFaceCorners)
                    || IsPointInPolygon4(obj2.v1, in leftFaceCorners)
                    || IsPointInPolygon4(obj2.v2, in leftFaceCorners)
                    || IsPointInPolygon4(obj2.v0, in leftFaceCorners))
                    return false;
            }

            return true;
        }

        // Backwards compatible overload
        public static bool IsInFrontOf(Vector2Corners4 obj1, Vector2Corners4 obj2) => IsInFrontOf(in obj1, in obj2);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool IsPolygonsOverlap(in Vector2Corners4 polygon1, in Vector2Corners4 polygon2)
        {
            if (!IsAABBOverlap4(in polygon1, in polygon2))
                return false;

            for (var i = 0; i < Vector2Corners4.Length; i++)
            {
                var p1 = GetCorner4(in polygon1, i);
                var p2 = GetCorner4(in polygon1, (i + 1) & 3);

                for (var j = 0; j < Vector2Corners4.Length; j++)
                {
                    var q1 = GetCorner4(in polygon2, j);
                    var q2 = GetCorner4(in polygon2, (j + 1) & 3);

                    if (LineSegmentsIntersect(p1.x, p1.y, p2.x, p2.y, q1.x, q1.y, q2.x, q2.y))
                        return true;
                }
            }

            return IsPointInPolygon4(polygon1.v0, in polygon2) || IsPointInPolygon4(polygon2.v0, in polygon1);
        }

        public static bool IsPolygonsOverlap(Vector2Corners4 polygon1, Vector2Corners4 polygon2) =>
            IsPolygonsOverlap(in polygon1, in polygon2);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool IsPolygonsOverlap(in Vector2Corners6 polygon1, in Vector2Corners6 polygon2)
        {
            if (!IsAABBOverlap6(in polygon1, in polygon2))
                return false;

            for (var i = 0; i < Vector2Corners6.Length; i++)
            {
                var p1 = GetCorner6(in polygon1, i);
                var ni = i + 1; if (ni == Vector2Corners6.Length) ni = 0;
                var p2 = GetCorner6(in polygon1, ni);

                for (var j = 0; j < Vector2Corners6.Length; j++)
                {
                    var q1 = GetCorner6(in polygon2, j);
                    var nj = j + 1; if (nj == Vector2Corners6.Length) nj = 0;
                    var q2 = GetCorner6(in polygon2, nj);

                    if (LineSegmentsIntersect(p1.x, p1.y, p2.x, p2.y, q1.x, q1.y, q2.x, q2.y))
                        return true;
                }
            }

            return IsPointInPolygon6(polygon1.v0, in polygon2) || IsPointInPolygon6(polygon2.v0, in polygon1);
        }

        public static bool IsPolygonsOverlap(Vector2Corners6 polygon1, Vector2Corners6 polygon2) =>
            IsPolygonsOverlap(in polygon1, in polygon2);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool AABBOverlap(in IsoAABB a, in IsoAABB b)
        {
            return !(a.maxX < b.minX || a.minX > b.maxX || a.maxY < b.minY || a.minY > b.maxY);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static Vector2 GetCorner4(in Vector2Corners4 c, int i)
        {
            switch (i)
            {
                case 0: return c.v0;
                case 1: return c.v1;
                case 2: return c.v2;
                default: return c.v3;
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static Vector2 GetCorner6(in Vector2Corners6 c, int i)
        {
            switch (i)
            {
                case 0: return c.v0;
                case 1: return c.v1;
                case 2: return c.v2;
                case 3: return c.v3;
                case 4: return c.v4;
                default: return c.v5;
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static bool IsAABBOverlap4(in Vector2Corners4 polygon1, in Vector2Corners4 polygon2)
        {
            float minX1 = polygon1.v0.x, maxX1 = polygon1.v0.x, minY1 = polygon1.v0.y, maxY1 = polygon1.v0.y;
            if (polygon1.v1.x < minX1) minX1 = polygon1.v1.x; else if (polygon1.v1.x > maxX1) maxX1 = polygon1.v1.x;
            if (polygon1.v1.y < minY1) minY1 = polygon1.v1.y; else if (polygon1.v1.y > maxY1) maxY1 = polygon1.v1.y;
            if (polygon1.v2.x < minX1) minX1 = polygon1.v2.x; else if (polygon1.v2.x > maxX1) maxX1 = polygon1.v2.x;
            if (polygon1.v2.y < minY1) minY1 = polygon1.v2.y; else if (polygon1.v2.y > maxY1) maxY1 = polygon1.v2.y;
            if (polygon1.v3.x < minX1) minX1 = polygon1.v3.x; else if (polygon1.v3.x > maxX1) maxX1 = polygon1.v3.x;
            if (polygon1.v3.y < minY1) minY1 = polygon1.v3.y; else if (polygon1.v3.y > maxY1) maxY1 = polygon1.v3.y;

            float minX2 = polygon2.v0.x, maxX2 = polygon2.v0.x, minY2 = polygon2.v0.y, maxY2 = polygon2.v0.y;
            if (polygon2.v1.x < minX2) minX2 = polygon2.v1.x; else if (polygon2.v1.x > maxX2) maxX2 = polygon2.v1.x;
            if (polygon2.v1.y < minY2) minY2 = polygon2.v1.y; else if (polygon2.v1.y > maxY2) maxY2 = polygon2.v1.y;
            if (polygon2.v2.x < minX2) minX2 = polygon2.v2.x; else if (polygon2.v2.x > maxX2) maxX2 = polygon2.v2.x;
            if (polygon2.v2.y < minY2) minY2 = polygon2.v2.y; else if (polygon2.v2.y > maxY2) maxY2 = polygon2.v2.y;
            if (polygon2.v3.x < minX2) minX2 = polygon2.v3.x; else if (polygon2.v3.x > maxX2) maxX2 = polygon2.v3.x;
            if (polygon2.v3.y < minY2) minY2 = polygon2.v3.y; else if (polygon2.v3.y > maxY2) maxY2 = polygon2.v3.y;

            return !(maxX1 < minX2 || minX1 > maxX2 || maxY1 < minY2 || minY1 > maxY2);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static bool IsAABBOverlap6(in Vector2Corners6 polygon1, in Vector2Corners6 polygon2)
        {
            float minX1 = polygon1.v0.x, maxX1 = polygon1.v0.x, minY1 = polygon1.v0.y, maxY1 = polygon1.v0.y;
            if (polygon1.v1.x < minX1) minX1 = polygon1.v1.x; else if (polygon1.v1.x > maxX1) maxX1 = polygon1.v1.x;
            if (polygon1.v1.y < minY1) minY1 = polygon1.v1.y; else if (polygon1.v1.y > maxY1) maxY1 = polygon1.v1.y;
            if (polygon1.v2.x < minX1) minX1 = polygon1.v2.x; else if (polygon1.v2.x > maxX1) maxX1 = polygon1.v2.x;
            if (polygon1.v2.y < minY1) minY1 = polygon1.v2.y; else if (polygon1.v2.y > maxY1) maxY1 = polygon1.v2.y;
            if (polygon1.v3.x < minX1) minX1 = polygon1.v3.x; else if (polygon1.v3.x > maxX1) maxX1 = polygon1.v3.x;
            if (polygon1.v3.y < minY1) minY1 = polygon1.v3.y; else if (polygon1.v3.y > maxY1) maxY1 = polygon1.v3.y;
            if (polygon1.v4.x < minX1) minX1 = polygon1.v4.x; else if (polygon1.v4.x > maxX1) maxX1 = polygon1.v4.x;
            if (polygon1.v4.y < minY1) minY1 = polygon1.v4.y; else if (polygon1.v4.y > maxY1) maxY1 = polygon1.v4.y;
            if (polygon1.v5.x < minX1) minX1 = polygon1.v5.x; else if (polygon1.v5.x > maxX1) maxX1 = polygon1.v5.x;
            if (polygon1.v5.y < minY1) minY1 = polygon1.v5.y; else if (polygon1.v5.y > maxY1) maxY1 = polygon1.v5.y;

            float minX2 = polygon2.v0.x, maxX2 = polygon2.v0.x, minY2 = polygon2.v0.y, maxY2 = polygon2.v0.y;
            if (polygon2.v1.x < minX2) minX2 = polygon2.v1.x; else if (polygon2.v1.x > maxX2) maxX2 = polygon2.v1.x;
            if (polygon2.v1.y < minY2) minY2 = polygon2.v1.y; else if (polygon2.v1.y > maxY2) maxY2 = polygon2.v1.y;
            if (polygon2.v2.x < minX2) minX2 = polygon2.v2.x; else if (polygon2.v2.x > maxX2) maxX2 = polygon2.v2.x;
            if (polygon2.v2.y < minY2) minY2 = polygon2.v2.y; else if (polygon2.v2.y > maxY2) maxY2 = polygon2.v2.y;
            if (polygon2.v3.x < minX2) minX2 = polygon2.v3.x; else if (polygon2.v3.x > maxX2) maxX2 = polygon2.v3.x;
            if (polygon2.v3.y < minY2) minY2 = polygon2.v3.y; else if (polygon2.v3.y > maxY2) maxY2 = polygon2.v3.y;
            if (polygon2.v4.x < minX2) minX2 = polygon2.v4.x; else if (polygon2.v4.x > maxX2) maxX2 = polygon2.v4.x;
            if (polygon2.v4.y < minY2) minY2 = polygon2.v4.y; else if (polygon2.v4.y > maxY2) maxY2 = polygon2.v4.y;
            if (polygon2.v5.x < minX2) minX2 = polygon2.v5.x; else if (polygon2.v5.x > maxX2) maxX2 = polygon2.v5.x;
            if (polygon2.v5.y < minY2) minY2 = polygon2.v5.y; else if (polygon2.v5.y > maxY2) maxY2 = polygon2.v5.y;

            return !(maxX1 < minX2 || minX1 > maxX2 || maxY1 < minY2 || minY1 > maxY2);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static bool LineSegmentsIntersect(
            float p1x, float p1y, float p2x, float p2y,
            float q1x, float q1y, float q2x, float q2y)
        {
            var rx = p2x - p1x; var ry = p2y - p1y;
            var sx = q2x - q1x; var sy = q2y - q1y;

            var rxs = rx * sy - ry * sx;
            var qpx = q1x - p1x; var qpy = q1y - p1y;
            var qpxr = qpx * ry - qpy * rx;

            if (rxs > -Epsilon && rxs < Epsilon)
            {
                if (!(qpxr > -Epsilon && qpxr < Epsilon))
                    return false;

                var rDotR = rx * rx + ry * ry;
                if (rDotR < Epsilon)
                    return false;

                var invRDotR = 1f / rDotR;
                var t0 = (qpx * rx + qpy * ry) * invRDotR;
                var t1 = t0 + (sx * rx + sy * ry) * invRDotR;

                return (t0 >= 0f && t0 <= 1f) || (t1 >= 0f && t1 <= 1f) || (t0 <= 0f && t1 >= 1f);
            }

            var invRxs = 1f / rxs;
            var t = (qpx * sy - qpy * sx) * invRxs;
            var u = qpxr * invRxs;

            return t >= 0f && t <= 1f && u >= 0f && u <= 1f;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static bool IsPointInPolygon4(Vector2 point, in Vector2Corners4 polygon)
        {
            var inside = false;
            var px = point.x; var py = point.y;

            // edge v3->v0
            if ((polygon.v0.y > py) != (polygon.v3.y > py) &&
                (px < (polygon.v3.x - polygon.v0.x) * (py - polygon.v0.y) / (polygon.v3.y - polygon.v0.y) + polygon.v0.x))
                inside = !inside;
            // edge v0->v1
            if ((polygon.v1.y > py) != (polygon.v0.y > py) &&
                (px < (polygon.v0.x - polygon.v1.x) * (py - polygon.v1.y) / (polygon.v0.y - polygon.v1.y) + polygon.v1.x))
                inside = !inside;
            // edge v1->v2
            if ((polygon.v2.y > py) != (polygon.v1.y > py) &&
                (px < (polygon.v1.x - polygon.v2.x) * (py - polygon.v2.y) / (polygon.v1.y - polygon.v2.y) + polygon.v2.x))
                inside = !inside;
            // edge v2->v3
            if ((polygon.v3.y > py) != (polygon.v2.y > py) &&
                (px < (polygon.v2.x - polygon.v3.x) * (py - polygon.v3.y) / (polygon.v2.y - polygon.v3.y) + polygon.v3.x))
                inside = !inside;

            return inside;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static bool IsPointInPolygon6(Vector2 point, in Vector2Corners6 polygon)
        {
            var inside = false;
            var px = point.x; var py = point.y;

            for (int i = 0, j = Vector2Corners6.Length - 1; i < Vector2Corners6.Length; j = i++)
            {
                var pi = GetCorner6(in polygon, i);
                var pj = GetCorner6(in polygon, j);
                if ((pi.y > py) != (pj.y > py) &&
                    (px < (pj.x - pi.x) * (py - pi.y) / (pj.y - pi.y) + pi.x))
                    inside = !inside;
            }

            return inside;
        }
    }
}