using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;



namespace CrazePath.Editor
{
    /// <summary>Bakes stable collection thumbnails from the actual menu prefabs without entering Play Mode.</summary>
    public static class MachinePreviewBaker
    {
        [MenuItem("Path Machines/UI/Bake machine and equipment previews")]
        public static void BakeAll()
        {
            string[] prefabs = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs/Visual/Sets/Menu" }).Select(AssetDatabase.GUIDToAssetPath).Where(path => !path.Contains("/Separated/")).ToArray();
            var avatars = AssetDatabase.FindAssets("t:Avatar", new[] { "Assets/Prefabs/NonVisual/Libraries/Avatar/Files" }).Select(id => AssetDatabase.LoadAssetAtPath<Avatar>(AssetDatabase.GUIDToAssetPath(id))).ToArray();
            var upgrades = AssetDatabase.FindAssets("t:Upgrade", new[] { "Assets/Prefabs/NonVisual/Libraries/Upgrade/Files" }).Select(id => AssetDatabase.LoadAssetAtPath<Upgrade>(AssetDatabase.GUIDToAssetPath(id))).Where(item => item.name != "BodyColor" && item.name != "EyeColor" && !item.name.EndsWith("_None")).ToArray();
            Directory.CreateDirectory("Assets/Graphics/UI/RouteLab/MachinePreviews");
            Directory.CreateDirectory("Assets/Graphics/UI/RouteLab/EquipmentPreviews");
            foreach (var avatar in avatars)
            {
                string path = prefabs.FirstOrDefault(value => System.IO.Path.GetFileNameWithoutExtension(value) == avatar.name);
                if (path == null) throw new InvalidOperationException("Missing menu model: " + avatar.name);
                var preview = Bake(AssetDatabase.LoadAssetAtPath<GameObject>(path), "Assets/Graphics/UI/RouteLab/MachinePreviews/" + avatar.name + ".png", Quaternion.Euler(0f, 160f, 0f));
                if (avatar.menuPreview != preview)
                {
                    avatar.menuPreview = preview;
                    EditorUtility.SetDirty(avatar);
                    AssetDatabase.SaveAssetIfDirty(avatar);
                }
            }
            foreach (var upgrade in upgrades)
            {
                string path = prefabs.FirstOrDefault(value => System.IO.Path.GetFileNameWithoutExtension(value) == upgrade.name);
                if (path == null) throw new InvalidOperationException("Missing equipment model: " + upgrade.name);
                Quaternion angle = upgrade.hook == "Face" ? Quaternion.Euler(-90f, 180f, 0f) : Quaternion.Euler(0f, 200f, 0f);
                var preview = Bake(AssetDatabase.LoadAssetAtPath<GameObject>(path), "Assets/Graphics/UI/RouteLab/EquipmentPreviews/" + upgrade.name + ".png", angle);
                if (upgrade.menuPreview != preview)
                {
                    upgrade.menuPreview = preview;
                    EditorUtility.SetDirty(upgrade);
                    AssetDatabase.SaveAssetIfDirty(upgrade);
                }
            }
            Debug.Log("Baked " + avatars.Length + " machine and " + upgrades.Length + " equipment previews.");
        }

        private static Sprite Bake(GameObject prefab, string path, Quaternion rotation)
        {
            var utility = new PreviewRenderUtility();
            Camera camera = null;
            UI3DStudioCamera studio = null;
            RenderTexture capture = null;
            RenderTexture rendered = null;
            Texture2D texture = null;
            try
            {
                foreach (var light in utility.lights) light.intensity = 0f;
                var studioPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UIControls/UI3DRender/UI3DRender.prefab");
                if (studioPrefab == null) throw new InvalidOperationException("Missing machine preview studio.");
                GameObject studioRoot = utility.InstantiatePrefabInScene(studioPrefab);
                Camera sourceCamera = studioRoot.GetComponentInChildren<Camera>(true);
                if (sourceCamera == null || !sourceCamera.TryGetComponent<UI3DStudioCamera>(out var sourceStudio)) throw new InvalidOperationException("Machine preview studio requires a camera with UI3DStudioCamera.");
                sourceCamera.enabled = false;
                sourceStudio.enabled = false;
                sourceCamera.gameObject.SetActive(true);
                camera = utility.camera;
                camera.CopyFrom(sourceCamera);
                camera.transform.SetPositionAndRotation(sourceCamera.transform.position, sourceCamera.transform.rotation);
                camera.enabled = false;
                camera.scene = studioRoot.scene;
                camera.cameraType = CameraType.Preview;
                camera.orthographic = true;
                camera.aspect = 1f;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = Color.clear;
                camera.nearClipPlane = 0.01f;
                camera.farClipPlane = 100f;
                camera.allowHDR = true;
                camera.allowMSAA = true;
                studio = camera.gameObject.AddComponent<UI3DStudioCamera>();
                EditorUtility.CopySerialized(sourceStudio, studio);
                studio.enabled = true;
                GameObject model = utility.InstantiatePrefabInScene(prefab);
                model.transform.rotation = camera.transform.rotation * Quaternion.Euler(-13f, 0f, 0f) * rotation;
                foreach (var behaviour in model.GetComponentsInChildren<Behaviour>(true)) behaviour.enabled = false;
                int layer = LayerMask.NameToLayer("UI3DRender");
                foreach (var child in model.GetComponentsInChildren<Transform>(true)) child.gameObject.layer = layer;
                foreach (var renderer in model.GetComponentsInChildren<Renderer>(true))
                    if (renderer is ParticleSystemRenderer || renderer is TrailRenderer || renderer.name.IndexOf("shadow", StringComparison.OrdinalIgnoreCase) >= 0) renderer.enabled = false;
                var renderers = model.GetComponentsInChildren<Renderer>().Where(item => item.enabled).ToArray();
                if (renderers.Length == 0) throw new InvalidOperationException("No visible mesh: " + prefab.name);
                Bounds bounds = renderers[0].bounds;
                foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
                Vector3 cameraPosition = bounds.center - camera.transform.forward * 20f;
                studioRoot.transform.position += cameraPosition - camera.transform.position;
                camera.transform.position = cameraPosition;
                foreach (var probe in studioRoot.GetComponentsInChildren<ReflectionProbe>(true))
                {
                    probe.transform.position = bounds.center;
                    probe.center = Vector3.zero;
                    probe.size = Vector3.one * (bounds.size.magnitude + 2f);
                }
                float width = 0f;
                float height = 0f;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 point = bounds.center + Vector3.Scale(bounds.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    Vector3 local = camera.transform.InverseTransformPoint(point);
                    width = Mathf.Max(width, Mathf.Abs(local.x));
                    height = Mathf.Max(height, Mathf.Abs(local.y));
                }
                camera.orthographicSize = Mathf.Max(width, height) * 1.12f;
                var descriptor = new RenderTextureDescriptor(512, 512, RenderTextureFormat.ARGBHalf, 24) { msaaSamples = 4, sRGB = false };
                descriptor.msaaSamples = SystemInfo.GetRenderTextureSupportedMSAASampleCount(descriptor);
                capture = RenderTexture.GetTemporary(descriptor);
                rendered = RenderTexture.GetTemporary(512, 512, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                capture.filterMode = rendered.filterMode = FilterMode.Bilinear;
                studio.SetOutput(rendered);
                utility.BeginPreview(new Rect(0f, 0f, 512f, 512f), GUIStyle.none);
                try
                {
                    camera.targetTexture = capture;
                    utility.Render(false, false);
                }
                finally
                {
                    studio.enabled = false;
                    utility.EndPreview();
                }
                var previous = RenderTexture.active;
                var thumbnail = RenderTexture.GetTemporary(256, 256, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                try
                {
                    Graphics.Blit(rendered, thumbnail);
                    RenderTexture.active = thumbnail;
                    texture = new Texture2D(256, 256, TextureFormat.RGBA32, false);
                    texture.ReadPixels(new Rect(0, 0, 256, 256), 0, 0);
                    texture.Apply();
                }
                finally { RenderTexture.active = previous; RenderTexture.ReleaseTemporary(thumbnail); }
                File.WriteAllBytes(path, texture.EncodeToPNG());
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 200f;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.maxTextureSize = 256;
                importer.SaveAndReimport();
            }
            finally
            {
                if (texture != null) UnityEngine.Object.DestroyImmediate(texture);
                if (studio != null) studio.SetOutput(null);
                if (camera != null) camera.targetTexture = null;
                utility.Cleanup();
                if (capture != null) RenderTexture.ReleaseTemporary(capture);
                if (rendered != null) RenderTexture.ReleaseTemporary(rendered);
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}
