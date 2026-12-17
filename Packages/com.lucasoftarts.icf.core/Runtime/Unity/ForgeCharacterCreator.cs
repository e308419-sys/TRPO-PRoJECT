// Copyright (c) 2026 Lucasoft Arts.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace LucasoftArts.InfiniteCharacterForge
{
    /// <summary>
    /// In-game character creator: the kind of screen a player sees before a new game. A tabbed panel on the left
    /// (identity, look, gear), the character on a lit pedestal in the middle of the free space, turning (arrows, drag,
    /// Q/E) and animating. Every section can be switched off in <see cref = "features"/>; a hidden section is simply not
    /// drawn, and a tab with nothing left in it goes too. The character is always rebuilt as seed + race + the player's
    /// picks, so a pick survives a race or seed change until Randomize. Drawn with IMGUI, so it needs no UI package and
    /// no EventSystem; the backdrop is a few generated sprites behind the character.
    /// </summary>
    [AddComponentMenu("2D Infinite Character Forge/Samples/Character Creator")]
    public sealed class ForgeCharacterCreator : MonoBehaviour
    {
        /// <summary>One switch per panel section. Off: the section and its controls disappear.</summary>
        [Serializable]
        public sealed class Features
        {
            [Tooltip("Role picker (theme scenes only: the theme's roles, such as Knight or Ranger).")]
            public bool role = true;
            public bool race = true;
            [Tooltip("Seed field and the Randomize button.")]
            public bool seed = true;
            public bool skinColor = true;
            public bool hairStyle = true;
            [Tooltip("Hair and beard colour.")]
            public bool hairColor = true;
            public bool eyeColor = true;
            [Tooltip("Outfit style and its main colour.")]
            public bool outfit = true;
            public bool weapon = true;
            [Tooltip("Rotate arrows beside the character, drag to turn, Q/E.")]
            public bool direction = true;
            [Tooltip("Animation preview bar under the character.")]
            public bool animation = true;
            [Tooltip("The name field. The name banner above the stage stays (it is not a control).")]
            public bool characterName = true;
            [Tooltip("The Confirm button: raises Confirmed with the finished character.")]
            public bool confirm = true;
            [Tooltip("The Leave a Review button. Editor only: players of a built game never see it.")]
            public bool review = true;
        }

        public Features features = new Features();
        public string title = "CHARACTER CREATION";
        public string subtitle = "NEW GAME";
        [Tooltip("Empty: the Core alone (its races, outfits and the stick). A theme name, such as Fantasy: that theme's roles, outfits and weapons. The theme must be installed.")]
        public string theme = "";
        public CharacterRace race = CharacterRace.Human;
        public int seed = 1;
        [Tooltip("Animations offered in the preview bar.")]
        public ForgeAnimation[] previewAnimations = { ForgeAnimation.Idle, ForgeAnimation.Walk, ForgeAnimation.Run, ForgeAnimation.Attack, ForgeAnimation.Jump, ForgeAnimation.Celebrate, ForgeAnimation.Hurt };
        public Color accent = new Color(0.96f, 0.67f, 0.26f);
        [Tooltip("Share of the free stage height the character's canvas may fill. Snapped to whole pixels per texel.")]
        [Range(0.3f, 1f)]
        public float characterFill = 0.8f;
        [Tooltip("Empty: found in children, or created.")]
        public PixelCharacterView view;
        [Tooltip("Empty: the camera tagged MainCamera. It is framed so the character stands in the middle of the free space.")]
        public Camera stageCamera;

        /// <summary>Raised by the Confirm button with a copy of the finished character.</summary>
        public event Action<CharacterDefinition> Confirmed;

        public static readonly string[] SkinSwatches = { "#FFE0C4", "#F8C49C", "#E0A57A", "#C68642", "#8D5524", "#5C3A21", "#9BC27A", "#6FA08A", "#7FA6C9", "#B9B1C9" };
        public static readonly string[] HairSwatches = { "#1C1A1A", "#4A2E1F", "#8C402A", "#B5763A", "#E3C27A", "#F0EAD6", "#C2413A", "#3E6FB0", "#6B3FA0", "#4FA36B" };
        public static readonly string[] EyeSwatches = { "#446C7F", "#3B7A3B", "#6B4423", "#2A2A2A", "#8FB8DE", "#C99A3E", "#B03A3A", "#8E5BC2" };
        public static readonly string[] OutfitSwatches = { "#AA8D7C", "#333F4E", "#7A2E2E", "#2E5A3A", "#2F4F7F", "#5B3F6E", "#C9B48A", "#E8E4DA", "#3A3A3A", "#B5652B" };

        // Layout in a 1080-high virtual screen.
        private const float ReferenceHeight = 1080, Margin = 32, PanelWidth = 480, StageTop = 150, StageBottom = 140;
        private static readonly string[] TabNames = { "IDENTITY", "LOOK", "GEAR" };

        // The player's picks. Null: take what the seed gives.
        private PixelColor? _skin, _hair, _eyes, _outfitColor;
        private HairStyle? _hairStyle;
        private OutfitStyle? _outfitStyle;
        private WeaponKind? _weapon;
        private string _name;
        private int _direction = 1; // SE: a three-quarter view reads best on a creator screen
        private ForgeAnimation _animation = ForgeAnimation.Idle;
        private float _replayAt = -1;
        // Clicks only record a request; Update (or the next Layout pass) applies it, so controls never appear or vanish
        // within one IMGUI event.
        private bool _recompose, _randomize;
        private int _turn, _hairStep, _outfitStep, _weaponStep, _roleStep;
        // Theme mode: the theme, the role picked, and the outfits and weapons its generator actually uses.
        private CreatorTheme _theme;
        private int _role;
        private bool _racePicked; // theme mode starts on the role's own race until the player picks one
        private readonly List<OutfitStyle> _outfits = new List<OutfitStyle>();
        private readonly Dictionary<OutfitStyle, string> _outfitNames = new Dictionary<OutfitStyle, string>();
        private readonly List<WeaponKind> _weapons = new List<WeaponKind>();
        private int _tab, _pendingTab;
        private bool _dragging;
        private float _dragAccum;
        private string _seedText;
        private string _toast;
        private float _toastAt = -10;
        private Vector2 _scroll;
        private PixelCharacterAnimator _animator;
        private SpriteRenderer _renderer;
        private bool _skinShows, _hairStyleShows, _hairColorShows, _eyesShow, _outfitShows, _outfitColorShows, _weaponShows, _raceShows; // a control that would change no pixel is hidden
        private PixelColor[] _baseline;

        // Look.
        private readonly List<Texture2D> _textures = new List<Texture2D>();
        private readonly List<UnityEngine.Object> _stageObjects = new List<UnityEngine.Object>();
        private Color _styledAccent;
        private GUIStyle _panel, _card, _eyebrow, _title, _header, _value, _small, _button, _tabStyle, _tabOn, _field, _bigName, _toastStyle, _round, _primary, _eyebrow_center, _small_center;
        private Texture2D _roundTex, _ringTex;
        private Transform _backdrop, _pedestal, _beam;
        private SpriteRenderer _pedestalRenderer;
        private Transform[] _motes;
        private Vector3[] _moteSeeds;

        private void Start()
        {
            if (view == null) view = GetComponentInChildren<PixelCharacterView>();
            if (view == null)
            {
                var go = new GameObject("Character");
                go.SetActive(false);
                go.transform.SetParent(transform, false);
                go.AddComponent<SpriteRenderer>();
                view = go.AddComponent<PixelCharacterView>();
                go.AddComponent<PixelCharacterAnimator>();
                go.SetActive(true);
            }
            _renderer = view.GetComponent<SpriteRenderer>();
            _animator = view.GetComponent<PixelCharacterAnimator>();
            if (_animator == null) _animator = view.gameObject.AddComponent<PixelCharacterAnimator>();
            _animator.AnimationCompleted += OnAnimationCompleted;
            if (stageCamera == null) stageCamera = Camera.main;
            _seedText = seed.ToString();
            if (!string.IsNullOrEmpty(theme))
            {
                _theme = ForgeCreatorThemes.Find(theme);
                if (_theme == null) Debug.LogWarning("Character creator: theme \"" + theme + "\" is not installed; showing the Core alone.", this);
            }
            BuildOptions();
            BuildStage();
            Compose();
        }

        private void OnDestroy()
        {
            if (_animator != null) _animator.AnimationCompleted -= OnAnimationCompleted;
            foreach (var t in _textures) Destroy(t);
            foreach (var o in _stageObjects) if (o != null) Destroy(o);
        }

        /// <summary>The character as it stands (a copy).</summary>
        public CharacterDefinition Current => view != null ? view.definition.Clone() : null;

        /// <summary>Rebuilds the character from race and seed, then lays every pick of the player on top.</summary>
        public void Compose()
        {
            var d = Build(_racePicked || _theme == null ? race : (CharacterRace?)null);
            view.SetDefinition(d);
            _animator.restAnimation = Undeath.RestAnimation(d);
            _animator.Play(_animation, true);
            RefreshVisibility();
        }

        /// <summary>The character for this race (null: the role's own pick), seed and role, with every pick on top.</summary>
        private CharacterDefinition Build(CharacterRace? withRace)
        {
            CharacterDefinition d;
            if (_theme != null)
                d = _theme.Generate(_theme.Roles[_role], withRace, seed);
            else
            {
                view.race = withRace ?? race;
                view.racePreset = null;
                view.seed = seed;
                d = view.GenerateDefinition(seed);
            }
            if (_skin.HasValue) d.appearance.skinColor = _skin.Value;
            if (_hair.HasValue) d.appearance.hairColor = d.appearance.beardColor = _hair.Value;
            if (_eyes.HasValue) d.appearance.eyeColor = _eyes.Value;
            if (_hairStyle.HasValue) d.appearance.hairStyle = _hairStyle.Value;
            if (_outfitStyle.HasValue) d.outfit.style = _outfitStyle.Value;
            if (_outfitColor.HasValue) d.outfit.primaryColor = _outfitColor.Value;
            if (_weapon.HasValue) d.equipment.weapon = _weapon.Value;
            if (_name != null) d.displayName = _name;
            ViewPainter.Direction(_direction, out d.view, out d.facing);
            return d;
        }

        /// <summary>New seed, every pick forgotten except role, race and a typed name.</summary>
        public void Randomize()
        {
            seed = UnityEngine.Random.Range(1, 1000000);
            _seedText = seed.ToString();
            _skin = _hair = _eyes = _outfitColor = null;
            _hairStyle = null;
            _outfitStyle = null;
            _weapon = null;
            Compose();
        }

        /// <summary>
        /// The outfits and weapons on offer. Core alone: its own declared outfit styles and weapons. A theme: what its
        /// generator puts on its roles (sampled), so a Fantasy creator offers fantasy gear and nothing from other
        /// installed themes. Theme outfits have no enum names; they are named after the first role that wears them.
        /// </summary>
        private void BuildOptions()
        {
            _outfits.Clear();
            _outfitNames.Clear();
            _weapons.Clear();
            if (_theme == null)
            {
                foreach (OutfitStyle o in Enum.GetValues(typeof(OutfitStyle)))
                {
                    _outfits.Add(o);
                    _outfitNames[o] = CreatorTheme.Spaced(o.ToString());
                }
                foreach (WeaponKind w in ForgeCatalog.WeaponKinds)
                    if (Enum.IsDefined(typeof(WeaponKind), w)) _weapons.Add(w); // the Core's own: other installed themes register theirs here too
            }
            else
            {
                var count = new Dictionary<string, int>();
                for (int i = 0; i < _theme.Roles.Length; i++)
                    for (int s = 1; s <= 12; s++)
                    {
                        CharacterDefinition d;
                        try { d = _theme.Generate(_theme.Roles[i], null, s); }
                        catch (Exception) { continue; }
                        if (!_weapons.Contains(d.equipment.weapon)) _weapons.Add(d.equipment.weapon);
                        var o = d.outfit.style;
                        if (_outfitNames.ContainsKey(o)) continue;
                        _outfits.Add(o);
                        string label = Enum.IsDefined(typeof(OutfitStyle), o) ? CreatorTheme.Spaced(o.ToString()) : _theme.RoleNames[i] + " Outfit";
                        count.TryGetValue(label, out int n);
                        count[label] = ++n;
                        _outfitNames[o] = n > 1 ? label + " " + n : label;
                    }
                _outfits.Sort();
            }
            _weapons.Remove(WeaponKind.None);
            _weapons.Sort();
            _weapons.Insert(0, WeaponKind.None);
        }

        /// <summary>
        /// Some picks draw nothing for some characters or sides (no hair to colour, eyes from behind, no race choice in
        /// a humans-only theme). Render a probe for each and hide the section if no pixel moves. Re-run whenever the
        /// character or the side changes.
        /// </summary>
        private void RefreshVisibility()
        {
            var d = view.definition;
            _baseline = CharacterRenderer.Render(d).Pixels;
            PixelColor Other(PixelColor c) => new PixelColor((byte)(255 - c.r), (byte)(255 - c.g), (byte)(255 - c.b));
            _skinShows = Moves(p => p.appearance.skinColor = Other(p.appearance.skinColor));
            _hairStyleShows = Moves(p => p.appearance.hairStyle = p.appearance.hairStyle == HairStyle.Bald ? HairStyle.Long : HairStyle.Bald);
            _hairColorShows = Moves(p => p.appearance.hairColor = p.appearance.beardColor = Other(p.appearance.hairColor));
            _eyesShow = Moves(p => p.appearance.eyeColor = Other(p.appearance.eyeColor));
            _outfitColorShows = Moves(p => p.outfit.primaryColor = Other(p.outfit.primaryColor));
            _outfitShows = AnyNeighbourMoves(_outfits, d.outfit.style, (p, v) => p.outfit.style = v);
            _weaponShows = AnyNeighbourMoves(_weapons, d.equipment.weapon, (p, v) => p.equipment.weapon = v);
            _raceShows = _theme == null || Differs(Build(d.race == CharacterRace.Human ? CharacterRace.Elf : CharacterRace.Human));
        }

        /// <summary>True when the edit changes at least one pixel of the character as it stands now.</summary>
        private bool Moves(Action<CharacterDefinition> edit)
        {
            var probe = view.definition.Clone();
            edit(probe);
            return Differs(probe);
        }

        private bool Differs(CharacterDefinition probe)
        {
            var pixels = CharacterRenderer.Render(probe).Pixels;
            if (_baseline == null || pixels.Length != _baseline.Length) return true;
            for (int i = 0; i < pixels.Length; i++)
                if (pixels[i] != _baseline[i]) return true;
            return false;
        }

        // shortcut: probes only the two neighbours, so a list whose neighbours both draw alike reads as hidden; probe more if that shows up.
        private bool AnyNeighbourMoves<T>(List<T> options, T current, Action<CharacterDefinition, T> set)
        {
            if (options.Count < 2) return false;
            int i = Mathf.Max(0, options.IndexOf(current)), n = options.Count;
            return Moves(p => set(p, options[(i + 1) % n])) || Moves(p => set(p, options[(i + n - 1) % n]));
        }

        /// <summary>
        /// The next option in the step's direction that looks different (two outfits can draw alike on a small body),
        /// so an arrow press never does nothing. Current when no option differs.
        /// </summary>
        private T NextVisible<T>(IList<T> options, T current, int step, Action<CharacterDefinition, T> set)
        {
            int start = Mathf.Max(0, options.IndexOf(current));
            for (int k = 1; k < options.Count; k++)
            {
                var candidate = options[((start + step * k) % options.Count + options.Count) % options.Count];
                if (Moves(p => set(p, candidate))) return candidate;
            }
            return current;
        }

        private void ApplySteps()
        {
            var d = view.definition;
            if (_hairStep != 0) _hairStyle = NextVisible((HairStyle[])Enum.GetValues(typeof(HairStyle)), d.appearance.hairStyle, _hairStep, (p, v) => p.appearance.hairStyle = v);
            if (_outfitStep != 0) _outfitStyle = NextVisible(_outfits, d.outfit.style, _outfitStep, (p, v) => p.outfit.style = v);
            if (_weaponStep != 0) _weapon = NextVisible(_weapons, d.equipment.weapon, _weaponStep, (p, v) => p.equipment.weapon = v);
            if (_roleStep != 0 && _theme != null) _role = ((_role + _roleStep) % _theme.Roles.Length + _theme.Roles.Length) % _theme.Roles.Length;
            _recompose |= _hairStep != 0 || _outfitStep != 0 || _weaponStep != 0 || _roleStep != 0;
            _hairStep = _outfitStep = _weaponStep = _roleStep = 0;
        }

        private void OnAnimationCompleted(ForgeAnimation finished)
        {
            // A one-shot falls back to rest; replay it after a beat so the picked preview keeps showing.
            if (finished == _animation) _replayAt = Time.time + 0.6f;
        }

        private void Update()
        {
            ApplySteps();
            if (_randomize) Randomize();
            else if (_recompose) Compose();
            _randomize = _recompose = false;
            if (_turn != 0)
            {
                _direction = ((_direction + _turn) % 6 + 6) % 6;
                _turn = 0;
                _animator.SetDirection(_direction);
                RefreshVisibility();
            }
            if (_replayAt >= 0 && Time.time >= _replayAt)
            {
                _replayAt = -1;
                _animator.Play(_animation, true);
            }
        }

        // ---------------------------------------------------------------- Stage

        /// <summary>The free space right of the panel, between the name banner and the animation bar (virtual px).</summary>
        private Rect StageRect(float width)
        {
            float left = PanelWidth + Margin * 2;
            if (width - left < 320) left = Margin; // too narrow for a side panel: use the whole screen
            return Rect.MinMaxRect(left, StageTop, width - Margin, ReferenceHeight - StageBottom);
        }

        private void LateUpdate()
        {
            if (stageCamera == null || _renderer == null || _renderer.sprite == null) return;
            float scale = Screen.height / ReferenceHeight;
            var stage = StageRect(Screen.width / scale);

            // Whole screen pixels per texel keep the pixel art crisp; the canvas fills characterFill of the stage height.
            var sprite = _renderer.sprite;
            float texels = Mathf.Max(1, sprite.rect.height);
            int pxPerTexel = Mathf.Max(1, Mathf.FloorToInt(stage.height * scale * characterFill / texels));
            float unitsPerPx = 1f / (sprite.pixelsPerUnit * pxPerTexel);
            stageCamera.orthographic = true;
            stageCamera.orthographicSize = Screen.height * unitsPerPx * 0.5f;

            // Put the canvas centre on the stage centre.
            Vector3 c = _renderer.bounds.center;
            float sx = stage.center.x * scale, sy = Screen.height - stage.center.y * scale;
            stageCamera.transform.position = new Vector3(c.x - (sx - Screen.width * 0.5f) * unitsPerPx, c.y - (sy - Screen.height * 0.5f) * unitsPerPx, stageCamera.transform.position.z);
            UpdateStage(c, unitsPerPx, _renderer.bounds.size);
        }

        private void BuildStage()
        {
            if (stageCamera != null)
            {
                stageCamera.clearFlags = CameraClearFlags.SolidColor;
                stageCamera.backgroundColor = new Color(0.035f, 0.04f, 0.06f);
            }
            int order = _renderer.sortingOrder;
            _backdrop = StageSprite("Backdrop", RadialTex(128, new Color(0.17f, 0.19f, 0.26f), new Color(0.035f, 0.04f, 0.06f)), order - 30).transform;
            _beam = StageSprite("Light", BeamTex(), order - 20).transform;
            var pedestal = StageSprite("Pedestal", PedestalTex(), order - 10);
            _pedestal = pedestal.transform;
            _pedestalRenderer = pedestal;
            var moteTex = RadialTex(16, Color.white, new Color(1, 1, 1, 0));
            _motes = new Transform[18];
            _moteSeeds = new Vector3[_motes.Length];
            var rng = new System.Random(7);
            for (int i = 0; i < _motes.Length; i++)
            {
                _motes[i] = StageSprite("Mote", moteTex, order - 15).transform;
                _moteSeeds[i] = new Vector3((float)rng.NextDouble() * 2 - 1, (float)rng.NextDouble(), 0.3f + (float)rng.NextDouble());
            }
        }

        private SpriteRenderer StageSprite(string name, Texture2D tex, int order)
        {
            var go = new GameObject(name) { hideFlags = HideFlags.DontSave };
            go.transform.SetParent(transform, false);
            var r = go.AddComponent<SpriteRenderer>();
            var s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), tex.width);
            r.sprite = s;
            r.sortingLayerID = _renderer.sortingLayerID;
            r.sortingOrder = order;
            _stageObjects.Add(go);
            _stageObjects.Add(s);
            return r;
        }

        /// <summary>Backdrop glow centred on the character, a soft light from above, a lit pedestal and drifting motes.</summary>
        private void UpdateStage(Vector3 centre, float unitsPerPx, Vector3 size)
        {
            if (_backdrop == null) return;
            float viewSpan = Mathf.Max(Screen.width, Screen.height) * unitsPerPx;
            _backdrop.position = new Vector3(centre.x, centre.y, 1);
            _backdrop.localScale = Vector3.one * viewSpan * 1.6f;
            Vector3 feet = view.transform.position;
            float w = Mathf.Max(size.x, 1f);
            _pedestal.position = new Vector3(feet.x, feet.y, 0.5f);
            _pedestal.localScale = new Vector3(w * 0.85f, w * 0.24f, 1);
            _pedestalRenderer.color = Color.Lerp(Color.white, accent, 0.6f);
            _beam.position = new Vector3(feet.x, feet.y + size.y * 0.75f, 0.6f);
            _beam.localScale = new Vector3(w * 1.1f, size.y * 1.6f, 1);
            float t = Time.time;
            for (int i = 0; i < _motes.Length; i++)
            {
                var s = _moteSeeds[i];
                float rise = Mathf.Repeat(s.y + t * 0.05f * s.z, 1f);
                _motes[i].position = new Vector3(feet.x + s.x * w * 0.7f + Mathf.Sin(t * s.z + i) * w * 0.05f, feet.y + rise * size.y * 1.3f, 0.55f);
                _motes[i].localScale = Vector3.one * w * 0.035f * s.z;
                var r = _motes[i].GetComponent<SpriteRenderer>();
                var col = Color.Lerp(Color.white, accent, 0.5f);
                col.a = Mathf.Sin(rise * Mathf.PI) * 0.5f;
                r.color = col;
            }
        }

        // ---------------------------------------------------------------- UI

        private void OnGUI()
        {
            if (view == null || _animator == null) return;
            EnsureStyles();
            var e = Event.current;
            if (e.type == EventType.Layout) _tab = _pendingTab;
            float scale = Screen.height / ReferenceHeight;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            float width = Screen.width / scale;
            var stage = StageRect(width);
            var d = view.definition;

            DrawStageHeader(stage, d);
            DrawStageControls(stage);
            DrawPanel(d);
            DrawToast(stage);
            HandleTurnInput(stage, e);
        }

        private void DrawPanel(CharacterDefinition d)
        {
            var panel = new Rect(Margin, Margin, PanelWidth, ReferenceHeight - Margin * 2);
            GUI.Box(panel, GUIContent.none, _panel);

            GUILayout.BeginArea(new Rect(panel.x + 28, panel.y + 26, panel.width - 56, panel.height - 52));
            GUILayout.Label(_theme != null ? _theme.Name.ToUpperInvariant() + "  ·  " + subtitle : subtitle, _eyebrow);
            GUILayout.Label(title, _title);
            GUILayout.Space(12);
            var bar = GUILayoutUtility.GetRect(56, 3, GUILayout.Height(3));
            DrawRect(new Rect(bar.x, bar.y, 56, 3), accent);
            GUILayout.Space(20);

            var tabs = VisibleTabs();
            if (tabs.Count > 1)
            {
                GUILayout.BeginHorizontal();
                foreach (int t in tabs)
                    if (GUILayout.Button(TabNames[t], t == _tab ? _tabOn : _tabStyle, GUILayout.Height(44))) _pendingTab = t;
                GUILayout.EndHorizontal();
                GUILayout.Space(8);
            }
            if (!tabs.Contains(_tab) && tabs.Count > 0 && Event.current.type == EventType.Layout) _tab = _pendingTab = tabs[0];

            _scroll = GUILayout.BeginScrollView(_scroll, GUIStyle.none, GUIStyle.none);
            if (_tab == 0) DrawIdentity(d);
            else if (_tab == 1) DrawLook(d);
            else DrawGear(d);
            GUILayout.EndScrollView();

            bool randomize = features.seed, confirm = features.confirm;
            if (randomize || confirm)
            {
                GUILayout.Space(14);
                GUILayout.BeginHorizontal();
                if (randomize && GUILayout.Button("RANDOMIZE", _button, GUILayout.Height(60), confirm ? GUILayout.Width(170) : GUILayout.ExpandWidth(true))) _randomize = true;
                if (confirm && GUILayout.Button("CONFIRM", _primary, GUILayout.Height(60))) Confirm();
                GUILayout.EndHorizontal();
            }

#if UNITY_EDITOR
            if (features.review)
            {
                GUILayout.Space(8);
                if (GUILayout.Button("★★★★★   LEAVE A REVIEW", _tabOn, GUILayout.Height(44))) Application.OpenURL(ForgeReview.Url(theme));
            }
#endif
            GUILayout.EndArea();
        }


        // What each section shows right now: its switch, and for picks the probe that it would change a pixel.
        private bool ShowRole => features.role && _theme != null && _theme.Roles.Length > 1;
        private bool ShowRace => features.race && _raceShows;
        private bool ShowSkin => features.skinColor && _skinShows;
        private bool ShowHairStyle => features.hairStyle && _hairStyleShows;
        private bool ShowHairColor => features.hairColor && _hairColorShows;
        private bool ShowEyes => features.eyeColor && _eyesShow;
        private bool ShowOutfit => features.outfit && _outfitShows;
        private bool ShowOutfitColor => features.outfit && _outfitColorShows;
        private bool ShowWeapon => features.weapon && _weaponShows;

        private List<int> VisibleTabs()
        {
            var list = new List<int>(3);
            if (features.characterName || ShowRole || ShowRace || features.seed) list.Add(0);
            if (ShowSkin || ShowHairStyle || ShowHairColor || ShowEyes) list.Add(1);
            if (ShowOutfit || ShowOutfitColor || ShowWeapon) list.Add(2);
            return list;
        }

        private void DrawIdentity(CharacterDefinition d)
        {
            if (features.characterName)
            {
                Header("NAME");
                string typed = GUILayout.TextField(d.displayName ?? "", 40, _field, GUILayout.Height(50));
                if (typed != d.displayName)
                {
                    _name = typed;
                    d.displayName = typed; // the name is not drawn on the sprite: no rebuild needed
                }
            }
            if (ShowRole)
            {
                Header("ROLE");
                if (Cycle(_theme.RoleNames[_role], _role, _theme.Roles.Length, out int step)) _roleStep = step;
            }
            if (ShowRace)
            {
                Header("RACE");
                var races = (CharacterRace[])Enum.GetValues(typeof(CharacterRace));
                var names = Array.ConvertAll(races, r => r.ToString().ToUpperInvariant());
                int shown = Array.IndexOf(races, d.race);
                int pick = Grid(shown, names, 2);
                if (pick != shown) { race = races[pick]; _racePicked = true; _recompose = true; }
            }
            if (features.seed)
            {
                Header("SEED");
                string text = GUILayout.TextField(_seedText ?? "", 9, _field, GUILayout.Height(50));
                if (text != _seedText)
                {
                    _seedText = text;
                    if (int.TryParse(text, out int typedSeed) && typedSeed != seed) { seed = typedSeed; _recompose = true; }
                }
                GUILayout.Label("Same seed, same character, on every machine.", _small);
            }
        }

        private void DrawLook(CharacterDefinition d)
        {
            if (ShowSkin && Swatches("SKIN", SkinSwatches, d.appearance.skinColor, out var skin)) { _skin = skin; _recompose = true; }
            if (ShowHairStyle)
            {
                Header("HAIR STYLE");
                if (Cycle(CreatorTheme.Spaced(d.appearance.hairStyle.ToString()), Index(d.appearance.hairStyle), Enum.GetValues(typeof(HairStyle)).Length, out int step)) _hairStep = step;
            }
            if (ShowHairColor && Swatches("HAIR COLOUR", HairSwatches, d.appearance.hairColor, out var hair)) { _hair = hair; _recompose = true; }
            if (ShowEyes && Swatches("EYES", EyeSwatches, d.appearance.eyeColor, out var eyes)) { _eyes = eyes; _recompose = true; }
        }

        private void DrawGear(CharacterDefinition d)
        {
            if (ShowOutfit)
            {
                Header("OUTFIT");
                var o = d.outfit.style;
                string label = _outfitNames.TryGetValue(o, out var n) ? n : CreatorTheme.Spaced(o.ToString());
                if (Cycle(label, Mathf.Max(0, _outfits.IndexOf(o)), _outfits.Count, out int step)) _outfitStep = step;
            }
            if (ShowOutfitColor && Swatches("OUTFIT COLOUR", OutfitSwatches, d.outfit.primaryColor, out var cloth)) { _outfitColor = cloth; _recompose = true; }
            if (ShowWeapon)
            {
                Header("WEAPON");
                var w = d.equipment.weapon;
                string label = w == WeaponKind.None ? "Unarmed" : ForgeCatalog.Weapon(w)?.Name ?? w.ToString();
                if (Cycle(label, Mathf.Max(0, _weapons.IndexOf(w)), _weapons.Count, out int step)) _weaponStep = step;
            }
        }

        private static int Index<T>(T value) where T : Enum => Array.IndexOf(Enum.GetValues(typeof(T)), value);

        private void DrawStageHeader(Rect stage, CharacterDefinition d)
        {
            string name = string.IsNullOrEmpty(d.displayName) ? "Unnamed" : d.displayName;
            GUI.Label(new Rect(stage.x, Margin + 6, stage.width, 60), name, _bigName);
            string sub = _theme != null ? _theme.RoleNames[_role].ToUpperInvariant() + "  ·  " : "";
            sub += d.race.ToString().ToUpperInvariant();
            if (!string.IsNullOrEmpty(d.variant) && d.variant != d.race.ToString()) sub += "  ·  " + d.variant.ToUpperInvariant();
            sub += "  ·  SEED " + seed;
            GUI.Label(new Rect(stage.x, Margin + 66, stage.width, 28), sub, _eyebrow_center);
            DrawRect(new Rect(stage.center.x - 28, Margin + 100, 56, 3), accent);
        }


        private void DrawStageControls(Rect stage)
        {
            float bottom = ReferenceHeight - Margin;
            if (features.animation && previewAnimations != null && previewAnimations.Length > 0)
            {
                float barW = Mathf.Min(stage.width, previewAnimations.Length * 128 + 16);
                var bar = new Rect(stage.center.x - barW * 0.5f, bottom - 64, barW, 64);
                GUI.Box(bar, GUIContent.none, _card);
                GUILayout.BeginArea(new Rect(bar.x + 8, bar.y + 8, bar.width - 16, bar.height - 16));
                GUILayout.BeginHorizontal();
                foreach (var a in previewAnimations)
                    if (GUILayout.Button(ForgeAnimationInfo.Name(a).ToUpperInvariant(), a == _animation ? _tabOn : _tabStyle, GUILayout.Height(48)) && a != _animation)
                    {
                        _animation = a;
                        _replayAt = -1;
                        _animator.Play(a, true);
                    }
                GUILayout.EndHorizontal();
                GUILayout.EndArea();
            }
            if (features.direction)
            {
                // Round arrows either side of the character, the six-direction dial underneath.
                float reach = Mathf.Min(stage.width * 0.5f - 40, stage.height * 0.42f);
                float cy = stage.center.y;
                if (GUI.Button(new Rect(stage.center.x - reach - 32, cy - 32, 64, 64), "<", _round)) _turn += 1;
                if (GUI.Button(new Rect(stage.center.x + reach - 32, cy - 32, 64, 64), ">", _round)) _turn -= 1;
                float dialY = stage.yMax - 4;
                for (int i = 0; i < 6; i++)
                {
                    var dot = new Rect(stage.center.x - 66 + i * 24, dialY - 6, 12, 12);
                    var old = GUI.color;
                    GUI.color = i == _direction ? accent : new Color(1, 1, 1, 0.18f);
                    GUI.DrawTexture(dot, _roundTex);
                    GUI.color = old;
                }
                GUI.Label(new Rect(stage.center.x - 200, dialY + 10, 400, 22), "FACING " + ViewPainter.DirectionNames[_direction] + "   ·   DRAG OR Q / E TO TURN", _small_center);
            }
        }


        /// <summary>Drag across the stage or press Q / E to turn. Runs after the controls so their clicks win.</summary>
        private void HandleTurnInput(Rect stage, Event e)
        {
            if (!features.direction) return;
            if (e.type == EventType.KeyDown && GUIUtility.keyboardControl == 0)
            {
                if (e.keyCode == KeyCode.Q) { _turn += 1; e.Use(); }
                else if (e.keyCode == KeyCode.E) { _turn -= 1; e.Use(); }
            }
            if (e.type == EventType.MouseDown && e.button == 0 && stage.Contains(e.mousePosition))
            {
                _dragging = true;
                _dragAccum = 0;
                GUIUtility.keyboardControl = 0;
                e.Use();
            }
            else if (_dragging && e.type == EventType.MouseDrag)
            {
                _dragAccum += e.delta.x;
                while (_dragAccum > 60) { _turn -= 1; _dragAccum -= 60; }
                while (_dragAccum < -60) { _turn += 1; _dragAccum += 60; }
                e.Use();
            }
            else if (e.rawType == EventType.MouseUp) _dragging = false;
        }

        private void DrawToast(Rect stage)
        {
            float age = Time.time - _toastAt;
            if (_toast == null || age > 2.6f) return;
            float alpha = Mathf.Clamp01(age * 6) * Mathf.Clamp01((2.6f - age) * 3);
            var old = GUI.color;
            GUI.color = new Color(1, 1, 1, alpha);
            var size = _toastStyle.CalcSize(new GUIContent(_toast));
            GUI.Label(new Rect(stage.center.x - size.x * 0.5f - 24, stage.y + 8 - (1 - alpha) * 12, size.x + 48, 52), _toast, _toastStyle);
            GUI.color = old;
        }

        private void Confirm()
        {
            var d = view.definition.Clone();
            Debug.Log("Character confirmed: " + d.displayName + "\n" + JsonUtility.ToJson(d, true), this);
            _toast = (string.IsNullOrEmpty(d.displayName) ? "Character" : d.displayName).ToUpperInvariant() + " IS READY";
            _toastAt = Time.time;
            Confirmed?.Invoke(d);
        }

        private void Header(string text) { GUILayout.Space(16); GUILayout.Label(text, _header); }

        private int Grid(int selected, string[] names, int columns)
        {
            int result = selected;
            for (int i = 0; i < names.Length; i += columns)
            {
                GUILayout.BeginHorizontal();
                for (int j = i; j < i + columns; j++)
                {
                    if (j >= names.Length) { GUILayout.Box(GUIContent.none, GUIStyle.none, GUILayout.Height(44), GUILayout.ExpandWidth(true)); continue; } // keep the column width
                    if (GUILayout.Button(names[j], j == selected ? _tabOn : _button, GUILayout.Height(44))) result = j;
                }
                GUILayout.EndHorizontal();
            }
            return result;
        }

        /// <summary>A rounded field: &lt; value (n / count) &gt;. Step is -1 or +1 when an arrow was pressed.</summary>
        private bool Cycle(string value, int index, int count, out int step)
        {
            step = 0;
            var row = GUILayoutUtility.GetRect(10, 56, GUILayout.ExpandWidth(true), GUILayout.Height(56));
            GUI.Box(row, GUIContent.none, _field);
            if (GUI.Button(new Rect(row.x + 6, row.y + 6, 44, 44), "<", _button)) step = -1;
            if (GUI.Button(new Rect(row.xMax - 50, row.y + 6, 44, 44), ">", _button)) step = 1;
            GUI.Label(new Rect(row.x + 56, row.y + 4, row.width - 112, 30), value, _value);
            GUI.Label(new Rect(row.x + 56, row.y + 32, row.width - 112, 18), (index + 1) + " / " + count, _small_center);
            return step != 0;
        }

        private bool Swatches(string header, string[] hexes, PixelColor current, out PixelColor picked)
        {
            Header(header);
            picked = current;
            bool changed = false;
            var row = GUILayoutUtility.GetRect(10, 46, GUILayout.ExpandWidth(true), GUILayout.Height(46));
            float size = 34, gap = Mathf.Min(10, (row.width - hexes.Length * size) / Mathf.Max(1, hexes.Length - 1));
            for (int i = 0; i < hexes.Length; i++)
            {
                var c = PixelColor.FromHex(hexes[i]);
                var r = new Rect(row.x + 4 + i * (size + gap), row.y + 6, size, size);
                bool on = c == current, hover = r.Contains(Event.current.mousePosition);
                var old = GUI.color;
                if (on || hover)
                {
                    GUI.color = on ? accent : new Color(1, 1, 1, 0.35f);
                    GUI.DrawTexture(new Rect(r.x - 5, r.y - 5, r.width + 10, r.height + 10), _ringTex);
                }
                GUI.color = new Color32(c.r, c.g, c.b, 255);
                GUI.DrawTexture(r, _roundTex);
                GUI.color = old;
                if (GUI.Button(r, GUIContent.none, GUIStyle.none) && !on) { picked = c; changed = true; }
            }
            return changed;
        }

        private void DrawRect(Rect r, Color c)
        {
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = old;
        }

        // ---------------------------------------------------------------- Generated art

        private Texture2D NewTex(int w, int h)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            _textures.Add(t);
            return t;
        }

        /// <summary>Rounded rectangle for 9-slicing: fill with a faint top-lit gradient and an optional border.</summary>
        private Texture2D Rounded(int size, float radius, Color fill, Color border, float borderWidth = 1.5f)
        {
            var t = NewTex(size, size);
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float cx = Mathf.Clamp(x + 0.5f, radius, size - radius), cy = Mathf.Clamp(y + 0.5f, radius, size - radius);
                    float dist = radius - Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy)); // >0 inside
                    float inside = Mathf.Clamp01(dist + 0.5f);
                    var c = Color.Lerp(fill, fill * 1.12f, y / (float)size); // y is up in texture space: lighter top
                    c.a = fill.a;
                    if (borderWidth > 0) c = Color.Lerp(c, border, Mathf.Clamp01(borderWidth + 0.5f - dist) * border.a);
                    c.a *= inside;
                    px[y * size + x] = c;
                }
            t.SetPixels(px);
            t.Apply();
            return t;
        }

        private Texture2D RadialTex(int size, Color inner, Color outer)
        {
            var t = NewTex(size, size);
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float r = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(size * 0.5f, size * 0.5f)) / (size * 0.5f);
                    px[y * size + x] = Color.Lerp(inner, outer, Mathf.SmoothStep(0, 1, Mathf.Clamp01(r)));
                }
            t.SetPixels(px);
            t.Apply();
            return t;
        }

        private Texture2D BeamTex()
        {
            const int w = 64, h = 128;
            var t = NewTex(w, h);
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float v = y / (float)(h - 1); // 0 bottom, 1 top
                    float spread = Mathf.Lerp(0.95f, 0.35f, v);
                    float u = Mathf.Abs((x + 0.5f) / w * 2 - 1) / spread;
                    float a = Mathf.Clamp01(1 - u * u) * Mathf.Sin(v * Mathf.PI) * 0.10f;
                    px[y * w + x] = new Color(1, 0.95f, 0.85f, a);
                }
            t.SetPixels(px);
            t.Apply();
            return t;
        }

        private Texture2D PedestalTex()
        {
            const int w = 128, h = 128; // stretched into an ellipse by the transform
            var t = NewTex(w, h);
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float r = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(w * 0.5f, h * 0.5f)) / (w * 0.5f);
                    float disc = r < 1 ? Mathf.Clamp01((1 - r) * 30) * 0.55f : 0;
                    float shadow = Mathf.Clamp01(1 - r / 0.55f) * 0.6f;
                    float rim = Mathf.Exp(-Mathf.Pow((r - 0.93f) / 0.035f, 2));
                    float glow = Mathf.Exp(-Mathf.Pow((r - 0.93f) / 0.12f, 2)) * 0.35f;
                    // Tinted by the renderer colour (accent): the rim lights, the disc stays dark.
                    var dark = new Color(0.06f, 0.065f, 0.09f, Mathf.Max(disc, shadow));
                    var lit = new Color(1, 1, 1, Mathf.Clamp01(rim + glow));
                    var c = Color.Lerp(dark, lit, lit.a);
                    c.a = Mathf.Max(dark.a, lit.a);
                    if (lit.a < 0.01f) { c.r = c.g = c.b = 0.08f; } // a dark disc reads dark even after the tint
                    px[y * w + x] = c;
                }
            t.SetPixels(px);
            t.Apply();
            return t;
        }

        private void EnsureStyles()
        {
            if (_panel != null && _styledAccent == accent) return;
            foreach (var t in _textures) if (!IsStageTexture(t)) Destroy(t);
            _textures.RemoveAll(t => t == null || !IsStageTexture(t));
            _styledAccent = accent;

            var ink = new Color(0.94f, 0.92f, 0.87f);
            var dim = new Color(0.58f, 0.61f, 0.68f);
            var line = new Color(1, 1, 1, 0.09f);
            var slate = new Color(0.13f, 0.145f, 0.19f);
            var deep = new Color(0.045f, 0.05f, 0.07f, 0.96f);
            var border = new RectOffset(10, 10, 10, 10);
            GUIStyle Box(Texture2D t) => new GUIStyle { normal = { background = t }, border = border };

            _panel = Box(Rounded(32, 14, new Color(0.065f, 0.072f, 0.098f, 0.94f), line));
            _card = Box(Rounded(32, 12, new Color(0.065f, 0.072f, 0.098f, 0.9f), line));
            _eyebrow = new GUIStyle { fontSize = 14, fontStyle = FontStyle.Bold, normal = { textColor = accent } };
            _eyebrow_center = new GUIStyle(_eyebrow) { alignment = TextAnchor.MiddleCenter, normal = { textColor = dim } };
            _title = new GUIStyle { fontSize = 30, fontStyle = FontStyle.Bold, wordWrap = true, normal = { textColor = ink }, padding = new RectOffset(0, 0, 4, 0) };
            _header = new GUIStyle { fontSize = 13, fontStyle = FontStyle.Bold, normal = { textColor = dim }, padding = new RectOffset(2, 0, 0, 8) };
            _value = new GUIStyle { fontSize = 20, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, normal = { textColor = ink } };
            _small = new GUIStyle { fontSize = 13, wordWrap = true, normal = { textColor = new Color(dim.r, dim.g, dim.b, 0.8f) }, padding = new RectOffset(2, 0, 6, 0) };
            _small_center = new GUIStyle(_small) { alignment = TextAnchor.MiddleCenter, padding = new RectOffset() };
            _button = new GUIStyle
            {
                fontSize = 16, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, border = border, margin = new RectOffset(4, 4, 4, 4), padding = new RectOffset(12, 12, 6, 6),
                normal = { background = Rounded(32, 9, slate, line), textColor = ink },
                hover = { background = Rounded(32, 9, slate * 1.4f, new Color(accent.r, accent.g, accent.b, 0.6f)), textColor = Color.white },
                active = { background = Rounded(32, 9, accent * 0.75f, accent), textColor = Color.black }
            };
            _tabStyle = new GUIStyle(_button)
            {
                normal = { background = Rounded(32, 9, new Color(0, 0, 0, 0.25f), line), textColor = dim },
                hover = { background = Rounded(32, 9, slate, new Color(accent.r, accent.g, accent.b, 0.5f)), textColor = ink }
            };
            _tabOn = new GUIStyle(_button)
            {
                normal = { background = Rounded(32, 9, new Color(accent.r * 0.28f, accent.g * 0.28f, accent.b * 0.28f), accent, 2f), textColor = accent },
                hover = { background = Rounded(32, 9, new Color(accent.r * 0.36f, accent.g * 0.36f, accent.b * 0.36f), accent, 2f), textColor = Color.Lerp(accent, Color.white, 0.4f) }
            };
            _primary = new GUIStyle(_button)
            {
                fontSize = 20,
                normal = { background = Rounded(32, 10, accent, Color.Lerp(accent, Color.white, 0.45f)), textColor = new Color(0.1f, 0.07f, 0.03f) },
                hover = { background = Rounded(32, 10, Color.Lerp(accent, Color.white, 0.18f), Color.white), textColor = Color.black },
                active = { background = Rounded(32, 10, accent * 0.8f, accent), textColor = Color.black }
            };
            _round = new GUIStyle(_button)
            {
                fontSize = 24, border = new RectOffset(31, 31, 31, 31),
                normal = { background = Rounded(64, 31.5f, new Color(0.1f, 0.11f, 0.15f, 0.85f), new Color(1, 1, 1, 0.15f), 2f), textColor = ink },
                hover = { background = Rounded(64, 31.5f, slate * 1.3f, accent, 2f), textColor = accent },
                active = { background = Rounded(64, 31.5f, accent * 0.8f, accent, 2f), textColor = Color.black }
            };
            _field = new GUIStyle(GUI.skin.textField)
            {
                fontSize = 20, alignment = TextAnchor.MiddleLeft, border = border, padding = new RectOffset(16, 16, 6, 6), margin = new RectOffset(4, 4, 4, 4),
                normal = { background = Rounded(32, 9, deep, line), textColor = ink },
                hover = { background = Rounded(32, 9, deep, new Color(1, 1, 1, 0.2f)), textColor = ink },
                focused = { background = Rounded(32, 9, deep, accent, 2f), textColor = Color.white }
            };
            _bigName = new GUIStyle { fontSize = 44, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, clipping = TextClipping.Clip, normal = { textColor = ink } };
            _toastStyle = new GUIStyle(_primary) { fontSize = 18, padding = new RectOffset(24, 24, 10, 10) };
            _roundTex = Rounded(32, 8, Color.white, Color.clear, 0);
            _ringTex = Rounded(32, 11, new Color(1, 1, 1, 0), Color.white, 3f);
        }

        // Stage textures belong to sprites and outlive a restyle.
        private bool IsStageTexture(Texture2D t)
        {
            foreach (var o in _stageObjects)
                if (o is Sprite s && s != null && s.texture == t) return true;
            return false;
        }
    }
}
