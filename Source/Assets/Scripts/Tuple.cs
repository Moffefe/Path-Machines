using System;



namespace CrazePath
{
    [Serializable]
    public struct Tuple<T1, T2>
    {
        public T1 item_0;
        public T2 item_1;
    }

    [Serializable]
    public struct Tuple<T1, T2, T3>
    {
        public T1 item_0;
        public T2 item_1;
        public T3 item_2;
    }

    [Serializable]
    public struct Tuple<T1, T2, T3, T4>
    {
        public T1 item_0;
        public T2 item_1;
        public T3 item_2;
        public T4 item_3;
    }
}