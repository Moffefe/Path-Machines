using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;



namespace CrazePath
{
    [Serializable]
    public class OffsetList<T> : IEnumerable<T>
    {
        public T this[int index]
        {
            get => list[index - offset];
            set => list[index - offset] = value;
        }
        public int Count
        {
            get => list.Count + offset;
        }

        public List<T> list;
        public int     offset;



        public OffsetList(List<T> list = null, int offset = 0)
        {
            this.list   = list ?? new List<T>();
            this.offset = offset;
        }

        public void MoveOffset(int count)
        {
            offset += count;
            list.RemoveRange(0, count);
        }

        public int FindIndex(Predicate<T> match)
        {
            return list.FindIndex(match) + offset;
        }

        public void Add(T item)
        {
            list.Add(item);
        }

        public void Clear()
        {
            list.Clear();
            offset = 0;
        }

        public IEnumerator<T> GetEnumerator()
        {
            return list.GetEnumerator();
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }
    }



    [Serializable]
    public class OffsetListVector3 : OffsetList<Vector3>
    {
        public OffsetListVector3(List<Vector3> list = null, int offset = 0) : base(list, offset) { }
    }

    [Serializable]
    public class OffsetListRoadPoint : OffsetList<Road.RoadPoint>
    {
        public OffsetListRoadPoint(List<Road.RoadPoint> list = null, int offset = 0) : base(list, offset) { }
    }
}