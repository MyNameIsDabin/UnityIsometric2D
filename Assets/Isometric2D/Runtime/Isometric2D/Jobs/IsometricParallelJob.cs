using Isometric2D.Jobs.Structs;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;

namespace Isometric2D
{
    [BurstCompile(FloatPrecision = FloatPrecision.Standard, FloatMode = FloatMode.Fast, CompileSynchronously = true)]
    public struct IsometricParallelJob : IJobParallelFor
    {
        [ReadOnly] public NativeArray<Vector2Corners4> floorCorners;
        [ReadOnly] public NativeArray<Vector2Corners6> isoCorners;
        [ReadOnly] public NativeArray<IsoAABB> floorBounds;
        [ReadOnly] public NativeArray<IsoAABB> isoBounds;
        [ReadOnly] public NativeArray<int> sortedToOriginal;

        public NativeList<int2>.ParallelWriter edges;

        public void Execute(int iSorted)
        {
            var count = sortedToOriginal.Length;
            var iOrig = sortedToOriginal[iSorted];
            var iIsoBounds = isoBounds[iOrig];
            var iFloorCorners = floorCorners[iOrig];
            var iIsoCorners = isoCorners[iOrig];

            for (var jSorted = iSorted + 1; jSorted < count; jSorted++)
            {
                var jOrig = sortedToOriginal[jSorted];
                var jIsoBounds = isoBounds[jOrig];

                // Sweep-and-prune: sorted ascending by minY → break when j is fully above i.
                if (jIsoBounds.minY > iIsoBounds.maxY)
                    break;

                if (!IsometricMathForJobs.AABBOverlap(in iIsoBounds, in jIsoBounds))
                    continue;

                var jIsoCorners = isoCorners[jOrig];
                if (!IsometricMathForJobs.IsPolygonsOverlap(in iIsoCorners, in jIsoCorners))
                    continue;

                var jFloorCorners = floorCorners[jOrig];

                if (IsometricMathForJobs.IsInFrontOf(in iFloorCorners, in jFloorCorners))
                    edges.AddNoResize(new int2(iOrig, jOrig));

                if (IsometricMathForJobs.IsInFrontOf(in jFloorCorners, in iFloorCorners))
                    edges.AddNoResize(new int2(jOrig, iOrig));
            }
        }
    }
}