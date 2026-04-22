using System;
using System.Collections.Generic;
using Isometric2D.Jobs.Structs;
using UnityEngine;
using Vector3 = UnityEngine.Vector3;

namespace Isometric2D
{
    public class IsometricObject : MonoBehaviour
    {
        [SerializeField] private Vector2 extends;
        [SerializeField] private Vector2 offset;
        [SerializeField] private float height;

        private int _order;
        private bool _isDirty;
        private bool _hasCachedTransform;
        private Vector3 _cachedPosition;
        private Vector3 _cachedLossyScale;
        private Vector2 _cachedOffset;
        private Vector2 _cachedExtends;
        private float _cachedHeight;

        private Transform _cachedTransform;

        public float Height => height;
        public Vector2 Extends => extends;

        // Top, Right, Bottom, Left
        private readonly Vector2[] _floorCorners = new Vector2[4];
        private readonly Vector2[] _corners = new Vector2[6];

        // Top, Right Top, Right Bottom, Bottom, Left Bottom, Left Top
        public Vector2[] Corners => _corners;

        // Internal struct caches consumed directly by sorters/jobs to avoid copies
        internal Vector2Corners4 FloorCornersStruct;
        internal Vector2Corners6 CornersStruct;
        internal IsoAABB FloorBounds;
        internal IsoAABB CornerBounds;
        internal bool HasGeometry;

        public int Order
        {
            get => _order;
            set
            {
                if (_order == value)
                    return;

                _order = value;
                OnChangeOrder?.Invoke(_order);
            }
        }

        public HashSet<IsometricObject> Fronts { get; } = new();
        public HashSet<IsometricObject> Backs { get; } = new();

        public Vector3 FloorTopCorner => _floorCorners[0];
        public Vector3 FloorRightCorner => _floorCorners[1];
        public Vector3 FloorBottomCorner => _floorCorners[2];
        public Vector3 FloorLeftCorner => _floorCorners[3];
        public Vector3 FloorCenter => (_floorCorners[2] + _floorCorners[0]) * 0.5f;
        public Vector2[] Floors => _floorCorners;

        public bool ShouldIgnoreSort => OnShouldIgnoreSort?.Invoke() ?? true;

        public event Action<int> OnChangeOrder;
        public event Action OnUpdateCorners;

        public Func<bool> OnShouldIgnoreSort;

        private void Awake()
        {
            _cachedTransform = transform;
        }

        private void OnEnable()
        {
            if (_cachedTransform == null)
                _cachedTransform = transform;

            IsometricWorld.Instance.AddIsometricObject(this);
            _isDirty = true;
            _hasCachedTransform = false;
        }

        private void OnDisable()
        {
            if (IsometricWorld.HasInstance)
                IsometricWorld.Instance.RemoveIsometricObject(this);
        }

        public void UpdateCorners(IsometricWorld isometricWorld)
        {
            var t = _cachedTransform != null ? _cachedTransform : transform;
            isometricWorld.WriteIsometricCubeWorldCorners(
                (Vector2)t.position + offset,
                extends, height, t.lossyScale, _corners);

            var heightY = height * Mathf.Abs(t.lossyScale.y);

            _floorCorners[0].x = _corners[0].x;
            _floorCorners[0].y = _corners[0].y - heightY;
            _floorCorners[1].x = _corners[1].x;
            _floorCorners[1].y = _corners[1].y - heightY;
            _floorCorners[2] = _corners[3];
            _floorCorners[3] = _corners[4];

            FloorCornersStruct.v0 = _floorCorners[0];
            FloorCornersStruct.v1 = _floorCorners[1];
            FloorCornersStruct.v2 = _floorCorners[2];
            FloorCornersStruct.v3 = _floorCorners[3];

            CornersStruct.v0 = _corners[0];
            CornersStruct.v1 = _corners[1];
            CornersStruct.v2 = _corners[2];
            CornersStruct.v3 = _corners[3];
            CornersStruct.v4 = _corners[4];
            CornersStruct.v5 = _corners[5];

            FloorBounds = IsoAABB.FromCorners4(in FloorCornersStruct);
            CornerBounds = IsoAABB.FromCorners6(in CornersStruct);
            HasGeometry = true;
        }

        private void Update()
        {
            var isometricWorld = IsometricWorld.Instance;

            if (isometricWorld == null)
                return;

            var t = _cachedTransform;
            if (t == null)
            {
                t = transform;
                _cachedTransform = t;
            }

            var pos = t.position;
            var scale = t.lossyScale;

            if (!_hasCachedTransform)
            {
                _hasCachedTransform = true;
                _isDirty = true;
            }
            else
            {
                if (pos.x != _cachedPosition.x || pos.y != _cachedPosition.y || pos.z != _cachedPosition.z)
                    _isDirty = true;
                else if (scale.x != _cachedLossyScale.x || scale.y != _cachedLossyScale.y)
                    _isDirty = true;
                else if (offset.x != _cachedOffset.x || offset.y != _cachedOffset.y)
                    _isDirty = true;
                else if (height != _cachedHeight)
                    _isDirty = true;
                else if (extends.x != _cachedExtends.x || extends.y != _cachedExtends.y)
                    _isDirty = true;
            }

            if (!_isDirty)
                return;

            _cachedPosition = pos;
            _cachedLossyScale = scale;
            _cachedOffset = offset;
            _cachedHeight = height;
            _cachedExtends = extends;
            _isDirty = false;

            UpdateCorners(isometricWorld);
            isometricWorld.MarkDirty();
            OnUpdateCorners?.Invoke();
        }

        public void SetBack(IsometricObject isometricObject)
        {
            Backs.Add(isometricObject);
        }

        public void RemoveBack(IsometricObject isometricObject)
        {
            Backs.Remove(isometricObject);
        }

        public void SetFront(IsometricObject front)
        {
            Fronts.Add(front);
        }

        public void RemoveFront(IsometricObject front)
        {
            Fronts.Remove(front);
        }
    }
}