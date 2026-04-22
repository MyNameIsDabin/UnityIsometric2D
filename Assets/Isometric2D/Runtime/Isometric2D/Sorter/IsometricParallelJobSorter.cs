using System;
using System.Collections.Generic;
using Isometric2D.Jobs.Structs;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;

namespace Isometric2D
{
    public class IsometricParallelJobSorter : IsometricTopologySorter
    {
        private NativeArray<Vector2Corners4> _floorCorners;
        private NativeArray<Vector2Corners6> _isoCorners;
        private NativeArray<IsoAABB> _floorBounds;
        private NativeArray<IsoAABB> _isoBounds;
        private NativeArray<int> _sortedToOriginal;
        private NativeList<int2> _edges;
        private int _capacity;

        private SortEntry[] _sortBuffer = Array.Empty<SortEntry>();
        private readonly List<IsometricObject> _scratch = new();

        private struct SortEntry : IComparable<SortEntry>
        {
            public float key;
            public int index;

            public int CompareTo(SortEntry other) => key.CompareTo(other.key);
        }

        protected override void TopologySort(List<IsometricObject> isometricObjects, ref HashSet<IsometricObject> rootObjects)
        {
            _scratch.Clear();

            for (var i = 0; i < isometricObjects.Count; i++)
            {
                var obj = isometricObjects[i];
                if (obj == null)
                    continue;

                obj.Fronts.Clear();
                obj.Backs.Clear();

                if (!obj.gameObject.activeSelf || !obj.HasGeometry)
                    continue;

                _scratch.Add(obj);
            }

            var count = _scratch.Count;
            if (count == 0)
                return;

            EnsureCapacity(count);

            for (var i = 0; i < count; i++)
            {
                var obj = _scratch[i];
                _floorCorners[i] = obj.FloorCornersStruct;
                _isoCorners[i] = obj.CornersStruct;
                _floorBounds[i] = obj.FloorBounds;
                _isoBounds[i] = obj.CornerBounds;
            }

            // Sort indices ascending by isoBounds.minY for sweep-and-prune
            if (_sortBuffer.Length < count)
                _sortBuffer = new SortEntry[count];

            for (var i = 0; i < count; i++)
            {
                _sortBuffer[i].key = _isoBounds[i].minY;
                _sortBuffer[i].index = i;
            }

            Array.Sort(_sortBuffer, 0, count);

            for (var i = 0; i < count; i++)
                _sortedToOriginal[i] = _sortBuffer[i].index;

            _edges.Clear();

            // Pre-size edges capacity. Worst case bounded by N*(N-1) but typically much less.
            var maxEdges = (long)count * (count - 1);
            if (maxEdges > 1 << 20)
                maxEdges = 1 << 20;
            var desired = Math.Max((int)maxEdges, count * 8);
            if (_edges.Capacity < desired)
                _edges.Capacity = desired;

            var sortedSlice = _sortedToOriginal.GetSubArray(0, count);
            var floorCornersSlice = _floorCorners.GetSubArray(0, count);
            var isoCornersSlice = _isoCorners.GetSubArray(0, count);
            var floorBoundsSlice = _floorBounds.GetSubArray(0, count);
            var isoBoundsSlice = _isoBounds.GetSubArray(0, count);

            var job = new IsometricParallelJob
            {
                floorCorners = floorCornersSlice,
                isoCorners = isoCornersSlice,
                floorBounds = floorBoundsSlice,
                isoBounds = isoBoundsSlice,
                sortedToOriginal = sortedSlice,
                edges = _edges.AsParallelWriter()
            };

            // batch size tuned to balance scheduling overhead vs parallelism
            var batchSize = math.max(1, count / (System.Environment.ProcessorCount * 4));
            job.Schedule(count, batchSize).Complete();

            var edgesLength = _edges.Length;
            var edgesArray = _edges.AsArray();

            for (var i = 0; i < edgesLength; i++)
            {
                var edge = edgesArray[i];
                var front = _scratch[edge.x];
                var back = _scratch[edge.y];
                back.SetFront(front);
                front.SetBack(back);
            }

            for (var i = 0; i < count; i++)
            {
                var obj = _scratch[i];
                if (obj.Backs.Count == 0)
                    rootObjects.Add(obj);
            }
        }

        private void EnsureCapacity(int count)
        {
            if (_capacity >= count && _floorCorners.IsCreated)
                return;

            DisposeNative();

            var cap = math.max(count, 64);
            cap = math.ceilpow2(cap);

            _floorCorners = new NativeArray<Vector2Corners4>(cap, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
            _isoCorners = new NativeArray<Vector2Corners6>(cap, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
            _floorBounds = new NativeArray<IsoAABB>(cap, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
            _isoBounds = new NativeArray<IsoAABB>(cap, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
            _sortedToOriginal = new NativeArray<int>(cap, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
            _edges = new NativeList<int2>(cap * 8, Allocator.Persistent);
            _capacity = cap;
        }

        private void DisposeNative()
        {
            if (_floorCorners.IsCreated) _floorCorners.Dispose();
            if (_isoCorners.IsCreated) _isoCorners.Dispose();
            if (_floorBounds.IsCreated) _floorBounds.Dispose();
            if (_isoBounds.IsCreated) _isoBounds.Dispose();
            if (_sortedToOriginal.IsCreated) _sortedToOriginal.Dispose();
            if (_edges.IsCreated) _edges.Dispose();
            _capacity = 0;
        }

        public override void Dispose()
        {
            DisposeNative();
            base.Dispose();
        }
    }
}