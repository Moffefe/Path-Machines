using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;



namespace CrazePath
{
    public class LevelLibrary : SingletonPersistent<LevelLibrary>
    {
        public IReadOnlyList<Level> Levels => levels;
        public Level GetLevel(string levelID)
        {
            Level result = Instantiate(levels.Find(element => element.name == levelID));
            result.name = levelID;
            return result;
        }

        public List<string> GetAllLevelIDs(string set = null)
        {
            return levels.Where(element => set == null ? true : element.set == set)
                         .Select(element => element.name).ToList();
        }

        public List<string> GetAllSetIDs()
        {
            return levels.Select(element => element.set).Distinct().ToList();
        }

        ///////////////////////////////////////////////////////////////////////////////private////////////////

        [SerializeField] private List<Level> levels;



#if UNITY_EDITOR
        public void Sort()
        {
            int CompareSet(Level x, Level y)
            {
                var names = new Dictionary<string, int>
                {
                    { "Home", 0}
                };

                return names[x.set] - names[y.set];
            }

            int CompareNameShort(Level x, Level y)
            {
                var names = new Dictionary<string, int>
                {
                    { "Garden",     0},
                    { "Basement",   1},
                    { "LivingRoom", 2}
                };
                int GetValue (string name)
                {
                    if (!names.ContainsKey(name))
                        return int.MaxValue;

                    return names[name];
                }

                return GetValue(x.nameShort) - GetValue(y.nameShort);
            }



            levels.Sort((x, y) =>
            {
                int result = CompareSet(x, y);
                if (result == 0)
                    result = CompareNameShort(x, y);
                if (result == 0)
                    result = string.Compare(x.nameShort, y.nameShort);
                return result;
            });
        }

        public void Validate(Transform root, Transform toValidate)
        {
            List<string> paths = AssetDatabase.FindAssets("", new[] { "Assets/Prefabs/NonVisual/Libraries/Level/Files" })
                                 .Select(element => AssetDatabase.GUIDToAssetPath(element))
                                 .ToList();

            levels = new List<Level>();
            foreach (string path in paths)
                levels.Add(AssetDatabase.LoadAssetAtPath<Level>(path));

            foreach (var level in levels)
            {
                if (level.menuPreview == null)
                    Debug.LogError($"Missing menu preview for: {level.name}");
                if (!level.name.StartsWith(level.set))
                    Debug.LogError($"Incorrect level name: {level.name}");
                level.nameShort = level.name.Replace(level.set, "");

                LevelPlanner levelPlanner = AssetDatabase.LoadAssetAtPath<LevelPlanner>($"Assets/Prefabs/Visual/Sets/{level.set}/{level.nameShort}/{level.nameShort}Planner.prefab");
                if (levelPlanner == null)
                    Debug.LogError($"Missing level planner for: {level.name}");

                if (!ToolBox.CheckLocalizedString(level.NameReference) || !ToolBox.CheckLocalizedString(level.SetReference))
                    Debug.LogError($"Missing localized reference for: {level.name}");

                Transform miniature = AssetDatabase.LoadAssetAtPath<Transform>($"Assets/Prefabs/Visual/Sets/Menu/Miniatures/{level.miniature}/{level.miniature}.prefab");
                if (miniature == null)
                    Debug.LogError($"Missing miniature for: {level.name}");

                if (level.uiColor.a < 1f)
                    Debug.LogError($"Incorrect uiColor for: {level.name}");

                AmbientController ambient = AssetDatabase.LoadAssetAtPath<AmbientController>($"Assets/Prefabs/Visual/Sets/{level.set}/{level.nameShort}/{level.nameShort}Ambient.prefab");
                if (ambient == null)
                    Debug.LogError($"Missing ambient controller for: {level.name}");

                if (string.IsNullOrEmpty(level.keys.setID))
                {
                    level.keys.amount = 0;
                }
                else
                {
                    if (!ToolBox.GetAllSets().Contains(level.keys.setID) || level.keys.amount <= 0)
                        Debug.LogError($"Incorrect keys for: {level.name}");
                }
            }

            Sort();
        }
#endif
    }
}
