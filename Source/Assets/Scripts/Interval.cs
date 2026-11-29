using System.Collections;
using System.Collections.Generic;
using UnityEngine;



namespace CrazePath
{
    public struct Interval<T>
    {
        public T min;
        public T max;

        public T From
        {
            get { return min; }
            set { min = value; }
        }
        public T To
        {
            get { return max; }
            set { max = value; }
        }



        public Interval(T min, T max)
        {
            this.min = min;
            this.max = max;
        }
    }
}