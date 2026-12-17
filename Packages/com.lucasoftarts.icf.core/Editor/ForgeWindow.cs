// Copyright (c) 2026 Lucasoft Arts.
using System;
using System.Collections.Generic;
using System.IO;
using Random = UnityEngine.Random;
using UnityEditor;
using UnityEngine;

namespace LucasoftArts.InfiniteCharacterForge.EditorTools
{
    /// <summary>
    /// Authoring window: pick a role and optional appearance preset, browse seeds, edit parameters with live
    /// preview, equipment, animation preview, prefab/PNG export and custom race presets.
    /// </summary>
    public sealed class ForgeWindow : EditorWindow
    {
        private const int ThumbnailCount = 8;
        private static readonly string[] BackgroundNames =
        {
            "Dark",
            "Light",
            "Checker"
        };
        [SerializeField]
        private int _seed = 1;
        [SerializeField]
        private int _page;
        [SerializeField]
        private CharacterDefinition _definition;
        [SerializeField]
        private StyleProfileAsset _style;
        [SerializeField]
        private int _exportScale = 8;
        [SerializeField]
        private int _background;
        [SerializeField]
        private CharacterRace _race = CharacterRace.Human;
        /// <summary>The theme pack generating characters; null = the Core (race clothes and the stick).</summary>
        [SerializeReference]
        private ForgeThemeEditor _theme;
        /// <summary>The Mixed choice: Core generation, and the gear popups list every installed theme.</summary>
        [SerializeField]
        private bool _mixedGear;
        [SerializeField]
        private int _variant = -1;
        [SerializeField]
        private RacePresetAsset _customRace;
        private static readonly string[] EmissionViewNames = { "Color", "Emission Mask", "Glow" };
        /// <summary>0 = colour sprite, 1 = emission mask on black, 2 = colour with a simulated glow halo.</summary>
        [SerializeField] private int _emissionView;
        [SerializeField] private bool _exportEmission = true;
        [SerializeField] private bool _exportEmissionLayer = true;
        /// <summary>Core generation choices: stick, gear grade, prostheses, mutation, zombie stage and spirit.</summary>
        [SerializeField] private CoreOptions _options = new CoreOptions();
        private static readonly string[] SlotNames = { "Weapon", "Shield", "Headwear", "Armor", "Outfit", "Accessories", "Prosthetics" };
        private SerializedObject _serialized;
        private Texture2D _preview;
        private readonly Texture2D[] _thumbnails = new Texture2D[ThumbnailCount];
        private Texture2D _checker;
        private Vector2 _scroll;
        private bool _previewDirty = true;
        private bool _thumbnailsDirty = true;
        private int _styleDirtyCount = -1;
        private int _raceDirtyCount = -1;
        private RenderResult _lastRender;
        [SerializeField]
        private bool _animatePreview = true;
        [SerializeField]
        private ForgeAnimation _animation = ForgeAnimation.Idle;
        // Zombie section state.
        private int _zombieProgress;
        private int _zombieSeed = 1;
        private bool _dropGearWhenRisen;
        private bool _zombieStripDirty = true;
        private static readonly ZombieStage[] Stages = (ZombieStage[])Enum.GetValues(typeof(ZombieStage));
        private readonly Texture2D[] _zombieStrip = new Texture2D[7];
        [SerializeField]
        private bool _previewPlaying = true;
        [SerializeField]
        private int _frame;
        [SerializeField]
        private float _pixelsPerUnit = 16;
        private double _previewStart;
        [SerializeField]
        private float _previewZoom = 1.6f;
        /// <summary>The zoom of a Huge mech, kept apart: its frame is much bigger, so it starts at the whole frame and can go below 1.</summary>
        private float _mechZoom = 1f;
        [SerializeField]
        private bool _litPreview;
        [SerializeField] private bool _sizeReference = true;
        private PixelImage _sizeGhost;
        [SerializeField]
        private Material _previewMaterial;
        [SerializeField]
        private float _lightYaw = -35, _lightIntensity = 1.2f;
        [SerializeField]
        private bool _exportPreviewMaterial;
        private ForgeMaterialPreview _materialPreview;
        [SerializeField]
        private bool _suppliedMaterialPending;
        [SerializeField]
        private double _suppliedMaterialStarted;
        private string _suppliedMaterialError;
        [MenuItem("Window/2D Infinite Character Forge Core")]
        public static void Open()
        {
            var window = GetWindow<ForgeWindow>("2D Infinite Character Forge Core");
            window.minSize = new Vector2(360, 260);
            window.Show();
        }

        /// <summary>Opens the window on an existing definition (used by the PixelCharacterView inspector).</summary>
        public static void Edit(CharacterDefinition definition, int seed) => Edit(definition, seed, definition.race, null);
        /// <summary>Opens the window on an existing definition with the race selection used to generate it.</summary>
        public static void Edit(CharacterDefinition definition, int seed, CharacterRace race, RacePresetAsset customRace, StyleProfileAsset style = null)
        {
            Open();
            var window = GetWindow<ForgeWindow>("2D Infinite Character Forge Core");
            window._definition = definition.Clone();
            window._seed = seed;
            window._style = style;
            window._race = race;
            window._variant = -1;
            window._customRace = customRace;
            window._previewDirty = true;
            window._thumbnailsDirty = true;
            window.Repaint();
        }

        private void OnEnable()
        {
            if (_definition == null)
                _definition = CreateDefinition(_seed);
            _serialized = new SerializedObject(this);
            _previewDirty = true;
            _thumbnailsDirty = true;
            AssetDatabase.importPackageCompleted += OnSuppliedPackageCompleted;
            AssetDatabase.importPackageFailed += OnSuppliedPackageFailed;
            AssetDatabase.importPackageCancelled += OnSuppliedPackageCancelled;
            Undo.undoRedoPerformed += OnUndoRedo;
            EditorApplication.update += TickPreview;
            _previewStart = EditorApplication.timeSinceStartup;
        }

        private void OnDisable()
        {
            _materialPreview?.Dispose();
            _materialPreview = null;
            AssetDatabase.importPackageCompleted -= OnSuppliedPackageCompleted;
            AssetDatabase.importPackageFailed -= OnSuppliedPackageFailed;
            AssetDatabase.importPackageCancelled -= OnSuppliedPackageCancelled;
            EditorApplication.delayCall -= ResolveSuppliedMaterial;
            Undo.undoRedoPerformed -= OnUndoRedo;
            EditorApplication.update -= TickPreview;
            ForgeTextureUtility.DestroySafe(_preview);
            for (int i = 0; i < _thumbnails.Length; i++)
                ForgeTextureUtility.DestroySafe(_thumbnails[i]);
            for (int i = 0; i < _zombieStrip.Length; i++)
                ForgeTextureUtility.DestroySafe(_zombieStrip[i]);
            ForgeTextureUtility.DestroySafe(_checker);
        }

        private void BeginSuppliedMaterial()
        {
            _suppliedMaterialPending = true;
            _suppliedMaterialStarted = EditorApplication.timeSinceStartup;
            _suppliedMaterialError = null;
            try
            {
                if (!ForgeMaterialPreview.InstallSuppliedMaterial(out var material, out var error))
                    FailSuppliedMaterial(error);
                else if (material != null)
                    ApplySuppliedMaterial(material);
            }
            catch (System.Exception exception)
            {
                FailSuppliedMaterial("Could not import the supplied URP material: " + exception.Message);
            }
        }

        private void ApplySuppliedMaterial(Material material)
        {
            _previewMaterial = material;
            _suppliedMaterialPending = false;
            _suppliedMaterialError = null;
            _materialPreview?.Dispose();
            _materialPreview = null;
            Repaint();
        }

        private void ResolveSuppliedMaterial()
        {
            if (!_suppliedMaterialPending)
                return;
            var material = ForgeMaterialPreview.FindSuppliedMaterial();
            if (material != null)
                ApplySuppliedMaterial(material);
        }

        private static bool IsSuppliedPackage(string name) => System.IO.Path.GetFileNameWithoutExtension(name) == "ForgeURP";
        private void OnSuppliedPackageCompleted(string name)
        {
            if (_suppliedMaterialPending && IsSuppliedPackage(name))
            {
                EditorApplication.delayCall -= ResolveSuppliedMaterial;
                EditorApplication.delayCall += ResolveSuppliedMaterial;
            }
        }

        private void OnSuppliedPackageFailed(string name, string error)
        {
            if (_suppliedMaterialPending && IsSuppliedPackage(name))
                FailSuppliedMaterial("URP import failed: " + error);
        }

        private void OnSuppliedPackageCancelled(string name)
        {
            if (_suppliedMaterialPending && IsSuppliedPackage(name))
                FailSuppliedMaterial("URP import cancelled.");
        }

        private void FailSuppliedMaterial(string error)
        {
            _suppliedMaterialPending = false;
            _suppliedMaterialError = error;
            Repaint();
        }

        private void OnUndoRedo()
        {
            _previewDirty = true;
            Repaint();
        }

        private void OnInspectorUpdate()
        {
            if (_suppliedMaterialPending)
            {
                ResolveSuppliedMaterial();
                if (_suppliedMaterialPending && !EditorApplication.isUpdating && !EditorApplication.isCompiling && EditorApplication.timeSinceStartup - _suppliedMaterialStarted > 120)
                    FailSuppliedMaterial("The shader import did not produce the supplied material. Check the Unity Console and try again.");
            }

            // Re-render when the style or the custom race asset is edited in the Inspector.
            int count = _style != null ? EditorUtility.GetDirtyCount(_style) : 0;
            if (count != _styleDirtyCount)
            {
                _styleDirtyCount = count;
                _previewDirty = true;
                _thumbnailsDirty = true;
                Repaint();
            }

            int raceCount = _customRace != null ? EditorUtility.GetDirtyCount(_customRace) : 0;
            if (raceCount != _raceDirtyCount)
            {
                _raceDirtyCount = raceCount;
                _thumbnailsDirty = true;
                Repaint();
            }
        }

        /// <summary>The preset used for generating: the custom asset, a chosen variant, or null (= any variant of the race).</summary>
        private RacePreset SelectedPreset()
        {
            if (_customRace != null && _customRace.preset != null)
                return _customRace.preset;
            string[] names = RaceLibrary.VariantNames(_race);
            if (_variant >= 0 && _variant < names.Length)
                return RaceLibrary.Find(names[_variant]);
            return null;
        }

        private CharacterDefinition CreateDefinition(int seed)
        {
            if (_options == null) _options = new CoreOptions();
            if (_theme == null)
                return CharacterGenerator.Generate(SelectedPreset() ?? RaceLibrary.PickVariant(_race, seed), seed, _options);
            // A theme dresses its own character; the Core's undead layers still apply on top.
            var d = _theme.Generate(SelectedPreset(), _race, seed);
            if (_options.zombie != ZombieStage.None)
                Undeath.ApplyZombie(d, _options.zombie, seed, false);
            if (_options.spirit > 0)
                Undeath.ApplySpirit(d, _options.spirit, seed);
            return d;
        }

        private StyleProfile Profile => _style != null ? _style.profile : null;

        // Layout: the whole window scrolls when it is smaller than the minimum content size; inside it the
        // preview column and the parameter column scroll on their own, so a modest window stays usable.
        private const float MinContentWidth = 720f;
        private const float MinColumnHeight = 360f;
        private const float ScrollbarSize = 16f;
        private Vector2 _windowScroll;
        private Vector2 _previewScroll;
        private float _headerHeight = 84f;
        private float _actionsHeight = 72f;
        private float _contentWidth = MinContentWidth;

        /// <summary>Width of the preview column's contents (inside its own scroll view).</summary>
        private float PreviewWidth => Mathf.Max(120f, _contentWidth * 0.46f - ScrollbarSize - 6f);

        private void OnGUI()
        {
            if (_serialized == null || _serialized.targetObject != this)
                _serialized = new SerializedObject(this);
            if (_definition == null)
                _definition = CreateDefinition(_seed);

            // Decide the outer scroll bars from the previous frame's measured header and action heights.
            float minHeight = _headerHeight + MinColumnHeight + _actionsHeight + 8f;
            bool needsVertical = position.height < minHeight;
            bool needsHorizontal = position.width - (needsVertical ? ScrollbarSize : 0f) < MinContentWidth;
            if (!needsVertical && needsHorizontal)
                needsVertical = position.height - ScrollbarSize < minHeight;
            _contentWidth = Mathf.Max(MinContentWidth, position.width - (needsVertical ? ScrollbarSize : 0f));
            float viewHeight = position.height - (needsHorizontal ? ScrollbarSize : 0f);
            float columnHeight = Mathf.Max(MinColumnHeight, viewHeight - _headerHeight - _actionsHeight - 8f);

            _windowScroll = EditorGUILayout.BeginScrollView(_windowScroll, false, false);
            using (new EditorGUILayout.VerticalScope(GUILayout.Width(_contentWidth)))
            {
                DrawToolbar();
                DrawRaceBar();
                EditorGUILayout.Space(4);
                float header = GUILayoutUtility.GetLastRect().yMax;
                using (new EditorGUILayout.HorizontalScope(GUILayout.Height(columnHeight)))
                {
                    _previewScroll = EditorGUILayout.BeginScrollView(_previewScroll, false, false, GUILayout.Width(_contentWidth * 0.46f), GUILayout.Height(columnHeight));
                    using (new EditorGUILayout.VerticalScope(GUILayout.Width(PreviewWidth)))
                    {
                        DrawAnimationControls();
                        DrawPreview();
                        DrawThumbnails();
                    }
                    EditorGUILayout.EndScrollView();

                    using (new EditorGUILayout.VerticalScope())
                    {
                        DrawParameters(columnHeight);
                    }
                }

                EditorGUILayout.Space(4);
                float actionsTop = GUILayoutUtility.GetLastRect().yMax;
                DrawActions();
                float actionsBottom = GUILayoutUtility.GetLastRect().yMax;
                if (Event.current.type == EventType.Repaint)
                {
                    // Remember the measured heights; repaint once more if they changed so the columns fit exactly.
                    float measuredActions = actionsBottom - actionsTop + 4f;
                    if (header > 1f && Mathf.Abs(header - _headerHeight) > 0.5f) { _headerHeight = header; Repaint(); }
                    if (measuredActions > 1f && Mathf.Abs(measuredActions - _actionsHeight) > 0.5f) { _actionsHeight = measuredActions; Repaint(); }
                }
            }
            EditorGUILayout.EndScrollView();
        }

        // ---- Toolbar ------------------------------------------------------------------------------------------
        private void DrawToolbar()
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                EditorGUI.BeginChangeCheck();
                int seed = EditorGUILayout.IntField("Seed", _seed, GUILayout.Width(220));
                if (EditorGUI.EndChangeCheck())
                    _seed = seed;
                if (GUILayout.Button("Generate", EditorStyles.toolbarButton, GUILayout.Width(70)))
                    GenerateFrom(_seed);
                if (GUILayout.Button("◀", EditorStyles.toolbarButton, GUILayout.Width(24)))
                    GenerateFrom(_seed - 1);
                if (GUILayout.Button("▶", EditorStyles.toolbarButton, GUILayout.Width(24)))
                    GenerateFrom(_seed + 1);
                if (GUILayout.Button("Random", EditorStyles.toolbarButton, GUILayout.Width(60)))
                    GenerateFrom(Random.Range(0, int.MaxValue));
                GUILayout.FlexibleSpace();
                _background = GUILayout.Toolbar(_background, BackgroundNames, EditorStyles.toolbarButton, GUILayout.Width(180));
            }
        }

        private void DrawRaceBar()
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                if (_options == null) _options = new CoreOptions();
                var types = ForgeThemeEditor.Types;
                var themeNames = new string[types.Length + 2];
                themeNames[0] = "Core";
                int current = 0;
                for (int i = 0; i < types.Length; i++)
                {
                    var probe = (ForgeThemeEditor)Activator.CreateInstance(types[i]);
                    themeNames[i + 1] = probe.Name;
                    if (_theme != null && _theme.GetType() == types[i]) current = i + 1;
                }
                themeNames[types.Length + 1] = "Mixed";
                if (_theme == null && _mixedGear) current = types.Length + 1;
                GUILayout.Label(new GUIContent("Theme", "Core: race clothes and the stick, Core gear only. A theme pack dresses the character in its own roles and lists only its own gear. Mixed: Core generation, and every installed theme's gear can be picked."), GUILayout.Width(44));
                EditorGUI.BeginChangeCheck();
                int theme = EditorGUILayout.Popup(current, themeNames, EditorStyles.toolbarPopup, GUILayout.Width(120));
                if (EditorGUI.EndChangeCheck())
                {
                    Undo.RecordObject(this, "Change Theme");
                    _mixedGear = theme == types.Length + 1;
                    _theme = theme == 0 || _mixedGear ? null : (ForgeThemeEditor)Activator.CreateInstance(types[theme - 1]);
                    _thumbnailsDirty = true;
                    GenerateFrom(_seed, keepGear: false); // another theme's gear would not draw
                }

                if (_theme == null)
                {
                    EditorGUI.BeginChangeCheck();
                    bool stick = GUILayout.Toggle(_options.stick, new GUIContent("Stick", "Put the stick in the hand."), EditorStyles.toolbarButton, GUILayout.Width(44));
                    GUILayout.Label(new GUIContent("Grade", "Gear grade for generated characters: material, craft and condition of every slot."), GUILayout.Width(40));
                    int grade = EditorGUILayout.Popup(Mathf.Max(0, (int)_options.grade - 1), new[] { "Junk", "Frontier", "Standard", "Military", "Imperial", "Derelict", "Xenotech" }, EditorStyles.toolbarPopup, GUILayout.Width(80));
                    bool mixed = GUILayout.Toggle(_options.mixedQuality, new GUIContent("Mixed", "Each slot may land one grade above or below."), EditorStyles.toolbarButton, GUILayout.Width(48));
                    if (EditorGUI.EndChangeCheck())
                    {
                        Undo.RecordObject(this, "Change Generation Options");
                        _options.stick = stick;
                        _options.grade = (GearGrade)(grade + 1);
                        _options.mixedQuality = mixed;
                        _thumbnailsDirty = true;
                        GenerateFrom(_seed);
                        // The kept gear must still follow the Stick toggle.
                        var e = _definition.equipment;
                        if (stick) e.weapon = WeaponKind.Stick;
                        else if (e.weapon == WeaponKind.Stick) e.weapon = WeaponKind.None;
                    }
                }

                GUILayout.FlexibleSpace();
            }

            if (_theme != null && _theme.DrawGenerationBar())
            {
                Undo.RecordObject(this, "Change Generation Options");
                _thumbnailsDirty = true;
                GenerateFrom(_seed);
            }

            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                if (_theme == null)
                {
                    GUILayout.Label(new GUIContent("Prostheses", "How much of the body is replaced by prostheses."), GUILayout.Width(66));
                    EditorGUI.BeginChangeCheck();
                    int limbs = EditorGUILayout.Popup((int)_options.prosthetics, Enum.GetNames(typeof(ProstheticLevel)), EditorStyles.toolbarPopup, GUILayout.Width(80));
                    int mutation = DefaultPopup("Mutation", "Mutation layer for generated characters (any race). Race Default: mutants are mutated, the rest clean.", "Race Default", !_options.mutation.HasValue, _options.mutation.HasValue ? (int)_options.mutation.Value : 0, Enum.GetNames(typeof(MutationLevel)), 92);
                    if (EditorGUI.EndChangeCheck() || mutation != int.MinValue)
                    {
                        Undo.RecordObject(this, "Change Generation Options");
                        _options.prosthetics = (ProstheticLevel)limbs;
                        if (mutation != int.MinValue) _options.mutation = mutation < 0 ? (MutationLevel?)null : (MutationLevel)mutation;
                        _thumbnailsDirty = true;
                        GenerateFrom(_seed);
                    }
                }

                GUILayout.Label(new GUIContent("Zombie", "Zombie stage of generated characters (any organic race; machines never turn)."), GUILayout.Width(46));
                EditorGUI.BeginChangeCheck();
                int zombie = EditorGUILayout.Popup((int)_options.zombie, Enum.GetNames(typeof(ZombieStage)), EditorStyles.toolbarPopup, GUILayout.Width(80));
                GUILayout.Label(new GUIContent("Spirit", "0 solid; above 0 generated characters are their own ghosts (50+ the legs fade into a wisp)."), GUILayout.Width(36));
                int spirit = EditorGUILayout.IntSlider(_options.spirit, 0, 100, GUILayout.Width(150));
                if (EditorGUI.EndChangeCheck())
                {
                    Undo.RecordObject(this, "Change Generation Options");
                    _options.zombie = (ZombieStage)zombie;
                    _options.spirit = spirit;
                    _thumbnailsDirty = true;
                    GenerateFrom(_seed);
                }

                GUILayout.FlexibleSpace();
            }

            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                using (new EditorGUI.DisabledScope(_customRace != null))
                {
                    GUILayout.Label("Race", GUILayout.Width(34));
                    EditorGUI.BeginChangeCheck();
                    var race = (CharacterRace)EditorGUILayout.EnumPopup(_race, EditorStyles.toolbarPopup, GUILayout.Width(100));
                    if (EditorGUI.EndChangeCheck())
                    {
                        Undo.RecordObject(this, "Change Race");
                        _race = race;
                        _variant = -1;
                        _thumbnailsDirty = true;
                        GenerateFrom(_seed);
                    }

                    var names = RaceLibrary.VariantNames(_race);
                    var options = new string[names.Length + 1];
                    options[0] = "Any variant";
                    for (int i = 0; i < names.Length; i++)
                        options[i + 1] = names[i];
                    EditorGUI.BeginChangeCheck();
                    int selected = EditorGUILayout.Popup(_variant + 1, options, EditorStyles.toolbarPopup, GUILayout.Width(115)) - 1;
                    if (EditorGUI.EndChangeCheck())
                    {
                        Undo.RecordObject(this, "Change Race Variant");
                        _variant = selected;
                        _thumbnailsDirty = true;
                        GenerateFrom(_seed);
                    }
                }

                GUILayout.Label("Preset", GUILayout.Width(42));
                EditorGUI.BeginChangeCheck();
                _customRace = (RacePresetAsset)EditorGUILayout.ObjectField(_customRace, typeof(RacePresetAsset), false, GUILayout.Width(170));
                if (EditorGUI.EndChangeCheck())
                {
                    _thumbnailsDirty = true;
                    GenerateFrom(_seed);
                }

                if (GUILayout.Button(new GUIContent("Customize...", "Save a custom race appearance preset."), EditorStyles.toolbarButton, GUILayout.Width(80)))
                    CreateRaceAsset();
                GUILayout.FlexibleSpace();
            }
        }

        /// <summary>Toolbar popup with a default first entry (Role Default, Race Default). Returns int.MinValue when unchanged, -1 for the default.</summary>
        public static int DefaultPopup(string label, string tooltip, string defaultName, bool roleDefault, int value, string[] names, float width)
        {
            GUILayout.Label(new GUIContent(label, tooltip), GUILayout.Width(label.Length * 7 + 4));
            var options = new string[names.Length + 1];
            options[0] = defaultName;
            for (int i = 0; i < names.Length; i++) options[i + 1] = ObjectNames.NicifyVariableName(names[i]);
            EditorGUI.BeginChangeCheck();
            int chosen = EditorGUILayout.Popup(roleDefault ? 0 : value + 1, options, EditorStyles.toolbarPopup, GUILayout.Width(width)) - 1;
            return EditorGUI.EndChangeCheck() ? chosen : int.MinValue;
        }

        private void CreateRaceAsset()
        {
            RacePreset source = SelectedPreset() ?? RaceLibrary.Variants(_race)[0];
            string path = EditorUtility.SaveFilePanelInProject("Save race preset", SafeFileName(source.variantName), "asset", "Choose where to save the race preset. Edit it in the Inspector; the window uses it right away.");
            if (string.IsNullOrEmpty(path))
                return;
            var asset = CreateInstance<RacePresetAsset>();
            asset.preset = source.Clone();
            AssetDatabase.CreateAsset(asset, path);
            AssetDatabase.SaveAssets();
            _customRace = asset;
            _thumbnailsDirty = true;
            Selection.activeObject = asset;
            EditorGUIUtility.PingObject(asset);
        }

        /// <summary>A new character from <paramref name = "seed"/>; the camera direction (and the gear, unless told otherwise) carries over.</summary>
        private void GenerateFrom(int seed, bool keepGear = true)
        {
            Undo.RecordObject(this, "Generate Character");
            _seed = seed;
            var previous = _definition;
            _definition = CreateDefinition(seed);
            if (previous != null)
            {
                _definition.view = previous.view;
                _definition.facing = previous.facing;
                // A theme dresses its characters from its options (role, era, grade...): keeping the old gear would
                // make those options look dead. Only the Core keeps gear the user picked by hand.
                if (keepGear && _theme == null && previous.equipment != null)
                    _definition.equipment = previous.equipment.Clone();
            }
            _previewDirty = true;
            GUI.FocusControl(null);
        }

        // ---- Preview -----------------------------------------------------------------------------------------
        private void TickPreview()
        {
            if (!_animatePreview || !_previewPlaying)
                return;
            int count = ForgeAnimationInfo.FrameCount(_animation);
            double duration = ForgeAnimationInfo.FrameStart(_animation, count);
            double period = duration + (ForgeAnimationInfo.Loops(_animation) ? 0 : .4);
            int frame = ForgeAnimationInfo.FrameAt(_animation, (EditorApplication.timeSinceStartup - _previewStart) % period);
            if (frame == _frame)
                return;
            _frame = frame;
            _previewDirty = true;
            Repaint();
        }

        private void DrawAnimationControls()
        {
            EditorGUI.BeginChangeCheck();
            _animatePreview = EditorGUILayout.Toggle("Animation Preview", _animatePreview);
            var animations = ForgeAnimationInfo.All; // the Core's and every installed theme's slots
            int chosen = EditorGUILayout.Popup("Animation", Mathf.Max(0, animations.IndexOf(_animation)), ForgeAnimationInfo.AllNames);
            _animation = animations[Mathf.Clamp(chosen, 0, animations.Count - 1)];
            if (EditorGUI.EndChangeCheck())
            {
                _frame = 0;
                _previewStart = EditorApplication.timeSinceStartup;
                _previewDirty = true;
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Example Gear"))
                {
                    Undo.RecordObject(this, "Equip Character");
                    if (_theme != null)
                        _theme.ApplyExampleGear(_definition, _seed);
                    else
                        _definition.equipment.weapon = WeaponKind.Stick;
                    _previewDirty = true;
                }

                if (GUILayout.Button("Remove Gear"))
                {
                    Undo.RecordObject(this, "Unequip Character");
                    _definition.equipment = new EquipmentParameters();
                    _previewDirty = true;
                }
            }

            bool play = EditorGUILayout.Toggle("Play Preview", _previewPlaying);
            if (play != _previewPlaying)
            {
                _previewPlaying = play;
                _previewStart = EditorApplication.timeSinceStartup - ForgeAnimationInfo.FrameStart(_animation, _frame);
            }

            EditorGUI.BeginChangeCheck();
            _frame = EditorGUILayout.IntSlider("Frame", _frame, 0, ForgeAnimationInfo.FrameCount(_animation) - 1);
            if (EditorGUI.EndChangeCheck())
            {
                _previewPlaying = false;
                _previewDirty = true;
            }
        }

        private void DrawPreview()
        {
            if (_previewDirty || _preview == null)
            {
                _lastRender = _animatePreview ? CharacterAnimationRenderer.RenderFrame(_definition, _animation, _frame, Profile) : CharacterRenderer.RenderFull(_definition, Profile);
                PixelImage source = _emissionView == 1 ? MaskOnBlack(_lastRender.Emission) : _emissionView == 2 ? GlowPreview(_lastRender.Image, _lastRender.Emission) : _lastRender.Image;
                PixelImage previewImage = source;
                if (_lastRender != null)
                {
                    // Fixed framing across states; omit padding unused by every supported anatomy. A Huge mech (and its
                    // missiles, jets and ejecting pilot) needs its whole canvas.
                    bool huge = SizeClasses.Of(_definition) == SizeClass.Huge;
                    previewImage = huge ? new PixelImage(144, 112) : new PixelImage(80, 64);
                    int ax = huge ? 72 : 40, gy = huge ? 94 : 47;
                    if (_sizeReference && _emissionView == 0)
                        DrawSizeReference(previewImage, huge ? 8 : 0, gy - 47);
                    previewImage.Blit(source, ax - _lastRender.Rig.AnchorX, gy - _lastRender.Rig.Ground);
                }

                _preview = ForgeTextureUtility.ToTexture(previewImage, _preview);
                _previewDirty = false;
                _zombieStripDirty = true;
            }

            if (SizeClasses.Of(_definition) == SizeClass.Huge)
                _mechZoom = EditorGUILayout.Slider(new GUIContent("Preview Zoom", "A mech has its own zoom: 1 shows its whole frame."), _mechZoom, .5f, 2.5f);
            else
                _previewZoom = EditorGUILayout.Slider("Preview Zoom", _previewZoom, 1f, 2.5f);
            EditorGUI.BeginChangeCheck();
            _sizeReference = EditorGUILayout.Toggle(new GUIContent("Size Reference", "A standard human silhouette behind the character, at the same pixel size: shows how big a Large (power armour) character really is."), _sizeReference);
            if (EditorGUI.EndChangeCheck())
                _previewDirty = true;
            EditorGUI.BeginChangeCheck();
            _emissionView = GUILayout.Toolbar(_emissionView, EmissionViewNames);
            if (EditorGUI.EndChangeCheck())
                _previewDirty = true;
            if (_emissionView > 0 && _lastRender != null && !_lastRender.HasEmission)
                EditorGUILayout.HelpBox("Nothing is lit in this frame.", MessageType.None);
            bool lit = EditorGUILayout.Toggle("Lit Material Preview", _litPreview);
            if (lit != _litPreview)
            {
                _litPreview = lit;
                if (!lit)
                {
                    _materialPreview?.Dispose();
                    _materialPreview = null;
                }
            }

            if (_litPreview)
            {
                _previewMaterial = (Material)EditorGUILayout.ObjectField("Preview Material", _previewMaterial, typeof(Material), false);
                using (new EditorGUI.DisabledScope(_suppliedMaterialPending))
                    if (GUILayout.Button("Use Supplied URP Shader"))
                        BeginSuppliedMaterial();
                if (_suppliedMaterialPending)
                    EditorGUILayout.HelpBox("Importing the supplied URP material…", MessageType.Info);
                if (!string.IsNullOrEmpty(_suppliedMaterialError))
                    EditorGUILayout.HelpBox(_suppliedMaterialError, MessageType.Warning);
                if (_previewMaterial != null && (_previewMaterial.shader == null || !_previewMaterial.shader.isSupported))
                    EditorGUILayout.HelpBox("This material has no supported shader in the active render pipeline. Showing the pixel preview instead.", MessageType.Warning);
                _lightYaw = EditorGUILayout.Slider("Light Direction", _lightYaw, -180, 180);
                _lightIntensity = EditorGUILayout.Slider("Light Intensity", _lightIntensity, 0, 3);
                _exportPreviewMaterial = EditorGUILayout.Toggle("Use Material on Export", _exportPreviewMaterial);
                if (_previewMaterial == null)
                    EditorGUILayout.HelpBox("Choose a material or install the supplied URP shader. URP Forward/Universal Renderer is required for its 3D lighting and shadows.", MessageType.Info);
            }

            float size = Mathf.Max(64f, PreviewWidth - 4f);
            Rect area = GUILayoutUtility.GetRect(size, size, GUILayout.Width(size), GUILayout.Height(size));
            if (_litPreview && _previewMaterial != null && _previewMaterial.shader != null && _previewMaterial.shader.isSupported)
            {
                if (_materialPreview == null)
                    _materialPreview = new ForgeMaterialPreview();
                _materialPreview.Draw(area, _preview, _previewMaterial, Zoom, _lightYaw, _lightIntensity);
            }
            else
                DrawPixelImage(area, _preview, true);
            if (_lastRender != null && _lastRender.Clipped)
                EditorGUILayout.HelpBox("The character does not fit the style's canvas and is clipped. Increase the canvas size or reduce the body sizes.", MessageType.Warning);
        }

        private void DrawThumbnails()
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label("Browse seeds", EditorStyles.miniBoldLabel);
                GUILayout.FlexibleSpace();
                if (GUILayout.Button("◀", EditorStyles.miniButtonLeft, GUILayout.Width(26)))
                {
                    _page--;
                    _thumbnailsDirty = true;
                }

                GUILayout.Label((_page * ThumbnailCount) + " - " + (_page * ThumbnailCount + ThumbnailCount - 1), EditorStyles.miniLabel);
                if (GUILayout.Button("▶", EditorStyles.miniButtonRight, GUILayout.Width(26)))
                {
                    _page++;
                    _thumbnailsDirty = true;
                }
            }

            if (_thumbnailsDirty)
            {
                for (int i = 0; i < ThumbnailCount; i++)
                {
                    PixelImage image = CharacterRenderer.Render(CreateDefinition(ThumbnailSeed(i)), Profile);
                    _thumbnails[i] = ForgeTextureUtility.ToTexture(image, _thumbnails[i]);
                }

                _thumbnailsDirty = false;
            }

            float available = PreviewWidth - 4f;
            float cell = Mathf.Floor(available / 4f);
            for (int row = 0; row < 2; row++)
            {
                Rect line = GUILayoutUtility.GetRect(available, cell, GUILayout.ExpandWidth(false));
                for (int col = 0; col < 4; col++)
                {
                    int index = row * 4 + col;
                    var r = new Rect(line.x + col * cell, line.y, cell - 2f, cell - 2f);
                    DrawPixelImage(r, _thumbnails[index], false);
                    if (Event.current.type == EventType.MouseDown && r.Contains(Event.current.mousePosition))
                    {
                        GenerateFrom(ThumbnailSeed(index));
                        Event.current.Use();
                    }
                }
            }
        }

        private int ThumbnailSeed(int index) => _page * ThumbnailCount + index;
        private void DrawPixelImage(Rect area, Texture2D texture, bool frame)
        {
            if (texture == null)
                return;
            Color background = _background == 1 ? new Color(0.86f, 0.86f, 0.84f) : new Color(0.16f, 0.17f, 0.19f);
            if (_background == 2)
            {
                EnsureChecker();
                GUI.DrawTextureWithTexCoords(area, _checker, new Rect(0, 0, area.width / 16f, area.height / 16f));
            }
            else
            {
                EditorGUI.DrawRect(area, background);
            }

            // Integer zoom keeps every pixel the same size on screen.
            float zoom = Mathf.Max(1f, Mathf.Floor(Mathf.Min(area.width / texture.width, area.height / texture.height)));
            if (frame)
                zoom = Mathf.Max(1f, Mathf.Floor(zoom * Zoom));
            float w = texture.width * zoom, h = texture.height * zoom;
            var target = new Rect(Mathf.Round(area.x + (area.width - w) * 0.5f), Mathf.Round(area.y + (area.height - h) * 0.5f), w, h);
            GUI.BeginGroup(area);
            target.x -= area.x;
            target.y -= area.y;
            GUI.DrawTexture(target, texture, ScaleMode.StretchToFill, true);
            GUI.EndGroup();
            if (frame)
            {
                var border = new Color(0f, 0f, 0f, 0.35f);
                EditorGUI.DrawRect(new Rect(area.x, area.yMax - 1, area.width, 1), border);
            }
        }

        /// <summary>A translucent standard human (no frame) behind the preview character, feet on the same ground.</summary>
        private float Zoom => _definition != null && SizeClasses.Of(_definition) == SizeClass.Huge ? _mechZoom : _previewZoom;

        private void DrawSizeReference(PixelImage target, int ox, int oy)
        {
            if (_sizeGhost == null)
            {
                var human = CharacterGenerator.Generate(RaceLibrary.Find("Human"), 1);
                var render = CharacterRenderer.RenderFull(human);
                _sizeGhost = new PixelImage(80, 64);
                _sizeGhost.Blit(render.Image, 22 - render.Rig.AnchorX, 47 - render.Rig.Ground);
            }
            var ghost = _background == 1 ? new PixelColor(60, 66, 80, 70) : new PixelColor(200, 214, 235, 46);
            for (int y = 0; y < _sizeGhost.Height; y++)
                for (int x = 0; x < _sizeGhost.Width; x++)
                    if (_sizeGhost.Get(x, y).a != 0 && target.InBounds(x + ox, y + oy))
                        target.Set(x + ox, y + oy, ghost);
        }

        /// <summary>Emission mask composited on black, as a bloom pass would see it.</summary>
        private static PixelImage MaskOnBlack(PixelImage emission)
        {
            var image = new PixelImage(emission.Width, emission.Height);
            image.Clear(new PixelColor(0, 0, 0, 255));
            for (int i = 0; i < emission.Pixels.Length; i++)
                if (emission.Pixels[i].a != 0)
                    image.Pixels[i] = emission.Pixels[i];
            return image;
        }

        /// <summary>Editor-only approximation of bloom: lit pixels plus a soft one-pixel halo in empty space.</summary>
        private static PixelImage GlowPreview(PixelImage color, PixelImage emission)
        {
            var image = color.Clone();
            for (int y = 0; y < emission.Height; y++)
                for (int x = 0; x < emission.Width; x++)
                {
                    var e = emission.Get(x, y);
                    if (e.a == 0)
                        continue;
                    image.Set(x, y, new PixelColor((byte)Mathf.Min(255, e.r + 40), (byte)Mathf.Min(255, e.g + 40), (byte)Mathf.Min(255, e.b + 40), 255));
                    for (int dy = -1; dy <= 1; dy++)
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            if (color.Get(x + dx, y + dy).a != 0 || image.Get(x + dx, y + dy).a >= 90)
                                continue;
                            image.Set(x + dx, y + dy, new PixelColor(e.r, e.g, e.b, (byte)(dx == 0 || dy == 0 ? 90 : 50)));
                        }
                }
            return image;
        }

        private void EnsureChecker()
        {
            if (_checker != null)
                return;
            _checker = new Texture2D(2, 2, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Repeat,
                hideFlags = HideFlags.HideAndDontSave,
            };
            var a = new Color32(70, 72, 78, 255);
            var b = new Color32(86, 88, 94, 255);
            _checker.SetPixels32(new[] { a, b, b, a });
            _checker.Apply(false, false);
        }

        // ---- Parameters --------------------------------------------------------------------------------------
        private void DrawParameters(float height)
        {
            _scroll = EditorGUILayout.BeginScrollView(_scroll, false, false, GUILayout.Height(height));
            _serialized.Update();
            EditorGUI.BeginChangeCheck();
            _style = (StyleProfileAsset)EditorGUILayout.ObjectField(new GUIContent("Style Profile", "Empty = built-in pixel style"), _style, typeof(StyleProfileAsset), false);
            if (EditorGUI.EndChangeCheck())
            {
                _previewDirty = true;
                _thumbnailsDirty = true;
            }

            SerializedProperty definition = _serialized.FindProperty("_definition");
            EditorGUI.BeginChangeCheck();
            EditorGUILayout.PropertyField(definition.FindPropertyRelative("displayName"));
            using (new EditorGUI.DisabledScope(true))
            {
                EditorGUILayout.TextField(new GUIContent("Generated As", "Informational: the race preset that generated these parameters. The drawing uses only the parameters below."), _definition.variant + " (" + _definition.race + ")");
            }

            EditorGUILayout.PropertyField(definition.FindPropertyRelative("facing"));
            EditorGUILayout.PropertyField(definition.FindPropertyRelative("view"), new GUIContent("View", "Camera angle: 3/4 front (original art), front, 3/4 back or back."));
            if (!NoPerson)
                EditorGUILayout.PropertyField(definition.FindPropertyRelative("variationSeed"), new GUIContent("Variation Seed", "Seed for small details such as hair tufts and beard strands."));
            if (NoPerson)
            {
                // An animal without a rider: no person is drawn, so only the theme's own settings do anything.
                DrawThemes(definition);
            }
            else
            {
            DrawAnatomy(definition);
            DrawGroup(definition, "appearance", "Face & Hair");
            GearKindDrawer.Shown = ShownGear();
            try
            {
                using (new EditorGUI.DisabledScope(InShell))
                    DrawGroup(definition, "outfit", InShell ? "Base Outfit (inside the armour)" : "Base Outfit", InMech ? HiddenInMech : null);
                DrawGroup(definition, "equipment", InMech ? "Equipment (in a mech: the arms are its weapons)" : "Equipment (over outfit)", InMech ? HiddenInMech : null);
                DrawThemes(definition);
            }
            finally { GearKindDrawer.Shown = null; }
            DrawGroup(definition, "glow", "Lights & Glow");
            DrawQuality(definition);
            DrawProsthetics(definition);
            DrawMutations(definition);
            DrawZombie(definition);
            DrawSpirit(definition);
            }
            if (EditorGUI.EndChangeCheck())
            {
                _serialized.ApplyModifiedProperties();
                _definition.Clamp();
                foreach (var slot in GearQualitySet.Slots)
                    _definition.quality[slot].RefreshGrade();
                _serialized.Update();
                _previewDirty = true;
            }

            EditorGUILayout.EndScrollView();
        }

        /// <summary>True when the character is inside a power-armour shell (a Large body of fixed shape).</summary>
        private bool InShell => _definition != null && SizeClasses.Of(_definition) != SizeClass.Normal && SizeClasses.Of(_definition) != SizeClass.Huge; // a mech's pilot keeps their own body

        /// <summary>True when the character pilots a mech (Huge): the mech is drawn in place of its gear.</summary>
        private bool InMech => _definition != null && ForgeLayers.Frame(_definition) == ArmorFrame.Mech;

        /// <summary>True when no person is drawn (an animal without a rider).</summary>
        private bool NoPerson => _definition != null && ForgeLayers.HidesCharacter(_definition);

        /// <summary>What the cockpit does not show (only the pilot's head and chest do): locked while in a mech.</summary>
        private static readonly HashSet<string> HiddenInMech = new HashSet<string> { "shoes", "weapon", "shield", "cape", "gloves", "boots", "shoulderPads", "rightGear", "leftGear" };

        /// <summary>
        /// Anatomy. Inside power armour the shell has a fixed shape, so only the head fields (the occupant's head shows
        /// in the collar) can be edited; the body values are kept for when the armour comes off.
        /// </summary>
        private void DrawAnatomy(SerializedProperty definition)
        {
            SerializedProperty group = definition.FindPropertyRelative("anatomy");
            bool shell = InShell;
            group.isExpanded = EditorGUILayout.Foldout(group.isExpanded, shell ? "Anatomy (head only: inside power armour)" : "Anatomy", true, EditorStyles.foldoutHeader);
            if (!group.isExpanded)
                return;
            EditorGUI.indentLevel++;
            if (shell)
                EditorGUILayout.HelpBox("The character is inside a Large power-armour shell (about 1.5x a normal body, same pixel size). The shell's body does not change; the head shows in the collar (up to " + CharacterRig.MaxShellHeadWidth + " x " + CharacterRig.MaxShellHeadHeight + " px). Body values are kept for when the armour comes off.", MessageType.None);
            SerializedProperty child = group.Copy();
            SerializedProperty end = group.GetEndProperty();
            bool enterChildren = true;
            while (child.NextVisible(enterChildren) && !SerializedProperty.EqualContents(child, end))
            {
                bool head = child.name.StartsWith("head") || child.name == "eyeOffset";
                using (new EditorGUI.DisabledScope(shell && !head))
                    DrawThemeProperty(child);
                enterChildren = false;
            }

            EditorGUI.indentLevel--;
        }

        /// <summary>The assemblies whose gear the popups list: the Core, plus the chosen theme; null (all) for Mixed.</summary>
        private HashSet<string> ShownGear()
        {
            if (_mixedGear && _theme == null) return null;
            var shown = new HashSet<string> { typeof(WeaponKind).Assembly.GetName().Name };
            if (_theme != null) shown.Add(_theme.KindAssembly);
            return shown;
        }

        private static void DrawGroup(SerializedProperty definition, string field, string label, HashSet<string> locked = null)
        {
            SerializedProperty group = definition.FindPropertyRelative(field);
            group.isExpanded = EditorGUILayout.Foldout(group.isExpanded, label, true, EditorStyles.foldoutHeader);
            if (!group.isExpanded)
                return;
            EditorGUI.indentLevel++;
            SerializedProperty child = group.Copy();
            SerializedProperty end = group.GetEndProperty();
            bool enterChildren = true;
            while (child.NextVisible(enterChildren) && !SerializedProperty.EqualContents(child, end))
            {
                using (new EditorGUI.DisabledScope(locked != null && locked.Contains(child.name)))
                    DrawThemeProperty(child);
                enterChildren = false;
            }

            EditorGUI.indentLevel--;
        }

        /// <summary>Applies a change to the definition object outside the serialized property flow (buttons).</summary>
        private void Modify(string undo, Action<CharacterDefinition> change)
        {
            _serialized.ApplyModifiedProperties();
            Undo.RecordObject(this, undo);
            change(_definition);
            _definition.Clamp();
            _serialized.Update();
            _previewDirty = true;
            GUI.changed = true;
        }

        private void DrawQuality(SerializedProperty definition)
        {
            var group = definition.FindPropertyRelative("quality");
            group.isExpanded = EditorGUILayout.Foldout(group.isExpanded, "Gear Quality (Material, Craft, Condition)", true, EditorStyles.foldoutHeader);
            if (!group.isExpanded) return;
            EditorGUI.indentLevel++;
            EditorGUILayout.HelpBox("The same item at any quality: Material sets its colours and surface, Craft its construction (Jury-rigged lashings ... Fabricator clean edges), Condition its wear (grime, scorch marks, patches, tears, dents, chipped edges). A Grade sets all three; editing one makes the slot Custom. Theme paint (a faction) is blended with the material: re-apply it after changing grades.", MessageType.None);
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label("All slots", GUILayout.Width(EditorGUIUtility.labelWidth - 14));
                foreach (GearGrade g in Enum.GetValues(typeof(GearGrade)))
                    if (g != GearGrade.Custom)
                    if (GUILayout.Button(g.ToString(), EditorStyles.miniButton))
                        Modify("Set Gear Grade", d => d.quality.SetAll(g));
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.PropertyField(group.FindPropertyRelative("wearSeed"), new GUIContent("Wear Seed", "Moves where scorch marks, patches and damage sit without changing anything else."));
                if (GUILayout.Button("Reroll Wear", EditorStyles.miniButton, GUILayout.Width(90)))
                    Modify("Reroll Wear", d => d.quality.wearSeed = Random.Range(0, 9999));
            }
            for (int i = 0; i < GearQualitySet.Slots.Length; i++)
            {
                var slot = GearQualitySet.Slots[i];
                var q = group.FindPropertyRelative(SlotNames[i].ToLowerInvariant());
                var current = _definition.quality[slot];
                q.isExpanded = EditorGUILayout.Foldout(q.isExpanded, SlotNames[i] + ":  " + (current.grade == GearGrade.Custom ? "Custom" : current.grade.ToString()) + "  ·  " + GearMaterials.HardName(current.material) + ", " + current.craft + ", " + GearMaterials.ConditionName(current.condition), true);
                if (!q.isExpanded) continue;
                EditorGUI.indentLevel++;
                EditorGUI.BeginChangeCheck();
                var grade = (GearGrade)EditorGUILayout.EnumPopup("Grade", current.grade);
                if (EditorGUI.EndChangeCheck() && grade != GearGrade.Custom)
                    Modify("Set Slot Grade", d => d.quality[slot].SetGrade(grade));
                EditorGUILayout.PropertyField(q.FindPropertyRelative("material"), new GUIContent("Material", GearMaterials.HardName(current.material) + " / " + GearMaterials.SoftName(current.material)));
                EditorGUILayout.PropertyField(q.FindPropertyRelative("craft"));
                EditorGUILayout.PropertyField(q.FindPropertyRelative("condition"));
                var wear = q.FindPropertyRelative("wear");
                wear.intValue = Convert.ToInt32(EditorGUILayout.EnumFlagsField(new GUIContent("Wear Kinds", "Turn off a kind to keep, for example, a scorched but untorn suit."), (WearKinds)wear.intValue));
                EditorGUI.indentLevel--;
            }
            EditorGUI.indentLevel--;
        }

        /// <summary>The chosen theme's own section, then every theme layer the character carries (generic fields).</summary>
        private void DrawThemes(SerializedProperty definition)
        {
            var group = definition.FindPropertyRelative("themes");
            string label = _theme != null ? _theme.Name : "Theme Layers";
            group.isExpanded = EditorGUILayout.Foldout(group.isExpanded, label + (group.arraySize == 0 ? " (none)" : ""), true, EditorStyles.foldoutHeader);
            if (!group.isExpanded) return;
            EditorGUI.indentLevel++;
            _theme?.DrawSection(_definition, _seed, Modify);
            using (new EditorGUI.DisabledScope(true))
                EditorGUILayout.TextField(new GUIContent("Size Class", "Normal bodies, or Large inside an armour shell. Never a scale: a Large character has more pixels."), SizeClasses.Of(_definition) + (SizeClasses.Of(_definition) == SizeClass.Normal ? "" : " (x" + SizeClasses.Scale(SizeClasses.Of(_definition)).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + ")"));
            for (int i = 0; i < group.arraySize; i++)
            {
                var layer = group.GetArrayElementAtIndex(i);
                var data = layer.managedReferenceValue;
                if (data == null) continue;
                layer.isExpanded = EditorGUILayout.Foldout(layer.isExpanded, ObjectNames.NicifyVariableName(data.GetType().Name), true);
                if (!layer.isExpanded) continue;
                EditorGUI.indentLevel++;
                SerializedProperty child = layer.Copy();
                SerializedProperty end = layer.GetEndProperty();
                bool enterChildren = true;
                while (child.NextVisible(enterChildren) && !SerializedProperty.EqualContents(child, end))
                {
                    enterChildren = false;
                    EditorGUILayout.PropertyField(child, true);
                }
                EditorGUI.indentLevel--;
            }
            EditorGUI.indentLevel--;
        }

        private void DrawSpirit(SerializedProperty definition)
        {
            var group = definition.FindPropertyRelative("spirit");
            var h = _definition.spirit;
            group.isExpanded = EditorGUILayout.Foldout(group.isExpanded, "Spirit:  " + (h.IsSpectral ? "ghost " + h.spectral : "solid"), true, EditorStyles.foldoutHeader);
            if (!group.isExpanded) return;
            EditorGUI.indentLevel++;
            EditorGUILayout.HelpBox("Any character can be its own ghost, clothes and gear kept: translucent in the ghost light (Lights & Glow colour), floating with a slow bob over a pool of mist; from 50 on the legs fade into a wisp. Pair with a bloom post-process for the halo.", MessageType.None);
            EditorGUI.BeginChangeCheck();
            int spectral = EditorGUILayout.IntSlider(new GUIContent("Spectral", "0 solid ... 100 fully spectral. Sets wisp and floating and picks a ghost light."), h.spectral, 0, 100);
            if (EditorGUI.EndChangeCheck())
                Modify("Spirit", d => Undeath.ApplySpirit(d, spectral, _seed));
            EditorGUILayout.PropertyField(group.FindPropertyRelative("wisp"));
            EditorGUILayout.PropertyField(group.FindPropertyRelative("floating"));
            EditorGUI.indentLevel--;
        }

        private void DrawProsthetics(SerializedProperty definition)
        {
            var group = definition.FindPropertyRelative("prosthetics");
            group.isExpanded = EditorGUILayout.Foldout(group.isExpanded, "Prostheses", true, EditorStyles.foldoutHeader);
            if (!group.isExpanded) return;
            EditorGUI.indentLevel++;
            EditorGUILayout.HelpBox("A level rebuilds the prostheses from a random seed; edit single parts afterwards. Material, craft and condition come from the Prosthetics quality slot. Right is the weapon side; facing mirrors the artwork.", MessageType.None);
            using (new EditorGUILayout.HorizontalScope())
            {
                foreach (ProstheticLevel level in Enum.GetValues(typeof(ProstheticLevel)))
                    if (GUILayout.Button(level.ToString(), EditorStyles.miniButton))
                        Modify("Apply Prosthetic Level", d => CharacterGenerator.ApplyProsthetics(d, level, Random.Range(0, int.MaxValue)));
            }
            var separate = group.FindPropertyRelative("separateSides");
            bool wasSeparate = separate.boolValue;
            EditorGUILayout.PropertyField(separate, new GUIContent("Edit Sides Separately"));
            if (!wasSeparate && separate.boolValue) CopySide(group.FindPropertyRelative("right"), group.FindPropertyRelative("left"));
            EditorGUILayout.PropertyField(group.FindPropertyRelative("right"), new GUIContent(separate.boolValue ? "Right Side" : "Both Sides"), true);
            if (separate.boolValue)
            {
                EditorGUILayout.PropertyField(group.FindPropertyRelative("left"), true);
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button("Right -> Left")) CopySide(group.FindPropertyRelative("right"), group.FindPropertyRelative("left"));
                    if (GUILayout.Button("Left -> Right")) CopySide(group.FindPropertyRelative("left"), group.FindPropertyRelative("right"));
                }
            }
            EditorGUILayout.PropertyField(group.FindPropertyRelative("face"), new GUIContent("Face Plate"));
            EditorGUILayout.PropertyField(group.FindPropertyRelative("torso"), new GUIContent("Torso Brace", "Bolted plates show fully with the Exposed outfit; the spine brace shows through clothing."));
            EditorGUILayout.PropertyField(group.FindPropertyRelative("customColors"), new GUIContent("Custom Colours", "Off: colours come from the Prosthetics material."));
            if (group.FindPropertyRelative("customColors").boolValue)
            {
                EditorGUILayout.PropertyField(group.FindPropertyRelative("metalColor"));
                EditorGUILayout.PropertyField(group.FindPropertyRelative("jointColor"));
            }
            EditorGUI.indentLevel--;
        }

        private void DrawMutations(SerializedProperty definition)
        {
            var group = definition.FindPropertyRelative("mutations");
            group.isExpanded = EditorGUILayout.Foldout(group.isExpanded, "Mutations", true, EditorStyles.foldoutHeader);
            if (!group.isExpanded) return;
            EditorGUI.indentLevel++;
            EditorGUILayout.HelpBox("Works on any race: mutations are painted on the race's own body. A prosthetic arm replaces that side's mutant arm. Lesions are a pixel colour, not a light.", MessageType.None);
            using (new EditorGUILayout.HorizontalScope())
            {
                foreach (MutationLevel level in Enum.GetValues(typeof(MutationLevel)))
                    if (GUILayout.Button(level.ToString(), EditorStyles.miniButton))
                        Modify("Apply Mutation Level", d => CharacterGenerator.ApplyMutation(d, level, Random.Range(0, int.MaxValue)));
            }
            EditorGUILayout.PropertyField(group.FindPropertyRelative("skin"), new GUIContent("Skin"));
            var growths = group.FindPropertyRelative("growths");
            growths.intValue = Convert.ToInt32(EditorGUILayout.EnumFlagsField(new GUIContent("Growths"), (MutantGrowths)growths.intValue));
            EditorGUILayout.PropertyField(group.FindPropertyRelative("right"), new GUIContent("Right Side"), true);
            EditorGUILayout.PropertyField(group.FindPropertyRelative("left"), new GUIContent("Left Side"), true);
            EditorGUILayout.PropertyField(group.FindPropertyRelative("extraEyes"));
            EditorGUILayout.PropertyField(group.FindPropertyRelative("spines"));
            EditorGUILayout.PropertyField(group.FindPropertyRelative("hornStubs"));
            EditorGUILayout.PropertyField(group.FindPropertyRelative("hairLoss"));
            EditorGUILayout.PropertyField(group.FindPropertyRelative("fleshColor"));
            EditorGUILayout.PropertyField(group.FindPropertyRelative("lesionColor"));
            EditorGUI.indentLevel--;
        }

        // ---- Zombie layer -------------------------------------------------------------------------------------

        private void DrawZombie(SerializedProperty definition)
        {
            var group = definition.FindPropertyRelative("zombie");
            var z = _definition.zombie;
            group.isExpanded = EditorGUILayout.Foldout(group.isExpanded, "Zombie:  " + (z.Any ? z.stage + (z.stage == ZombieStage.None ? " (custom)" : "") : "alive"), true, EditorStyles.foldoutHeader);
            if (!group.isExpanded)
                return;
            EditorGUI.indentLevel++;
            if (!Undeath.CanTurn(_definition))
            {
                EditorGUILayout.HelpBox("Androids and droids are machines: they cannot turn. Give it an organic body first (a theme section).", MessageType.Info);
                EditorGUI.indentLevel--;
                return;
            }
            EditorGUILayout.HelpBox("Any organic character of any race, alien or in power armour can turn, step by step: Bitten, Turning (grey skin, veins, bloodshot eyes), Risen (clouded eyes, slack bloody mouth), Rotting (rot, torn cheek, hair coming out, clothes in shreds), Decayed (bare jaw, skull, ribs, empty sockets) and Skeleton (nothing but bone: the suit hangs in rags, armour plates, life support, helmets and weapons last). In power armour the head turns in the collar and the shell is battered. Armed dead keep their weapon; unarmed ones shamble. Preview Shamble, Lurch, Grab and Bite in the animation list.", MessageType.None);
            DrawZombieStrip();
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUI.BeginChangeCheck();
                int progress = EditorGUILayout.IntSlider(new GUIContent("Progress", "0 alive ... 100 a bare skeleton. Bitten 1-17, Turning 18-34, Risen 35-50, Rotting 51-67, Decayed 68-84, Skeleton 85-100. Keeps the variation seed, so the character turns gradually."), _zombieProgress, 0, 100);
                if (EditorGUI.EndChangeCheck())
                {
                    _zombieProgress = progress;
                    Modify("Zombie Progress", d => Undeath.SetZombieProgress(d, progress, _zombieSeed));
                }

                if (GUILayout.Button(new GUIContent("Reroll", "New wounds, eyes and corpse colour at the same progress."), EditorStyles.miniButton, GUILayout.Width(60)))
                {
                    _zombieSeed = Random.Range(0, 99999);
                    int p = _zombieProgress;
                    Modify("Reroll Zombie", d => Undeath.SetZombieProgress(d, p, _zombieSeed));
                }
            }

            _dropGearWhenRisen = EditorGUILayout.Toggle(new GUIContent("Drop Gear From Risen", "Stage buttons from Risen on take the weapon and shield away (the dead let go). Off: they keep it and their arms stay whole."), _dropGearWhenRisen);
            foreach (string name in new[] { "pallor", "rot", "blood", "veins", "sunkenEyes", "slackJaw", "hairLoss", "bandage", "rightEye", "leftEye", "skeletal", "remnants", "boneColor", "socketColor" })
                EditorGUILayout.PropertyField(group.FindPropertyRelative(name));
            var wounds = group.FindPropertyRelative("wounds");
            wounds.intValue = Convert.ToInt32(EditorGUILayout.EnumFlagsField(new GUIContent("Wounds"), (ZombieWounds)wounds.intValue));
            var bones = group.FindPropertyRelative("bones");
            bones.intValue = Convert.ToInt32(EditorGUILayout.EnumFlagsField(new GUIContent("Exposed Bone"), (ExposedBone)bones.intValue));
            EditorGUILayout.PropertyField(group.FindPropertyRelative("rightArm"), new GUIContent("Right Arm", "A stump cannot hold the weapon (power armour keeps both arms)."));
            EditorGUILayout.PropertyField(group.FindPropertyRelative("leftArm"), new GUIContent("Left Arm", "A stump cannot hold the shield (power armour keeps both arms)."));
            EditorGUILayout.PropertyField(group.FindPropertyRelative("gearDecay"), new GUIContent("Gear Decay", "Clothes rot with the body; headwear, armour, outfit and life support are drawn at a lower condition. The stored quality is unchanged."));
            using (new EditorGUILayout.HorizontalScope())
            {
                GUILayout.Label("Corpse colour", GUILayout.Width(EditorGUIUtility.labelWidth - 14));
                foreach (var preset in ZombieParameters.CorpsePresets)
                    if (ColourButton(preset))
                    {
                        var c = preset;
                        Modify("Set Corpse Colour", d => d.zombie.corpseColor = c);
                    }
            }

            EditorGUILayout.PropertyField(group.FindPropertyRelative("corpseColor"));
            EditorGUILayout.PropertyField(group.FindPropertyRelative("bloodColor"));
            EditorGUI.indentLevel--;
        }

        private void ApplyZombieStage(ZombieStage stage)
        {
            _zombieProgress = Infection.ProgressOf(stage);
            bool drop = _dropGearWhenRisen;
            Modify("Apply Zombie Stage", d => Undeath.ApplyZombie(d, stage, _zombieSeed, drop));
            if (stage >= ZombieStage.Risen && !Undeath.IsArmed(_definition) && !ForgeAnimationInfo.IsZombie(_animation))
                SwitchPreview(ForgeAnimation.Shamble);
            else if (stage == ZombieStage.None && ForgeAnimationInfo.IsZombie(_animation))
                SwitchPreview(ForgeAnimation.Idle);
        }

        private void SwitchPreview(ForgeAnimation animation)
        {
            _animation = animation;
            _frame = 0;
            _previewDirty = true;
        }

        private static bool ColourButton(PixelColor colour)
        {
            var previous = GUI.backgroundColor;
            GUI.backgroundColor = new Color(colour.r / 255f, colour.g / 255f, colour.b / 255f);
            bool clicked = GUILayout.Button(" ", EditorStyles.miniButton, GUILayout.Width(28));
            GUI.backgroundColor = previous;
            return clicked;
        }

        /// <summary>A row of thumbnails of the current character at each zombie stage. Click one to apply it.</summary>
        private void DrawZombieStrip()
        {
            if (_zombieStripDirty || _zombieStrip[0] == null)
            {
                for (int i = 0; i < _zombieStrip.Length; i++)
                {
                    var d = _definition.Clone();
                    Undeath.ApplyZombie(d, Stages[i], _zombieSeed, _dropGearWhenRisen);
                    _zombieStrip[i] = ForgeTextureUtility.ToTexture(CharacterRenderer.Render(d, Profile), _zombieStrip[i]);
                }

                _zombieStripDirty = false;
            }

            float available = Mathf.Max(200f, _contentWidth * 0.54f - 40f);
            float cell = Mathf.Clamp(Mathf.Floor(available / Stages.Length), 36f, 96f);
            Rect line = GUILayoutUtility.GetRect(cell * Stages.Length, cell + 14f, GUILayout.ExpandWidth(false));
            line.x += EditorGUI.indentLevel * 15f;
            for (int i = 0; i < Stages.Length; i++)
            {
                var r = new Rect(line.x + i * cell, line.y, cell - 2f, cell - 2f);
                DrawPixelImage(r, _zombieStrip[i], false);
                GUI.Label(new Rect(r.x, r.yMax, cell, 14f), Stages[i].ToString(), EditorStyles.centeredGreyMiniLabel);
                if (Event.current.type == EventType.MouseDown && r.Contains(Event.current.mousePosition))
                {
                    var stage = Stages[i];
                    Event.current.Use();
                    ApplyZombieStage(stage);
                }
            }
        }

        private static void CopySide(SerializedProperty source, SerializedProperty target)
        {
            foreach (string name in new[] { "arm", "leg", "eye" })
                target.FindPropertyRelative(name).intValue = source.FindPropertyRelative(name).intValue;
            foreach (string name in new[] { "coverArm", "coverLeg" })
                target.FindPropertyRelative(name).boolValue = source.FindPropertyRelative(name).boolValue;
            GUI.changed = true;
        }
        /// <summary>Gear kinds use GearKindDrawer, so theme gear shows by name.</summary>
        private static void DrawThemeProperty(SerializedProperty property) => EditorGUILayout.PropertyField(property, true);

        // ---- Actions -----------------------------------------------------------------------------------------
        private void DrawActions()
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                _pixelsPerUnit = Mathf.Max(0.01f, EditorGUILayout.FloatField("Pixels Per Unit", _pixelsPerUnit, GUILayout.Width(220)));
                _exportEmissionLayer = GUILayout.Toggle(_exportEmissionLayer, new GUIContent("Emission Layer", "Add a PixelCharacterEmission glow layer to exported prefabs."), GUILayout.Width(110));
                if (GUILayout.Button("Save Editable Prefab..."))
                    ForgePrefabExporter.Export(_definition, _style, _seed, _pixelsPerUnit, false, _customRace, _exportPreviewMaterial ? _previewMaterial : null, _exportEmissionLayer);
                if (GUILayout.Button("Bake Animated Prefab..."))
                    ForgePrefabExporter.Export(_definition, _style, _seed, _pixelsPerUnit, true, _customRace, _exportPreviewMaterial ? _previewMaterial : null, _exportEmissionLayer);
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                _exportScale = EditorGUILayout.IntSlider("Export Scale", _exportScale, 1, 16, GUILayout.Width(300));
                _exportEmission = GUILayout.Toggle(_exportEmission, new GUIContent("+ Emission", "Also write <name>_Emission.png next to the PNG."), GUILayout.Width(90));
                if (GUILayout.Button("Export PNG..."))
                    ExportPng();
                if (GUILayout.Button("Save Preset..."))
                    SavePreset();
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUI.BeginChangeCheck();
                var preset = (CharacterPresetAsset)EditorGUILayout.ObjectField("Load Preset", null, typeof(CharacterPresetAsset), false, GUILayout.Width(300));
                if (EditorGUI.EndChangeCheck() && preset != null && preset.definition != null)
                {
                    Undo.RecordObject(this, "Load Character Preset");
                    _definition = preset.definition.Clone();
                    _previewDirty = true;
                }

                using (new EditorGUI.DisabledScope(Selection.gameObjects.Length == 0))
                {
                    if (GUILayout.Button("Apply To Selected"))
                        ApplyToSelection();
                }

                if (GUILayout.Button("Create In Scene"))
                    CreateInScene();
            }
        }

        private void ExportPng()
        {
            string path = EditorUtility.SaveFilePanel("Export character PNG", "", SafeFileName(_definition.displayName) + ".png", "png");
            if (string.IsNullOrEmpty(path))
                return;
            RenderResult render = CharacterRenderer.RenderFull(_definition, Profile);
            File.WriteAllBytes(path, ForgeTextureUtility.EncodePng(render.Image, _exportScale));
            if (_exportEmission)
                File.WriteAllBytes(Path.Combine(Path.GetDirectoryName(path), Path.GetFileNameWithoutExtension(path) + "_Emission.png"), ForgeTextureUtility.EncodePng(render.Emission, _exportScale));
            if (path.StartsWith(Application.dataPath))
                AssetDatabase.Refresh();
            ReviewPrompt.Exported();
        }

        private void SavePreset()
        {
            string path = EditorUtility.SaveFilePanelInProject("Save character preset", SafeFileName(_definition.displayName), "asset", "Choose where to save the character preset.");
            if (string.IsNullOrEmpty(path))
                return;
            var asset = CreateInstance<CharacterPresetAsset>();
            asset.definition = _definition.Clone();
            AssetDatabase.CreateAsset(asset, path);
            AssetDatabase.SaveAssets();
            EditorGUIUtility.PingObject(asset);
            ReviewPrompt.Exported();
        }

        private void ApplyToSelection()
        {
            foreach (GameObject go in Selection.gameObjects)
            {
                var view = go.GetComponent<PixelCharacterView>();
                if (view == null)
                    continue;
                Undo.RecordObject(view, "Apply Pixel Character");
                view.seed = _seed;
                view.style = _style;
                view.pixelsPerUnit = _pixelsPerUnit;
                view.race = _race;
                view.role = CharacterRole.Commoner;
                view.options = (_options ?? new CoreOptions()).Clone();
                view.racePreset = _customRace;
                view.SetDefinition(_definition);
                _theme?.ApplyToView(view);
                EditorUtility.SetDirty(view);
            }
        }

        private void CreateInScene()
        {
            var go = new GameObject(_definition.displayName);
            Undo.RegisterCreatedObjectUndo(go, "Create Pixel Character");
            var view = go.AddComponent<PixelCharacterView>();
            view.seed = _seed;
            view.style = _style;
            view.race = _race;
            view.options = (_options ?? new CoreOptions()).Clone();
            view.racePreset = _customRace;
            view.pixelsPerUnit = _pixelsPerUnit;
            view.SetDefinition(_definition);
            _theme?.ApplyToView(view);
            go.AddComponent<PixelCharacterAnimator>();
            if (_exportEmissionLayer)
                go.AddComponent<PixelCharacterEmission>();
            Selection.activeGameObject = go;
        }

        private static string SafeFileName(string name)
        {
            if (string.IsNullOrEmpty(name))
                return "Character";
            foreach (char c in Path.GetInvalidFileNameChars())
                name = name.Replace(c, '_');
            return name;
        }
    }
}
