using System;



namespace CrazePath
{
    /// <summary>Requests account loading and receives the persistence result.</summary>
    [Serializable]
    public class AccountLoadRequest
    {
        [NonSerialized] public Action<bool> onCompleted;
    }
}
