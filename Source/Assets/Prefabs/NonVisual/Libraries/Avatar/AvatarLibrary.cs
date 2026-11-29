using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;



namespace CrazePath
{
    public class AvatarLibrary : SingletonPersistent<AvatarLibrary>
    {
        public IReadOnlyList<Avatar> Avatars => avatars;

        public Avatar GetAvatar(string avatarID)
        {
            Avatar result = Instantiate(avatars.Find(element => element.name == avatarID));
            result.name = avatarID;
            return result;
        }

        public List<string> GetAllAvatarIDs()
        {
            return avatars.Select(element => element.name).ToList();
        }

        public List<string> GetAllAvatarBatchIDs()
        {
            return avatars.Select(element => element.batch).Distinct().ToList();
        }

        ///////////////////////////////////////////////////////////////////////////////private////////////////
        
        [SerializeField] private List<Avatar> avatars;



#if UNITY_EDITOR
        public void Validate(Transform root, Transform toValidate)
        {
            List<string> paths = AssetDatabase.FindAssets("", new[] { "Assets/Prefabs/NonVisual/Libraries/Avatar/Files" })
                                 .Select(element => AssetDatabase.GUIDToAssetPath(element))
                                 .ToList();

            avatars = new List<Avatar>();
            foreach (string path in paths)
                avatars.Add(AssetDatabase.LoadAssetAtPath<Avatar>(path));

            foreach (var avatar in avatars)
            {
                string[] splits = avatar.name.Split(new[] { '_' }, 2);
                AvatarController avatarController = AssetDatabase.LoadAssetAtPath<AvatarController>($"Assets/Prefabs/Visual/Sets/Menu/Avatars/_{splits[1]}/{avatar.name}.prefab");
                if (avatarController == null)
                {
                    Debug.LogError($"Missing avatar: {avatar.name}");
                }
                else
                {
                    Upgrade dummyUpgrade = ScriptableObject.CreateInstance<Upgrade>();
                    dummyUpgrade.hook = "Health";
                    if (!avatarController.IsUpgradeCompatible(dummyUpgrade))
                        Debug.LogError($"Avatar incompatible with Health upgrade: {avatar.name}");
                }

                if (!ToolBox.CheckLocalizedString(avatar.NameReference))
                    Debug.LogError($"Missing localized reference for: {avatar.name}");

                if (avatar.price                  == 0  ||
                    avatar.health                 == 0  ||
                    avatar.positionCorrection.x   != 0f ||
                    avatar.positionCorrection.z   != 0f ||
                    avatar.positionCorrection_1.x != 0f ||
                    avatar.positionCorrection_1.z != 0f)
                {
                    Debug.LogError($"Incorrect avatar in library: {avatar.name}");
                }

                if (string.IsNullOrEmpty(avatar.keys.setID))
                {
                    avatar.keys.amount = 0;
                }
                else
                {
                    if (!ToolBox.GetAllSets().Contains(avatar.keys.setID) || avatar.keys.amount <= 0)
                        Debug.LogError($"Incorrect avatar in library: {avatar.name}");
                }

                if (!ToolBox.CheckLocalizedString(avatar.BatchReference))
                    Debug.LogError($"Missing Batch localized reference for: {avatar.name}");
                if (avatar.batch == "")
                    Debug.LogError($"Missing Batch for: {avatar.name}");
            }
        }
#endif
    }
}
