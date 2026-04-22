using System;
using System.Collections.Generic;

namespace Isometric2D
{
    public interface IIsometricSorter : IDisposable
    {
        public void SortIsometricObjects(List<IsometricObject> isometricObjects);
    }
}