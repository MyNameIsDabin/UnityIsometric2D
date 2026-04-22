using UnityEngine;
using UnityEngine.Rendering;

namespace Isometric2D
{
    [RequireComponent(typeof(SortingGroup))]
    [ExecuteAlways]
    public class IsometricSortingGroup : IsometricOrderBinder
    {
        private SortingGroup _sortingGroup;

        public SortingGroup SortingGroup
        {
            get
            {
                if (_sortingGroup == null)
                    _sortingGroup = gameObject.GetComponent<SortingGroup>();

                return _sortingGroup;
            }
        }

        private SpriteRenderer[] _spriteRenderers;
        private int _lastOrder = int.MinValue;

        private void Awake()
        {
            _spriteRenderers = GetComponentsInChildren<SpriteRenderer>(true);
        }

        protected override void OnChangeOrder(int order)
        {
            if (order == _lastOrder)
                return;
            _lastOrder = order;
            SortingGroup.sortingOrder = order;
        }

        protected override bool OnShouldIgnoreSort()
        {
            if (!gameObject.activeSelf)
                return true;

            if (_spriteRenderers == null || _spriteRenderers.Length == 0)
                return false;

            for (var i = 0; i < _spriteRenderers.Length; i++)
            {
                var sr = _spriteRenderers[i];
                if (sr != null && sr.isVisible)
                    return false;
            }

            return true;
        }
    }
}