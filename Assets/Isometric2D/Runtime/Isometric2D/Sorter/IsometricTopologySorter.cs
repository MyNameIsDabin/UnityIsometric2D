using System.Collections.Generic;

namespace Isometric2D
{
    public abstract class IsometricTopologySorter : IIsometricSorter
    {
        private readonly HashSet<IsometricObject> _visited = new();
        private readonly List<IsometricObject> _sorted = new();
        private readonly List<DfsFrame> _dfsStack = new();
        private HashSet<IsometricObject> _rootObjects = new();

        public HashSet<IsometricObject> RootObjects => _rootObjects;

        private struct DfsFrame
        {
            public IsometricObject Node;
            public HashSet<IsometricObject>.Enumerator Enumerator;
        }

        public void SortIsometricObjects(List<IsometricObject> isometricObjects)
        {
            _rootObjects.Clear();
            _visited.Clear();
            _sorted.Clear();

            TopologySort(isometricObjects, ref _rootObjects);

            foreach (var rootBackObj in _rootObjects)
                InternalSearch(rootBackObj);

            var order = 0;
            for (var i = _sorted.Count - 1; i >= 0; i--)
            {
                _sorted[i].Order = order;
                order++;
            }
        }

        protected abstract void TopologySort(List<IsometricObject> isometricObjects, ref HashSet<IsometricObject> rootObjects);

        private void InternalSearch(IsometricObject root)
        {
            if (!_visited.Add(root))
                return;

            _dfsStack.Add(new DfsFrame
            {
                Node = root,
                Enumerator = root.Fronts.GetEnumerator()
            });

            while (_dfsStack.Count > 0)
            {
                var topIndex = _dfsStack.Count - 1;
                var top = _dfsStack[topIndex];

                if (top.Enumerator.MoveNext())
                {
                    var child = top.Enumerator.Current;
                    _dfsStack[topIndex] = top;

                    if (child != null && _visited.Add(child))
                    {
                        _dfsStack.Add(new DfsFrame
                        {
                            Node = child,
                            Enumerator = child.Fronts.GetEnumerator()
                        });
                    }
                }
                else
                {
                    top.Enumerator.Dispose();
                    _sorted.Add(top.Node);
                    _dfsStack.RemoveAt(topIndex);
                }
            }
        }

        public virtual void Dispose()
        {
        }
    }
}