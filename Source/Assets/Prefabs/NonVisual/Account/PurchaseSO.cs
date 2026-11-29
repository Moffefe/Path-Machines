using System;
using Obvious.Soap;
using Obvious.Soap.Attributes;
using UnityEngine;



namespace CrazePath
{
    /// <summary>Routes typed purchases and reports transactions after all account changes are complete.</summary>
    [CreateAssetMenu(fileName = "Purchases", menuName = "Path Machines/Purchases")]
    public class PurchaseSO : ScriptableObject
    {
        [SubAsset] public ScriptableEventPurchase requestPurchase;
        [SubAsset] public ScriptableEventPurchase purchased;

        public bool TryPurchase(PurchaseKind kind, string avatarID, string levelID, string upgradeID, string color)
        {
            var request = new PurchaseRequest { kind = kind, avatarID = avatarID, levelID = levelID, upgradeID = upgradeID, color = color };
            requestPurchase.Raise(request);
            return request.accepted;
        }
    }

    public enum PurchaseKind { Avatar, Level, BodyColor, EyeColor, Face, Glasses, Hat, Mustache, Tie, Health }

    [Serializable]
    public class PurchaseRequest
    {
        public PurchaseKind kind;
        public string avatarID;
        public string levelID;
        public string upgradeID;
        public string color;
        [NonSerialized] public bool accepted;
    }
}
