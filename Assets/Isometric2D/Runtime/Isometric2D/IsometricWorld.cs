using System.Collections.Generic;
using UnityEngine;

namespace Isometric2D
{
    public partial class IsometricWorld : MonoBehaviour
    {
        [Header("Isometric Settings")]
        [SerializeField] private float tileWidth = 1f;
        [SerializeField] private float tileHeight = 0.57735f;
        [SerializeField] private IsometricSorterType sorterType = IsometricSorterType.JobSystem;
        [SerializeField] private bool culling = true;

        private Vector2[] _cachedIsometricIdentityCorners;
        private Vector2 _cachedDirectionToRightTop;
        private Vector2 _cachedDirectionToLeftTop;
        private Vector2 _cachedDirectionToLeftBottom;
        private Vector2 _cachedDirectionToRightBottom;
        private float _cachedTileWidth;
        private float _cachedTileHeight;

        private IIsometricSorter _isometricSorter;
        private IsometricSorterType _cachedIsometricSorterType;

        private readonly List<IsometricObject> _isometricObjects = new();
        private readonly List<IsometricObject> _culledObjectsCache = new();
        private bool _isDirty = true;
        private int _lastSortedCount = -1;

        public IIsometricSorter IsometricSorter
        {
            get
            {
                var willBeUpdated = _isometricSorter == null || _cachedIsometricSorterType != sorterType;

                if (willBeUpdated)
                {
                    if (_isometricSorter is System.IDisposable disposable)
                        disposable.Dispose();

                    _cachedIsometricSorterType = sorterType;
                    _isometricSorter = IsometricSorterAttribute.CreateSorter(sorterType);
                }

                return _isometricSorter;
            }
        }

        private static IsometricWorld _instance;

        public static IsometricWorld Instance
        {
            get
            {
                if (_instance != null)
                    return _instance;

                _instance = FindFirstObjectByType<IsometricWorld>();

                if (_instance != null)
                    return _instance;

                var inst = new GameObject(nameof(IsometricWorld)).AddComponent<IsometricWorld>();
                return inst;
            }
        }

        public static bool HasInstance => _instance != null;

        private void Awake()
        {
            if ((_instance != null && _instance != this))
            {
                DestroyImmediate(gameObject);
                return;
            }

            _instance = this;
        }

        private void OnDestroy()
        {
            if (_isometricSorter is System.IDisposable disposable)
                disposable.Dispose();
            _isometricSorter = null;

            if (_instance == this)
                _instance = null;
        }

        private void LateUpdate()
        {
            if (Application.isPlaying == false)
                return;

            // Build the (cull-aware) list once; detect membership changes via count.
            var list = GetIsometricObjects(culling);

            if (list.Count != _lastSortedCount)
                _isDirty = true;

            if (!_isDirty)
                return;

#if UNITY_EDITOR
            sortedObjectCount = list.Count;
#endif
            IsometricSorter.SortIsometricObjects(list);
            _lastSortedCount = list.Count;
            _isDirty = false;
        }

        public void MarkDirty()
        {
            _isDirty = true;
        }

        public void AddIsometricObject(IsometricObject isometricObject)
        {
            if (!_isometricObjects.Contains(isometricObject))
            {
                _isometricObjects.Add(isometricObject);
                _isDirty = true;
            }
        }

        public void RemoveIsometricObject(IsometricObject isometricObject)
        {
            foreach (var back in isometricObject.Backs)
                back.RemoveFront(isometricObject);

            foreach (var front in isometricObject.Fronts)
                front.RemoveBack(isometricObject);

            _isometricObjects.Remove(isometricObject);
            _isDirty = true;
        }

        public Vector2[] IsometricIdentityCorners
        {
            get
            {
                if (_cachedIsometricIdentityCorners == default
                    || _cachedIsometricIdentityCorners.Length == 0
                    || _cachedTileWidth != tileWidth
                    || _cachedTileHeight != tileHeight)
                {
                    _cachedTileWidth = tileWidth;
                    _cachedTileHeight = tileHeight;
                    _cachedDirectionToRightTop = default;
                    _cachedDirectionToLeftTop = default;
                    _cachedDirectionToLeftBottom = default;
                    _cachedDirectionToRightBottom = default;

                    _cachedIsometricIdentityCorners = new[]
                    {
                        new Vector2(0, tileHeight / 2f), // Top
                        new Vector2(tileWidth / 2f, 0), // Right
                        new Vector2(0, -tileHeight / 2f), // Bottom
                        new Vector2(-tileWidth / 2f, 0) // Left
                    };
                }

                return _cachedIsometricIdentityCorners;
            }
        }

        public Vector2 IsoIdentityDirectionToRightTop
        {
            get
            {
                if (_cachedDirectionToRightTop == default)
                    _cachedDirectionToRightTop = (IsometricIdentityCorners[0] - IsometricIdentityCorners[3]);
                return _cachedDirectionToRightTop;
            }
        }

        public Vector2 IsoIdentityDirectionToLeftTop
        {
            get
            {
                if (_cachedDirectionToLeftTop == default)
                    _cachedDirectionToLeftTop = (IsometricIdentityCorners[0] - IsometricIdentityCorners[1]);
                return _cachedDirectionToLeftTop;
            }
        }

        public Vector2 IsoIdentityDirectionToLeftBottom
        {
            get
            {
                if (_cachedDirectionToLeftBottom == default)
                    _cachedDirectionToLeftBottom = (IsometricIdentityCorners[2] - IsometricIdentityCorners[1]);
                return _cachedDirectionToLeftBottom;
            }
        }

        public Vector2 IsoIdentityDirectionToRightBottom
        {
            get
            {
                if (_cachedDirectionToRightBottom == default)
                    _cachedDirectionToRightBottom = (IsometricIdentityCorners[1] - IsometricIdentityCorners[0]);
                return _cachedDirectionToRightBottom;
            }
        }

        public Vector2[] GetIsometricCubeWorldCorners(Vector2 worldPosition, Vector2 extends, float height, Vector2? lossyScale = null)
        {
            var result = new Vector2[6];
            if (lossyScale.HasValue)
                WriteIsometricCubeWorldCorners(worldPosition, extends, height, lossyScale.Value, result);
            else
                WriteIsometricCubeWorldCornersNoScale(worldPosition, extends, height, result);
            return result;
        }

        public void WriteIsometricCubeWorldCorners(Vector2 worldPosition, Vector2 extends, float height, Vector3 lossyScale, Vector2[] dst)
        {
            var dirRT = IsoIdentityDirectionToRightTop;
            var dirLT = IsoIdentityDirectionToLeftTop;
            var identity = IsometricIdentityCorners;

            var extendToRightTopX = dirRT.x * (extends.x - 1.0f);
            var extendToRightTopY = dirRT.y * (extends.x - 1.0f);
            var extendToLeftTopX = dirLT.x * (extends.y - 1.0f);
            var extendToLeftTopY = dirLT.y * (extends.y - 1.0f);

            var floorTopX = identity[0].x + extendToRightTopX + extendToLeftTopX;
            var floorTopY = identity[0].y + extendToRightTopY + extendToLeftTopY;
            var floorRightX = identity[1].x + extendToRightTopX;
            var floorRightY = identity[1].y + extendToRightTopY;
            var floorBottomX = identity[2].x;
            var floorBottomY = identity[2].y;
            var floorLeftX = identity[3].x + extendToLeftTopX;
            var floorLeftY = identity[3].y + extendToLeftTopY;

            var scaleX = lossyScale.x;
            var scaleY = lossyScale.y;
            var heightY = height * Mathf.Abs(scaleY);

            floorTopX *= scaleX; floorTopY *= scaleY;
            floorRightX *= scaleX; floorRightY *= scaleY;
            floorBottomX *= scaleX; floorBottomY *= scaleY;
            floorLeftX *= scaleX; floorLeftY *= scaleY;

            if (floorRightX < floorLeftX)
            {
                var tmpX = floorRightX; var tmpY = floorRightY;
                floorRightX = floorLeftX; floorRightY = floorLeftY;
                floorLeftX = tmpX; floorLeftY = tmpY;
            }

            var px = worldPosition.x;
            var py = worldPosition.y;

            dst[0].x = px + floorTopX;        dst[0].y = py + floorTopY + heightY;       // top
            dst[1].x = px + floorRightX;      dst[1].y = py + floorRightY + heightY;     // rightTop
            dst[2].x = px + floorRightX;      dst[2].y = py + floorRightY;               // rightBottom
            dst[3].x = px + floorBottomX;     dst[3].y = py + floorBottomY;              // bottom
            dst[4].x = px + floorLeftX;       dst[4].y = py + floorLeftY;                // leftBottom
            dst[5].x = px + floorLeftX;       dst[5].y = py + floorLeftY + heightY;      // leftTop
        }

        private void WriteIsometricCubeWorldCornersNoScale(Vector2 worldPosition, Vector2 extends, float height, Vector2[] dst)
        {
            var dirRT = IsoIdentityDirectionToRightTop;
            var dirLT = IsoIdentityDirectionToLeftTop;
            var identity = IsometricIdentityCorners;

            var extendToRightTopX = dirRT.x * (extends.x - 1.0f);
            var extendToRightTopY = dirRT.y * (extends.x - 1.0f);
            var extendToLeftTopX = dirLT.x * (extends.y - 1.0f);
            var extendToLeftTopY = dirLT.y * (extends.y - 1.0f);

            var floorTopX = identity[0].x + extendToRightTopX + extendToLeftTopX;
            var floorTopY = identity[0].y + extendToRightTopY + extendToLeftTopY;
            var floorRightX = identity[1].x + extendToRightTopX;
            var floorRightY = identity[1].y + extendToRightTopY;
            var floorBottomX = identity[2].x;
            var floorBottomY = identity[2].y;
            var floorLeftX = identity[3].x + extendToLeftTopX;
            var floorLeftY = identity[3].y + extendToLeftTopY;

            var px = worldPosition.x;
            var py = worldPosition.y;

            dst[0].x = px + floorTopX;        dst[0].y = py + floorTopY + height;
            dst[1].x = px + floorRightX;      dst[1].y = py + floorRightY + height;
            dst[2].x = px + floorRightX;      dst[2].y = py + floorRightY;
            dst[3].x = px + floorBottomX;     dst[3].y = py + floorBottomY;
            dst[4].x = px + floorLeftX;       dst[4].y = py + floorLeftY;
            dst[5].x = px + floorLeftX;       dst[5].y = py + floorLeftY + height;
        }

        public List<IsometricObject> GetIsometricObjects(bool isCull = false)
        {
#if UNITY_EDITOR
            var isoObjList = Application.isPlaying ? _isometricObjects : GetAllIsoObjectsInEditor();
#else
            var isoObjList = _isometricObjects;
#endif
            if (!isCull)
                return isoObjList;

            _culledObjectsCache.Clear();
            for (var i = 0; i < isoObjList.Count; i++)
            {
                var obj = isoObjList[i];
                if (obj == null || obj.ShouldIgnoreSort)
                    continue;
                _culledObjectsCache.Add(obj);
            }

            return _culledObjectsCache;
        }

        public void SortIsometricObjects()
        {
            var isometricObjects = GetIsometricObjects(culling);
#if UNITY_EDITOR
            sortedObjectCount = isometricObjects.Count;
#endif
            IsometricSorter.SortIsometricObjects(isometricObjects);
        }
    }
}