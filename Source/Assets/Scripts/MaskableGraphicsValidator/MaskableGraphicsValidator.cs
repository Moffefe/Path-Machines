using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;



namespace CrazePath
{
    public static class MaskableGraphicsValidator
    {
#if UNITY_EDITOR
        [MenuItem("Assets/Craze Path/MaskableGraphics Validator/Validate")]
        public static void Validate()
        {
            Debug.Log("Validate");

            IEnumerable<XElement> xElements = GetXElements();
            if (!ValidateInput(xElements))
                return;

            try
            {
                AssetDatabase.StartAssetEditing();

                foreach (var folderPath in xElements.First(element => element.Name.LocalName == "Folder").Elements())
                {
                    List<string> paths = AssetDatabase.FindAssets("t:prefab", new[] { folderPath.Value })
                                         .Select(element => AssetDatabase.GUIDToAssetPath(element))
                                         .Where(element => !element.Contains("Model"))
                                         .ToList();

                    foreach (string path in paths)
                    {
                        Transform root = PrefabUtility.LoadPrefabContents(path).transform;

                        MaskableGraphic[] maskableGraphics = root.GetComponentsInChildren<MaskableGraphic>(true);
                        foreach (var maskableGraphic in maskableGraphics)
                        {
                            if (!ToolBox.IsInNestedPrefab(root, maskableGraphic.transform))
                                maskableGraphic.maskable = IsOverride(ToolBox.GetChildPath(root, maskableGraphic.transform, true), "Maskable", xElements);
                        }

                        PrefabUtility.SaveAsPrefabAsset(root.gameObject, path);
                        PrefabUtility.UnloadPrefabContents(root.gameObject);
                    }
                }
            }
            finally
            {
                AssetDatabase.Refresh();
                AssetDatabase.StopAssetEditing();
            }
        }

        private static IEnumerable<XElement> GetXElements()
        {
            TextAsset file = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Scripts/MaskableGraphicsValidator/Input.xml");
            return XDocument.Parse(file.text).Root.Elements();
        }

        private static bool ValidateInput(IEnumerable<XElement> xElements)
        {
            try
            {
                foreach (var xElement in xElements)
                {
                    if (xElement.Name.LocalName == "Folder")
                    {
                        foreach (var element in xElement.Elements())
                        {
                            if (element.Name.LocalName != "Path" || element.Value == string.Empty)
                                throw new Exception();
                        }
                    }
                    else if (xElement.Name.LocalName == "Overrides")
                    {
                        foreach (var element in xElement.Elements())
                        {
                            if (element.Name.LocalName != "Override")
                                throw new Exception();

                            foreach ((var val, int i) in element.Elements().Select((value, i) => (value, i)))
                            {
                                if (i == 0)
                                {
                                    if (val.Name.LocalName != "Path" || val.Value == string.Empty)
                                        throw new Exception();
                                }
                                else
                                {
                                    if (val.Name.LocalName != "Maskable")
                                        throw new Exception();

                                    if (val.Value != string.Empty)
                                        throw new Exception();
                                }
                            }
                        }
                    }
                    else
                    {
                        throw new Exception();
                    }
                }
            }
            catch (Exception e)
            {
                var st = new System.Diagnostics.StackTrace(e, true);
                var frame = st.GetFrame(0);
                var line = frame.GetFileLineNumber();
                Debug.LogError($"Incorrect input file! Exception line: {line}");

                return false;
            }

            return true;
        }

        private static bool IsOverride(string pathToCheck, string overrideToCheck, IEnumerable<XElement> xElements)
        {
            List<string> overrides = new List<string>();

            foreach (var o in xElements.First(element => element.Name.LocalName == "Overrides").Elements())
            {
                if (pathToCheck.Contains(o.Elements().First(element => element.Name.LocalName == "Path").Value))
                {
                    overrides.AddRange(o.Elements().Where(element => element.Name.LocalName != "Path")
                                                   .Select(element => element.Name.LocalName));
                }
            }

            return overrides.Contains(overrideToCheck);
        }
#endif
    }
}