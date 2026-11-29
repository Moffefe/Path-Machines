using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;



namespace CrazePath.EditorTools
{
    /// <summary>
    /// Generates atlas surface maps with per-atlas color-following or synthetic detail settings and assigns them to compatible materials throughout the game.
    /// </summary>
    public sealed class AtlasSurfaceMapsWindow : EditorWindow
    {
        private static readonly string[] ReliefModes = { "Follow color", "Generative", "Hybrid" };
        private static readonly GUIContent[] ReliefModeDescriptions =
        {
            new GUIContent("Follow color", "Derive relief from painted marks or an optional height override. No synthetic grain is added."),
            new GUIContent("Generative", "Add deterministic synthetic surface detail for sparse atlases. This is procedural generation, not AI; source colors are unchanged."),
            new GUIContent("Hybrid", "Combine painted or supplied height detail with controlled synthetic detail, optionally only in flat areas.")
        };
        private static readonly string[] PreviewChannels = { "Packed", "Height (R)", "Roughness (G)", "Spec / occlusion (B)", "Water (A)" };

        [SerializeField] private DefaultAsset materialScope;
        [SerializeField] private Texture2D source;
        [SerializeField] private Texture2D normal;
        [SerializeField] private Texture2D surface;
        [SerializeField] private float normalStrength = 1.6f;
        [SerializeField] private AtlasReliefRecipe recipe;
        [SerializeField] private Texture2D recipeSource;
        [SerializeField] private bool hasUnsavedRecipe;
        [SerializeField] private bool overrideAllMaterialStrengths;
        [SerializeField] private float reliefStrength = 1f;
        [SerializeField] private float surfaceStrength = 1f;
        [SerializeField] private int previewChannel;
        [SerializeField] private Vector2 scrollPosition;
        [SerializeField] private bool sourceSettingsExpanded = true;
        [SerializeField] private bool previewExpanded = true;
        [SerializeField] private bool materialsExpanded = true;
        [SerializeField] private string status;
        [SerializeField] private MessageType statusType = MessageType.Info;

        private Texture2D channelPreview;
        private Texture2D previewSource;
        private Texture2D normalPreview;
        private Texture2D normalPreviewSource;
        private int cachedChannel = -1;
        private bool hasSelectedMaterials;
        private bool hasVariantMaterial;



        #region Event Handlers
        private void OnSelectionChange()
        {
            Material[] selectedMaterials = GetSelectedMaterials();
            hasSelectedMaterials = selectedMaterials.Any(IsSurfaceMaterial);
            hasVariantMaterial = selectedMaterials.Length > 0;

            Repaint();
        }
        private void OnUndoRedo()
        {
            if (source != null && AtlasSurfaceMaps.IsSupported(source))
            {
                if (hasUnsavedRecipe)
                {
                    status = "Undo changed saved settings. Your unsaved recipe edits are retained; saving or generating will write these edits.";
                    statusType = MessageType.Warning;
                }
                else
                {
                    recipe = AtlasReliefProfiles.Get(source);
                    recipeSource = source;
                }
            }
            ClearPreview();
            Repaint();
        }
        #endregion

        #region Unity Events
        private void OnEnable()
        {
            Undo.undoRedoPerformed += OnUndoRedo;
            minSize = new Vector2(560f, 640f);
            if (source == null)
                UseSelection();
            else
                ChangeSource(source);

            OnSelectionChange();
        }

        private void OnDisable()
        {
            Undo.undoRedoPerformed -= OnUndoRedo;
            if (!EditorApplication.isCompiling && !EditorApplication.isPlayingOrWillChangePlaymode && hasUnsavedRecipe)
                SaveCurrentRecipe(false);
            ClearPreview();
        }

        private void OnGUI()
        {
            EditorGUILayout.LabelField("Atlas Surface Maps", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Choose a color atlas, edit its recipe and generate maps. Review the saved results, then assign them to materials. Generation is procedural; source colors and meshes stay unchanged.", MessageType.None);

            bool isSupported = source != null && AtlasSurfaceMaps.IsSupported(source);
            bool isBusy = EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating;
            if (isBusy)
                EditorGUILayout.HelpBox("Recipe editing, generation and material assignment are disabled during Play Mode, compilation and asset imports. Previews remain available.", MessageType.Info);
            if (!string.IsNullOrEmpty(status))
                EditorGUILayout.HelpBox(status, statusType);

            float previousLabelWidth = EditorGUIUtility.labelWidth;
            EditorGUIUtility.labelWidth = Mathf.Clamp(position.width * 0.4f, 200f, 250f);
            try
            {
                using (var scroll = new EditorGUILayout.ScrollViewScope(scrollPosition))
                {
                    scrollPosition = scroll.scrollPosition;
                    sourceSettingsExpanded = EditorGUILayout.Foldout(sourceSettingsExpanded, "1. Source atlas, recipe and generation", true, EditorStyles.foldoutHeader);
                    if (sourceSettingsExpanded)
                    {
                        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                        {
                            EditorGUI.BeginChangeCheck();
                            Texture2D chosenSource = (Texture2D)EditorGUILayout.ObjectField(new GUIContent("Color atlas", "A saved Texture2D asset, at least 2 × 2 pixels. Its UV layout is retained in generated maps."), source, typeof(Texture2D), false, GUILayout.Height(EditorGUIUtility.singleLineHeight));
                            if (EditorGUI.EndChangeCheck())
                            {
                                ChangeSource(chosenSource);
                                isSupported = source != null && AtlasSurfaceMaps.IsSupported(source);
                            }
                            if (GUILayout.Button(new GUIContent("Use selected texture or material", "Read the active texture or the color texture of selected materials, objects or prefabs. Selecting a folder also sets the batch material folder."), GUILayout.MinHeight(26f)))
                            {
                                UseSelection();
                                isSupported = source != null && AtlasSurfaceMaps.IsSupported(source);
                            }

                            if (source == null)
                                EditorGUILayout.HelpBox("Choose a saved color texture to edit a recipe. Folder batch actions below also work without a displayed atlas.", MessageType.Info);
                            else if (!isSupported)
                                EditorGUILayout.HelpBox("This texture is not supported. Use a saved Texture2D asset with a width and height of at least 2 pixels.", MessageType.Warning);

                            if (isSupported && recipe != null)
                            {
                                EditorGUILayout.Space(4f);
                                EditorGUILayout.LabelField("Recipe for this atlas", EditorStyles.boldLabel);
                                using (new EditorGUI.DisabledScope(isBusy))
                                {
                                    EditorGUI.BeginChangeCheck();
                                    recipe.SurfaceKind = (AtlasSurfaceKind)EditorGUILayout.EnumPopup(new GUIContent("Surface type", "Choose the material category independently of its location. Automatic retains existing authored presets, or uses Generic for new textures."), recipe.SurfaceKind);
                                    bool usesAuthoredFloor = AtlasSurfaceMapPresets.UsesAuthoredFloor(source, recipe);
                                    EditorGUILayout.LabelField(new GUIContent("Current recipe", "The surface type and mode currently being edited; saving the recipe does not regenerate its maps."), new GUIContent(AtlasSurfaceMapPresets.GetRecipeName(source, recipe)));
                                    if (usesAuthoredFloor)
                                        EditorGUILayout.HelpBox("Automatic preserves this atlas's authored floor recipe. Choose an explicit surface type to enable the detail and mask controls below.", MessageType.Info);
                                    using (new EditorGUI.DisabledScope(usesAuthoredFloor))
                                    {
                                        int previousMode = Mathf.Clamp((int)recipe.Mode, 0, ReliefModes.Length - 1);
                                        int mode = EditorGUILayout.Popup(new GUIContent("Detail mode", ReliefModeDescriptions[previousMode].tooltip), previousMode, ReliefModes);
                                        recipe.Mode = (AtlasReliefMode)mode;
                                        EditorGUILayout.HelpBox(ReliefModeDescriptions[mode].tooltip, MessageType.None);
                                        recipe.HeightOverride = (Texture2D)EditorGUILayout.ObjectField(new GUIContent("Height override (optional)", "Atlas-space grayscale height. Replaces height inferred from painted colors; source colors are unchanged."), recipe.HeightOverride, typeof(Texture2D), false, GUILayout.Height(EditorGUIUtility.singleLineHeight));

                                        bool shouldFollowColor = recipe.Mode != AtlasReliefMode.Generative || recipe.HeightOverride != null;
                                        bool shouldGenerateDetail = recipe.Mode != AtlasReliefMode.FollowColor;
                                        if (shouldFollowColor)
                                        {
                                            EditorGUILayout.LabelField("Painted or supplied height", EditorStyles.boldLabel);
                                            recipe.ColorStrength = EditorGUILayout.Slider(new GUIContent("Painted detail strength", "Contribution of detail derived from the color atlas, or from the optional height override."), recipe.ColorStrength, 0f, 3f);
                                            recipe.FeatureSize = EditorGUILayout.Slider(new GUIContent("Painted feature size", "Neighborhood size in pixels at a 512-pixel atlas. Larger values retain broader painted grooves; smaller values emphasize finer marks. This is not a grain direction."), recipe.FeatureSize, 2f, 32f);
                                        }
                                        if (shouldGenerateDetail)
                                        {
                                            EditorGUILayout.Space(4f);
                                            EditorGUILayout.LabelField("Synthetic detail", EditorStyles.boldLabel);
                                            recipe.GeneratedStrength = EditorGUILayout.Slider(new GUIContent("Synthetic detail strength", "Strength of procedural detail. It is independent of painted grain; use Follow color when synthetic marks are unwanted."), recipe.GeneratedStrength, 0f, 2f);
                                            recipe.GrainAngle = EditorGUILayout.Slider(new GUIContent("Synthetic grain angle", "Synthetic grain direction in atlas space, in degrees. It cannot automatically match differently rotated UV islands; use a generation mask or height override for exact control."), recipe.GrainAngle, -180f, 180f);
                                            recipe.GeneratedScale = EditorGUILayout.Slider(new GUIContent("Synthetic detail scale", "Scale of the added procedural surface pattern."), recipe.GeneratedScale, 0.25f, 4f);
                                            recipe.Seed = EditorGUILayout.IntField(new GUIContent("Synthetic detail seed", "The same seed and settings generate the same pattern."), recipe.Seed);
                                            recipe.GenerationMask = (Texture2D)EditorGUILayout.ObjectField(new GUIContent("Generation mask (optional)", "Atlas-space grayscale mask: white allows synthetic detail and black excludes it."), recipe.GenerationMask, typeof(Texture2D), false, GUILayout.Height(EditorGUIUtility.singleLineHeight));
                                            if (recipe.Mode == AtlasReliefMode.Hybrid)
                                                recipe.FillFlatAreasOnly = EditorGUILayout.Toggle(new GUIContent("Generate only in flat areas", "Attenuate synthetic detail where the color atlas already contains painted marks. A generation mask can restrict the result further."), recipe.FillFlatAreasOnly);
                                        }

                                        EditorGUILayout.Space(4f);
                                        EditorGUILayout.LabelField("Optional surface input maps", EditorStyles.boldLabel);
                                        recipe.MetalMask = (Texture2D)EditorGUILayout.ObjectField(new GUIContent("Metal mask", "Atlas-space mask: white is metal, black is non-metal. Mixed surfaces should use an authored mask."), recipe.MetalMask, typeof(Texture2D), false, GUILayout.Height(EditorGUIUtility.singleLineHeight));
                                        recipe.RoughnessOverride = (Texture2D)EditorGUILayout.ObjectField(new GUIContent("Roughness override", "Atlas-space roughness: white is rough, black is smooth."), recipe.RoughnessOverride, typeof(Texture2D), false, GUILayout.Height(EditorGUIUtility.singleLineHeight));
                                        recipe.WaterMask = (Texture2D)EditorGUILayout.ObjectField(new GUIContent("Water eligibility mask", "Atlas-space mask: white allows dampness, black excludes it. Generating or applying maps does not enable material wetness."), recipe.WaterMask, typeof(Texture2D), false, GUILayout.Height(EditorGUIUtility.singleLineHeight));
                                        if ((recipe.SurfaceKind == AtlasSurfaceKind.MixedMetal || recipe.SurfaceKind == AtlasSurfaceKind.Barrel) && recipe.MetalMask == null)
                                            EditorGUILayout.HelpBox("Add a metal mask to separate metal from painted or wooden surfaces. Unmasked new mixed recipes remain non-metallic.", MessageType.Info);
                                    }
                                    if (EditorGUI.EndChangeCheck())
                                        hasUnsavedRecipe = true;

                                    EditorGUILayout.Space(4f);
                                    EditorGUILayout.HelpBox(hasUnsavedRecipe ? "Unsaved recipe changes. They are saved before generation or changing atlas, and when this window closes after imports and compilation finish." : "Using the saved recipe or atlas defaults. Saving a recipe does not change generated textures.", MessageType.None);
                                    if (GUILayout.Button(new GUIContent("Save recipe for this atlas", "Save the displayed settings to the project recipe asset, without generating maps."), GUILayout.MinHeight(26f)))
                                        SaveCurrentRecipe(true, true);
                                    if (GUILayout.Button(new GUIContent("Reset recipe to atlas defaults", "Remove this atlas's saved recipe and restore its defaults. Generated maps stay unchanged until you generate again. Supports Undo."), GUILayout.MinHeight(26f)))
                                    {
                                        try
                                        {
                                            AtlasReliefProfiles.Reset(source);
                                            recipe = AtlasReliefProfiles.Get(source);
                                            recipeSource = source;
                                            hasUnsavedRecipe = false;
                                            status = "Reset the recipe for " + source.name + ". Generate maps to update its textures.";
                                            statusType = MessageType.Info;
                                        }
                                        catch (Exception exception)
                                        {
                                            status = "Recipe reset failed: " + exception.Message;
                                            statusType = MessageType.Error;
                                            Debug.LogException(exception);
                                        }
                                    }
                                    EditorGUILayout.LabelField("Recipe asset", AtlasReliefProfiles.AssetPath, EditorStyles.miniLabel);
                                }
                            }

                            EditorGUILayout.Space(6f);
                            EditorGUILayout.LabelField("Generate textures", EditorStyles.boldLabel);
                            using (new EditorGUI.DisabledScope(isBusy))
                            {
                                normalStrength = EditorGUILayout.Slider(new GUIContent("Normal generation strength", "Used for both individual and folder generation. Each atlas still uses its own saved recipe."), normalStrength, 0.1f, 3f);
                                using (new EditorGUI.DisabledScope(!isSupported))
                                {
                                    if (GUILayout.Button(new GUIContent("Generate maps for this atlas", "Save this atlas's recipe, then write or update its generated maps. Material assignment is a separate step."), GUILayout.MinHeight(28f)))
                                        GenerateMaps(false);
                                }
                            }
                        }
                    }

                    EditorGUILayout.Space(10f);
                    previewExpanded = EditorGUILayout.Foldout(previewExpanded, "2. Generated map preview", true, EditorStyles.foldoutHeader);
                    if (previewExpanded)
                    {
                        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                        {
                            EditorGUILayout.HelpBox("These are the last generated textures, not a live preview of recipe edits. Generate maps after changing a recipe to review the new result.", MessageType.None);
                            if (source == null)
                                EditorGUILayout.HelpBox("Choose a source atlas to inspect its color and generated maps.", MessageType.Info);
                            else if (normal == null || surface == null)
                                EditorGUILayout.HelpBox("No complete map set was found for this atlas. Generate maps in section 1 before assigning them to materials.", MessageType.Info);
                            RefreshPreviews();
                        }
                    }

                    EditorGUILayout.Space(10f);
                    materialsExpanded = EditorGUILayout.Foldout(materialsExpanded, "3. Material assignment, variants and batch actions", true, EditorStyles.foldoutHeader);
                    if (materialsExpanded)
                    {
                        using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                        {
                            EditorGUILayout.HelpBox("Assignment uses each material's own color atlas, including materials referenced by selected objects or prefabs. It keeps color, emission, wetness and other presentation settings.", MessageType.None);
                            using (new EditorGUI.DisabledScope(isBusy))
                            {
                                reliefStrength = EditorGUILayout.Slider(new GUIContent("Material relief strength", "Changes the assigned relief strength without regenerating textures. Always used for selected materials; folder assignment uses it only when Replace folder strengths is enabled."), reliefStrength, 0f, AtlasSurfaceMaps.MaximumReliefStrength);
                                surfaceStrength = EditorGUILayout.Slider(new GUIContent("Material surface strength", "Influence of atlas roughness, reflection and water masks, without regenerating textures. Always used for selected materials; optionally used for folder assignment."), surfaceStrength, 0f, 1f);
                                if (!hasSelectedMaterials)
                                    EditorGUILayout.HelpBox("Select compatible material assets, or objects or prefabs that reference them. For an older opaque shader, create a compatible variant below.", MessageType.Info);
                                using (new EditorGUI.DisabledScope(!hasSelectedMaterials))
                                {
                                    if (GUILayout.Button(new GUIContent("Apply maps to selected materials", "Assign each compatible selected material's existing maps and the two strengths above. Materials without generated maps are reported and skipped. Supports Undo."), GUILayout.MinHeight(28f)))
                                        ApplyMaps(false);
                                }

                                EditorGUILayout.Space(6f);
                                EditorGUILayout.LabelField("Independent material variant", EditorStyles.boldLabel);
                                EditorGUILayout.HelpBox("Create a separate compatible material from the first selected material. Opaque materials and stencil floors are supported; transparent and cutout shaders need a compatible implementation. Renderers are not reassigned automatically.", MessageType.None);
                                using (new EditorGUI.DisabledScope(!hasVariantMaterial))
                                {
                                    if (GUILayout.Button(new GUIContent("Create compatible material variant from selection...", "Choose an unused .mat path under Assets for an independent material. The source material and its renderer references stay unchanged. Supports Undo."), GUILayout.MinHeight(26f)))
                                        CreateVariant();
                                }
                                if (!hasVariantMaterial)
                                    EditorGUILayout.LabelField("Select a material, object or prefab to create a variant.", EditorStyles.wordWrappedMiniLabel);

                                EditorGUILayout.Space(6f);
                                EditorGUILayout.LabelField("Folder batch actions", EditorStyles.boldLabel);
                                materialScope = (DefaultAsset)EditorGUILayout.ObjectField(new GUIContent("Batch material folder", "An Assets folder. Compatible material assets are found recursively for batch generation and assignment."), materialScope, typeof(DefaultAsset), false);
                                string scopePath = AssetDatabase.GetAssetPath(materialScope);
                                bool hasScope = materialScope != null && AssetDatabase.IsValidFolder(scopePath) && (scopePath == "Assets" || scopePath.StartsWith("Assets/", StringComparison.Ordinal));
                                if (!hasScope)
                                    EditorGUILayout.HelpBox(materialScope == null ? "Choose a folder under Assets to enable both batch actions." : "The batch scope must be a folder inside Assets.", materialScope == null ? MessageType.Info : MessageType.Warning);
                                EditorGUILayout.HelpBox("Folder generation uses the normal strength in section 1 and each texture's own saved recipe. Current edits are saved only for the displayed atlas. Generation does not assign maps to materials.", MessageType.None);
                                using (new EditorGUI.DisabledScope(!hasScope))
                                {
                                    if (GUILayout.Button(new GUIContent("Generate maps for materials in folder", "Generate once per distinct supported color atlas used by compatible materials in the folder. Each atlas uses its own saved recipe."), GUILayout.MinHeight(26f)))
                                        GenerateMaps(true);
                                }

                                overrideAllMaterialStrengths = EditorGUILayout.Toggle(new GUIContent("Replace folder strengths", "Disabled: keep each material's existing relief and surface strengths. Enabled: replace those strengths with the two material sliders above. This option affects folder assignment only."), overrideAllMaterialStrengths);
                                EditorGUILayout.LabelField(overrideAllMaterialStrengths ? "Folder apply will replace both strengths on every matching material." : "Folder apply keeps each material's current strengths.", EditorStyles.wordWrappedMiniLabel);
                                using (new EditorGUI.DisabledScope(!hasScope))
                                {
                                    if (GUILayout.Button(new GUIContent("Apply maps to compatible materials in folder", "Assign existing maps to compatible materials in this folder. Missing maps are reported and skipped. Strengths are preserved unless Replace folder strengths is enabled. Supports Undo."), GUILayout.MinHeight(28f)))
                                        ApplyMaps(true);
                                }
                            }
                        }
                    }
                }
            }
            finally
            {
                EditorGUIUtility.labelWidth = previousLabelWidth;
            }
        }
        #endregion

        #region Public Methods
        [MenuItem("Tools/Path Machines/Materials/Atlas Surface Maps")]
        public static void Open()
        {
            GetWindow<AtlasSurfaceMapsWindow>("Atlas Surface Maps").Show();
        }
        #endregion

        private void GenerateMaps(bool allAtlases)
        {
            try
            {
                if (!SaveCurrentRecipe(false, true))
                    return;

                Texture2D[] sources = allAtlases ? GetScopedMaterials().Select(m => m.mainTexture as Texture2D).Where(AtlasSurfaceMaps.IsSupported).Distinct().ToArray() : new[] { source };
                int generated = 0;
                foreach (Texture2D atlas in sources)
                {
                    AtlasSurfaceMaps.Result maps = AtlasSurfaceMaps.GenerateTexture(atlas, normalStrength);
                    if (atlas == source)
                    {
                        normal = maps.Normal;
                        surface = maps.Surface;
                    }
                    ++generated;
                }
                if (source == null && sources.Length > 0)
                    ChangeSource(sources[0]);

                status = "Generated maps for " + generated + " atlas(es), using each atlas's own saved recipe. Apply them to materials when ready.";
                statusType = MessageType.Info;
                ClearPreview();
            }
            catch (Exception exception)
            {
                status = "Map generation failed: " + exception.Message;
                statusType = MessageType.Error;
                Debug.LogException(exception);
            }
        }

        private void ApplyMaps(bool allMaterials)
        {
            try
            {
                Material[] materials = allMaterials ? GetScopedMaterials() : GetSelectedMaterials();
                int changed = 0;
                int missing = 0;
                Undo.IncrementCurrentGroup();
                int undoGroup = Undo.GetCurrentGroup();
                Undo.SetCurrentGroupName("Apply atlas surface maps");
                foreach (Material material in materials)
                {
                    if (!IsSurfaceMaterial(material))
                        continue;
                    Texture2D atlas = material.GetTexture("_MainTex") as Texture2D;
                    if (!AtlasSurfaceMaps.TryGetMaps(atlas, out AtlasSurfaceMaps.Result maps))
                    {
                        ++missing;
                        continue;
                    }

                    float targetRelief = allMaterials && !overrideAllMaterialStrengths ? material.GetFloat("_AtlasReliefStrength") : reliefStrength;
                    float targetSurface = allMaterials && !overrideAllMaterialStrengths ? material.GetFloat("_AtlasSurfaceStrength") : surfaceStrength;
                    if (AtlasSurfaceMaps.ApplyToMaterial(material, maps, targetRelief, targetSurface))
                        ++changed;
                }
                Undo.CollapseUndoOperations(undoGroup);
                status = "Updated " + changed + " material(s)." + (missing > 0 ? " " + missing + " material(s) need maps generated first." : "");
                statusType = missing > 0 ? MessageType.Warning : MessageType.Info;
            }
            catch (Exception exception)
            {
                status = "Material assignment failed: " + exception.Message;
                statusType = MessageType.Error;
                Debug.LogException(exception);
            }
        }

        private void RefreshPreviews()
        {
            if (normal != null && normalPreviewSource != normal)
            {
                if (normalPreview != null)
                    DestroyImmediate(normalPreview);

                normalPreview = null;
                normalPreviewSource = normal;
                try
                {
                    normalPreview = LoadPreview(normal, "Atlas normal preview");
                }
                catch (Exception exception)
                {
                    status = "Normal preview unavailable: " + exception.Message;
                    statusType = MessageType.Warning;
                }
            }

            EditorGUILayout.BeginHorizontal();
            DrawPreview(source, "Color atlas");
            DrawPreview(normalPreview, "Atlas normal");
            EditorGUILayout.EndHorizontal();
            previewChannel = EditorGUILayout.Popup(new GUIContent("Surface preview channel", "Inspect the packed texture or one grayscale channel. This changes only the preview, not generated assets."), Mathf.Clamp(previewChannel, 0, PreviewChannels.Length - 1), PreviewChannels);
            EditorGUILayout.HelpBox("Packed surface map: R = height, G = roughness, B = specular / occlusion mask, A = water coverage. Height can follow painted marks or contain synthetic detail according to the saved recipe. Only map slots and their assignment strengths are changed; other material settings remain independent.", MessageType.None);

            if (surface != null && (previewSource != surface || cachedChannel != previewChannel))
            {
                ClearSurfacePreview();
                previewSource = surface;
                cachedChannel = previewChannel;
                if (previewChannel > 0)
                {
                    try
                    {
                        channelPreview = LoadPreview(surface, "Atlas surface channel preview");
                        Color32[] pixels = channelPreview.GetPixels32();
                        for (int i = 0; i < pixels.Length; i++)
                        {
                            Color32 pixel = pixels[i];
                            byte value = previewChannel == 1 ? pixel.r : previewChannel == 2 ? pixel.g : previewChannel == 3 ? pixel.b : pixel.a;
                            pixels[i] = new Color32(value, value, value, 255);
                        }

                        channelPreview.SetPixels32(pixels);
                        channelPreview.Apply(false, true);
                    }
                    catch (Exception exception)
                    {
                        if (channelPreview != null)
                            DestroyImmediate(channelPreview);

                        channelPreview = null;
                        status = "Channel preview unavailable: " + exception.Message;
                        statusType = MessageType.Warning;
                    }
                }
            }

            DrawPreview(previewChannel == 0 ? surface : channelPreview, "Atlas surface");
            using (new EditorGUI.DisabledScope(source == null))
            {
                if (GUILayout.Button("Ping source atlas"))
                    EditorGUIUtility.PingObject(source);
            }

            EditorGUILayout.BeginHorizontal();
            using (new EditorGUI.DisabledScope(normal == null))
            {
                if (GUILayout.Button("Ping normal map"))
                    EditorGUIUtility.PingObject(normal);
            }

            using (new EditorGUI.DisabledScope(surface == null))
            {
                if (GUILayout.Button("Ping surface map"))
                    EditorGUIUtility.PingObject(surface);
            }

            EditorGUILayout.EndHorizontal();
        }

        private void UseSelection()
        {
            Texture2D selectedSource = Selection.activeObject as Texture2D;
            Material selectedMaterial = Selection.activeObject as Material ?? GetSelectedMaterials().FirstOrDefault();
            if (selectedMaterial != null)
                selectedSource = selectedMaterial.mainTexture as Texture2D;

            if (Selection.activeObject is DefaultAsset && AssetDatabase.IsValidFolder(AssetDatabase.GetAssetPath(Selection.activeObject)))
                materialScope = Selection.activeObject as DefaultAsset;

            if (selectedSource != null)
            {
                ChangeSource(selectedSource);
                if (source == selectedSource && IsSurfaceMaterial(selectedMaterial))
                {
                    reliefStrength = selectedMaterial.GetFloat("_AtlasReliefStrength");
                    surfaceStrength = selectedMaterial.GetFloat("_AtlasSurfaceStrength");
                }
            }
        }

        private void ChangeSource(Texture2D value)
        {
            if (value != source && !SaveCurrentRecipe(false))
                return;

            bool shouldLoadRecipe = value != source || recipeSource != value || recipe == null;
            source = value;
            if (shouldLoadRecipe)
            {
                recipe = AtlasSurfaceMaps.IsSupported(source) ? AtlasReliefProfiles.Get(source) : null;
                recipeSource = source;
                hasUnsavedRecipe = false;
                normalStrength = recipe != null && AtlasSurfaceMapPresets.UsesAuthoredFloor(source, recipe) ? 1f : 1.6f;
                reliefStrength = 1f;
                surfaceStrength = 1f;
                foreach (Material material in GetSelectedMaterials())
                {
                    if (!IsSurfaceMaterial(material) || material.mainTexture != source)
                        continue;
                    reliefStrength = material.GetFloat("_AtlasReliefStrength");
                    surfaceStrength = material.GetFloat("_AtlasSurfaceStrength");
                    break;
                }
            }

            normal = null;
            surface = null;
            ClearPreview();
            if (AtlasSurfaceMaps.TryGetMaps(source, out AtlasSurfaceMaps.Result maps))
            {
                normal = maps.Normal;
                surface = maps.Surface;
            }
        }

        private bool SaveCurrentRecipe(bool showStatus, bool forceSave = false)
        {
            bool hasRecipe = source != null && recipeSource == source && recipe != null && AtlasSurfaceMaps.IsSupported(source);
            if (!hasRecipe || (!hasUnsavedRecipe && !forceSave))
                return true;

            bool isBusy = EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating;
            if (isBusy)
            {
                status = "The current atlas has unsaved recipe changes. Exit Play Mode and wait for imports to finish before saving or switching atlases.";
                statusType = MessageType.Warning;
                return false;
            }

            bool wasSaved = false;
            try
            {
                AtlasReliefProfiles.Save(source, recipe.Clone());
                hasUnsavedRecipe = false;
                wasSaved = true;
                if (showStatus)
                {
                    status = "Saved the recipe for " + source.name + ". Generate maps to update its textures.";
                    statusType = MessageType.Info;
                }
            }
            catch (Exception exception)
            {
                status = "Recipe save failed: " + exception.Message;
                statusType = MessageType.Error;
                Debug.LogException(exception);
            }

            return wasSaved;
        }

        private void ClearPreview()
        {
            if (normalPreview != null)
                DestroyImmediate(normalPreview);

            normalPreview = null;
            normalPreviewSource = null;
            ClearSurfacePreview();
        }

        private void ClearSurfacePreview()
        {
            if (channelPreview != null)
                DestroyImmediate(channelPreview);

            channelPreview = null;
            previewSource = null;
            cachedChannel = -1;
        }

        private static Texture2D LoadPreview(Texture2D texture, string previewName)
        {
            string projectFolder = Directory.GetParent(Application.dataPath).FullName;
            string texturePath = System.IO.Path.Combine(projectFolder, AssetDatabase.GetAssetPath(texture));
            byte[] imageData = File.ReadAllBytes(texturePath);
            Texture2D preview = new Texture2D(2, 2, TextureFormat.RGBA32, false, true) { name = previewName, hideFlags = HideFlags.HideAndDontSave };
            try
            {
                if (!preview.LoadImage(imageData))
                    throw new InvalidOperationException("The generated texture could not be read.");
            }
            catch
            {
                DestroyImmediate(preview);
                throw;
            }

            return preview;
        }

        private static void DrawPreview(Texture texture, string label)
        {
            EditorGUILayout.BeginVertical();
            EditorGUILayout.LabelField(label, EditorStyles.miniBoldLabel);
            Rect rect = GUILayoutUtility.GetRect(128f, 250f, 128f, 250f, GUILayout.ExpandWidth(true));
            EditorGUI.DrawRect(rect, new Color(0.12f, 0.12f, 0.12f));
            if (texture != null)
                GUI.DrawTexture(rect, texture, ScaleMode.ScaleToFit, false);
            else
                EditorGUI.LabelField(rect, "No texture available", EditorStyles.centeredGreyMiniLabel);

            EditorGUILayout.EndVertical();
        }

        private void CreateVariant()
        {
            Material selected = GetSelectedMaterials().FirstOrDefault();
            if (selected == null)
            {
                status = "Select a material, object or prefab with a color texture first.";
                statusType = MessageType.Warning;
                return;
            }
            string path = EditorUtility.SaveFilePanelInProject("Create atlas surface material variant", selected.name + "_Surface", "mat", "Choose where to save the independent material.");
            if (string.IsNullOrEmpty(path))
                return;
            try
            {
                Material variant = AtlasSurfaceMaps.CreateCompatibleVariant(selected, path);
                Selection.activeObject = variant;
                UseSelection();
                OnSelectionChange();
                status = "Created " + path + ". Assign this variant to the intended renderer when ready.";
                statusType = MessageType.Info;
            }
            catch (Exception exception)
            {
                status = "Variant creation failed: " + exception.Message;
                statusType = MessageType.Error;
                Debug.LogException(exception);
            }
        }

        private Material[] GetScopedMaterials()
        {
            string path = AssetDatabase.GetAssetPath(materialScope);
            if (materialScope == null || !AssetDatabase.IsValidFolder(path) || !(path == "Assets" || path.StartsWith("Assets/", StringComparison.Ordinal)))
                throw new InvalidOperationException("Select a material batch folder inside Assets first.");
            return AssetDatabase.FindAssets("t:Material", new[] { path }).Select(AssetDatabase.GUIDToAssetPath).Select(AssetDatabase.LoadAssetAtPath<Material>).Where(IsSurfaceMaterial).ToArray();
        }

        private static Material[] GetSelectedMaterials()
        {
            var materials = new HashSet<Material>();
            foreach (UnityEngine.Object selected in Selection.objects)
            {
                if (selected is Material material)
                    materials.Add(material);
                GameObject gameObject = selected as GameObject ?? (selected as Component)?.gameObject;
                if (gameObject == null)
                    continue;
                foreach (Renderer renderer in gameObject.GetComponentsInChildren<Renderer>(true))
                    foreach (Material shared in renderer.sharedMaterials)
                        if (shared != null) materials.Add(shared);
            }
            return materials.ToArray();
        }

        private static bool IsSurfaceMaterial(Material material) { return AtlasSurfaceMaps.IsEditable(material); }
    }
}
