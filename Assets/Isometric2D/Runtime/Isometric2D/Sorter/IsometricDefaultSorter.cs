using System;
using System.Collections.Generic;
using UnityEngine;

namespace Isometric2D
{
    public class IsometricDefaultSorter : IsometricTopologySorter
    {
        private readonly List<IsometricObject> _active = new();
        private SortEntry[] _sortBuffer = Array.Empty<SortEntry>();

        private struct SortEntry : IComparable<SortEntry>
        {
            public float key;
            public IsometricObject obj;

            public int CompareTo(SortEntry other) => key.CompareTo(other.key);
        }

        protected override void TopologySort(List<IsometricObject> isometricObjects, ref HashSet<IsometricObject> rootObjects)
        {
            rootObjects.Clear();
            _active.Clear();

            for (var i = isometricObjects.Count - 1; i >= 0; i--)
            {
                var obj = isometricObjects[i];
                if (obj == null)
                {
                    isometricObjects.RemoveAt(i);
                    continue;
                }

                obj.Fronts.Clear();
                obj.Backs.Clear();

                if (!obj.gameObject.activeSelf || !obj.HasGeometry)
                    continue;

                _active.Add(obj);
            }

            var count = _active.Count;
            if (count == 0)
                return;

            if (_sortBuffer.Length < count)
                _sortBuffer = new SortEntry[count];

            for (var i = 0; i < count; i++)
            {
                _sortBuffer[i].obj = _active[i];
                _sortBuffer[i].key = _active[i].CornerBounds.minY;
            }

            Array.Sort(_sortBuffer, 0, count);

            for (var i = 0; i < count; i++)
            {
                var a = _sortBuffer[i].obj;
                var aIsoBounds = a.CornerBounds;

                for (var j = i + 1; j < count; j++)
                {
                    var b = _sortBuffer[j].obj;
                    var bIsoBounds = b.CornerBounds;

                    if (bIsoBounds.minY > aIsoBounds.maxY)
                        break;

                    if (bIsoBounds.maxX < aIsoBounds.minX || bIsoBounds.minX > aIsoBounds.maxX)
                        continue;

                    if (!IsometricMathForJobs.IsPolygonsOverlap(in a.CornersStruct, in b.CornersStruct))
                        continue;

                    if (IsometricMathForJobs.IsInFrontOf(in a.FloorCornersStruct, in b.FloorCornersStruct))
                    {
                        b.SetFront(a);
                        a.SetBack(b);
                    }

                    if (IsometricMathForJobs.IsInFrontOf(in b.FloorCornersStruct, in a.FloorCornersStruct))
                    {
                        a.SetFront(b);
                        b.SetBack(a);
                    }
                }
            }

            if (!Application.isPlaying)
            {
                for (var i = 0; i < count; i++)
                {
                    var obj = _active[i];
                    obj.Fronts.RemoveWhere(f => f == null);
                    obj.Backs.RemoveWhere(b => b == null);
                }
            }

            for (var i = 0; i < count; i++)
            {
                var obj = _active[i];
                if (obj.Backs.Count == 0)
                    rootObjects.Add(obj);
            }
        }
    }
}