using System.Collections.Generic;
using System.IO;
using Cainos.PixelArtPlatformer_VillageProps;
using LucasoftArts.InfiniteCharacterForge;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Сборщик первого уровня. Копирует демо-локацию деревни (Cainos Village Props),
/// убирает шахматный фон и демо-камеру, расставляет героя, двух врагов, сундуки
/// и финиш, собирает HUD, экран «Уровень пройден» и экран поражения.
/// Меню: Tools → Game → Rebuild Level 1 Scene.
/// </summary>
public static class LevelSceneBuilder
{
    private const string LevelPath = "Assets/Scenes/Level1.unity";
    private const string MenuPath = "Assets/Scenes/MainMenu.unity";
    private const string DemoPath = "Assets/Cainos/Pixel Art Platformer - Village Props/Scene/SC Demo Scene - Village Props.unity";
    private const string UiSheetPath = "Assets/2D Casual UI/Sprite/GUI.png";
    private const string BackgroundPath = "Assets/Sprites/Фон для меню.png";
    private const string AcornPath = "Assets/Sprites/Acorn.png";
    private const string HeartPath = "Assets/Sprites/Heart.png";
    private const string MusicPath = "Assets/Sounds/MenuSondtrack.mp3";

    private const int LayerPlayer = 6;
    private const int LayerEnemy = 7;
    private const int LayerInteractable = 9;

    // Символы и враги рисуются на z = -0.5: поверх тайлмапа и реквизита (z >= 0),
    // но позади переднего плана из травы (z = -2). Сортировка — как в демо-сцене.
    private const float WorldZ = -0.5f;
    private const float CameraY = 4.2f;

    private static readonly Color Ink = new Color(0.10f, 0.16f, 0.07f, 1f);
    private static readonly Color Cream = new Color(1f, 0.97f, 0.86f, 1f);
    private static readonly Color OutlineColor = new Color(0.10f, 0.08f, 0.03f, 0.9f);
    private static readonly Color PlateColor = new Color(0.06f, 0.10f, 0.05f, 0.74f);
    private static readonly Color SoftRed = new Color(0.52f, 0.16f, 0.07f, 1f);

    private static Font _font;
    private static Dictionary<string, Sprite> _sprites;
    private static Sprite _acornSprite;
    private static Sprite _heartSprite;
    private static Sprite _bgSprite;
    private static AudioClip _musicClip;

    [MenuItem("Tools/Game/Rebuild Level 1 Scene", false, 11)]
    public static void RebuildFromMenu()
    {
        Build();
    }

    public static void Build()
    {
        if (EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("[LevelSceneBuilder] Сначала остановите режим Play.");
            return;
        }

        EnsureLayers();
        ConfigurePixelTexture(AcornPath, 32f);
        ConfigurePixelTexture(HeartPath, 32f);
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        LoadAssets();

        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(LevelPath) != null || File.Exists(LevelPath))
            AssetDatabase.DeleteAsset(LevelPath);

        if (!AssetDatabase.CopyAsset(DemoPath, LevelPath))
        {
            Debug.LogError("[LevelSceneBuilder] Не удалось скопировать демо-сцену: " + DemoPath);
            return;
        }

        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

        var scene = EditorSceneManager.OpenScene(LevelPath, OpenSceneMode.Single);

        // ─── Чистим демо-сцену ──────────────────────────────────────────────
        var sceneRoot = GameObject.Find("SCENE");
        if (sceneRoot != null)
        {
            var checker = sceneRoot.transform.Find("Background");
            if (checker != null)
                Object.DestroyImmediate(checker.gameObject);
        }

        foreach (var root in scene.GetRootGameObjects())
        {
            if (root != null && root.name == "Main Camera")
                Object.DestroyImmediate(root);
        }

        FreezeElevator(sceneRoot);
        ClearBlockingDecor(sceneRoot);
        SmoothGroundCollider();

        // ─── Каркас ─────────────────────────────────────────────────────────
        var camFollow = BuildCamera();
        BuildEventSystem();
        var levelAudio = BuildAudio(out var localMusic);
        var camera = camFollow.GetComponent<Camera>();
        BuildBackground(camera);

        // ─── Герой и враги ──────────────────────────────────────────────────
        var player = BuildPlayer(camFollow, levelAudio);
        camFollow.target = player;

        BuildWalker(levelAudio);
        BuildThrower(levelAudio);

        // ─── Сундуки и финиш ────────────────────────────────────────────────
        var finish = BuildFinishTrigger();
        BuildChests(sceneRoot, levelAudio);

        // ─── Интерфейс ──────────────────────────────────────────────────────
        var toast = BuildToast();
        var hud = BuildHud(player, toast);
        var fadeGroup = BuildFade();
        var complete = BuildCompletePanel();
        var gameOver = BuildGameOverPanel();

        var controllerGo = new GameObject("Level Controller");
        var controller = controllerGo.AddComponent<LevelController>();
        controller.player = player;
        controller.hud = hud;
        controller.completePanel = complete;
        controller.gameOverPanel = gameOver;
        controller.fadeGroup = fadeGroup;
        controller.audioPlayer = levelAudio;
        controller.levelNumber = 1;
        controller.exitX = -2.9f;
        controller.fadeDuration = 0.4f;
        controller.deathDelay = 0.9f;
        controller.localMusic = localMusic;
        controller.musicClip = _musicClip;

        player.level = controller;
        finish.controller = controller;

        // ─── Сохранение ─────────────────────────────────────────────────────
        Selection.activeGameObject = player.gameObject;
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, LevelPath);

        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(MenuPath, true),
            new EditorBuildSettingsScene(LevelPath, true),
            new EditorBuildSettingsScene("Assets/Scenes/SampleScene.unity", true)
        };

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[LevelSceneBuilder] Уровень 1 собран: " + LevelPath + " (сцена открыта).");
    }

    // ─── Слои и импорт ──────────────────────────────────────────────────────

    private static void EnsureLayers()
    {
        var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
        if (assets == null || assets.Length == 0) return;

        var tagManager = new SerializedObject(assets[0]);
        var layers = tagManager.FindProperty("layers");
        if (layers == null || !layers.isArray) return;

        SetLayer(layers, LayerPlayer, "Player");
        SetLayer(layers, LayerEnemy, "Enemy");
        SetLayer(layers, 8, "Projectile");
        SetLayer(layers, LayerInteractable, "Interactable");

        tagManager.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssets();
    }

    private static void SetLayer(SerializedProperty layers, int index, string name)
    {
        if (index < 0 || index >= layers.arraySize) return;

        var element = layers.GetArrayElementAtIndex(index);
        if (element.stringValue == name) return;

        if (!string.IsNullOrEmpty(element.stringValue))
        {
            Debug.LogWarning("[LevelSceneBuilder] Слой " + index + " уже занят («" + element.stringValue +
                             "»), переименовываю в «" + name + "».");
        }

        element.stringValue = name;
    }

    private static void ConfigurePixelTexture(string path, float pixelsPerUnit)
    {
        if (!(AssetImporter.GetAtPath(path) is TextureImporter importer)) return;

        bool changed = false;
        if (importer.textureType != TextureImporterType.Sprite) { importer.textureType = TextureImporterType.Sprite; changed = true; }
        if (importer.spriteImportMode != SpriteImportMode.Single) { importer.spriteImportMode = SpriteImportMode.Single; changed = true; }
        if (!Mathf.Approximately(importer.spritePixelsPerUnit, pixelsPerUnit)) { importer.spritePixelsPerUnit = pixelsPerUnit; changed = true; }
        if (importer.filterMode != FilterMode.Point) { importer.filterMode = FilterMode.Point; changed = true; }
        if (importer.textureCompression != TextureImporterCompression.Uncompressed) { importer.textureCompression = TextureImporterCompression.Uncompressed; changed = true; }
        if (!importer.alphaIsTransparency) { importer.alphaIsTransparency = true; changed = true; }
        if (importer.mipmapEnabled) { importer.mipmapEnabled = false; changed = true; }
        if (importer.maxTextureSize < 256) { importer.maxTextureSize = 256; changed = true; }

        if (changed) importer.SaveAndReimport();
    }

    private static void LoadAssets()
    {
        _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (_font == null)
            _font = Resources.GetBuiltinResource<Font>("Arial.ttf");

        _sprites = new Dictionary<string, Sprite>();
        foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(UiSheetPath))
        {
            if (asset is Sprite sprite)
                _sprites[sprite.name] = sprite;
        }

        _acornSprite = LoadSpriteAny(AcornPath);
        _heartSprite = LoadSpriteAny(HeartPath);
        _bgSprite = LoadSpriteAny(BackgroundPath);
        _musicClip = AssetDatabase.LoadAssetAtPath<AudioClip>(MusicPath);

        if (_sprites.Count == 0) Debug.LogWarning("[LevelSceneBuilder] Не найдены спрайты в " + UiSheetPath);
        if (_acornSprite == null) Debug.LogWarning("[LevelSceneBuilder] Не найден спрайт " + AcornPath);
        if (_heartSprite == null) Debug.LogWarning("[LevelSceneBuilder] Не найден спрайт " + HeartPath);
        if (_bgSprite == null) Debug.LogWarning("[LevelSceneBuilder] Не найден спрайт " + BackgroundPath);
    }

    private static Sprite S(string name)
    {
        return _sprites != null && _sprites.TryGetValue(name, out var sprite) ? sprite : null;
    }

    private static Sprite LoadSpriteAny(string path)
    {
        var direct = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (direct != null) return direct;

        foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(path))
        {
            if (asset is Sprite sprite)
                return sprite;
        }

        return null;
    }

    // ─── Подготовка демо-сцены ──────────────────────────────────────────────

    /// <summary>
    /// Лифт в демо-сцене циклически опускается на 5 единиц ниже пола, из-за чего
    /// в полу образуется дыра. Для первого уровня платформа зафиксирована на
    /// уровне пола и работает как неподвижный мостик через проём.
    /// </summary>
    private static void FreezeElevator(GameObject sceneRoot)
    {
        if (sceneRoot == null) return;

        var elevatorTransform = FindDeep(sceneRoot.transform, "PF Village Props - Elevator");
        if (elevatorTransform == null) return;

        var elevator = elevatorTransform.GetComponent<Elevator>();
        if (elevator != null)
        {
            if (elevator.platform != null)
            {
                // Корень лифта в (-23, 4): локальная высота -3 = мировой пол y = 1.
                elevator.platform.transform.localPosition = new Vector3(0f, -3f, 0f);
            }

            elevator.enabled = false;
        }
    }

    /// <summary>
    /// Отключает коллайдеры у декоративных наклонных платформ, которые в демо-сцене
    /// перекрывают проход по земле от края до края (склон не проходится обычным
    /// платформерным управлением). Визуально платформа остаётся на месте.
    /// </summary>
    private static void ClearBlockingDecor(GameObject sceneRoot)
    {
        if (sceneRoot == null) return;

        var slope = FindDeep(sceneRoot.transform, "PF Village Props - Slope Platform 01");
        if (slope == null) return;

        foreach (var col in slope.GetComponents<Collider2D>())
            col.enabled = false;
    }

    /// <summary>
    /// Склеивает коллайдеры тайлов земли в один общий контур (CompositeCollider2D).
    /// Без этого на стыках тайлов остаются микровыступы, за которые цепляются
    /// прямоугольные коллайдеры героя и врагов (ходок застревает на ровном месте).
    /// </summary>
    private static void SmoothGroundCollider()
    {
        var ground = GameObject.Find("Ground");
        if (ground == null) return;

        var tilemapCollider = ground.GetComponent<UnityEngine.Tilemaps.TilemapCollider2D>();
        if (tilemapCollider == null) return;

        var composite = ground.GetComponent<CompositeCollider2D>();
        if (composite == null)
            composite = ground.AddComponent<CompositeCollider2D>();

        var body = ground.GetComponent<Rigidbody2D>();
        if (body == null)
            body = ground.AddComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Static;

        composite.geometryType = CompositeCollider2D.GeometryType.Polygons;
        tilemapCollider.compositeOperation = Collider2D.CompositeOperation.Merge;
        EditorUtility.SetDirty(ground);
    }

    private static Transform FindDeep(Transform root, string name)
    {
        if (root == null) return null;
        if (root.name == name) return root;

        foreach (Transform child in root)
        {
            var found = FindDeep(child, name);
            if (found != null) return found;
        }

        return null;
    }

    // ─── Каркас сцены ───────────────────────────────────────────────────────

    private static CameraFollow BuildCamera()
    {
        var cameraGo = new GameObject("Main Camera");
        cameraGo.tag = "MainCamera";
        cameraGo.transform.position = new Vector3(-74.5f, CameraY, -10f);

        var camera = cameraGo.AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.05f, 0.06f, 0.13f, 1f);
        camera.orthographic = true;
        camera.orthographicSize = 5f;
        camera.nearClipPlane = 0.3f;
        camera.farClipPlane = 100f;

        cameraGo.AddComponent<AudioListener>();

        var follow = cameraGo.AddComponent<CameraFollow>();
        follow.minX = -74.5f;
        follow.maxX = -13.3f;
        follow.minY = CameraY;
        follow.maxY = CameraY;
        follow.yOffset = 3.2f;
        follow.lookAhead = 1.0f;
        follow.smoothTime = 0.16f;
        follow.z = -10f;

        return follow;
    }

    private static void BuildEventSystem()
    {
        var eventSystemGo = new GameObject("EventSystem");
        eventSystemGo.AddComponent<EventSystem>();
        var module = eventSystemGo.AddComponent<InputSystemUIInputModule>();
        module.AssignDefaultActions();
        module.deselectOnBackgroundClick = false;
    }

    private static LevelAudio BuildAudio(out AudioSource localMusic)
    {
        var audioGo = new GameObject("Level Audio");

        var sfx = audioGo.AddComponent<AudioSource>();
        sfx.playOnAwake = false;
        sfx.loop = false;
        sfx.spatialBlend = 0f;

        var levelAudio = audioGo.AddComponent<LevelAudio>();

        localMusic = audioGo.AddComponent<AudioSource>();
        localMusic.playOnAwake = false;
        localMusic.loop = true;
        localMusic.spatialBlend = 0f;

        return levelAudio;
    }

    private static void BuildBackground(Camera camera)
    {
        var bgGo = new GameObject("Background");

        var sr = bgGo.AddComponent<SpriteRenderer>();
        sr.sprite = _bgSprite;
        sr.color = Color.white;
        sr.sortingOrder = -1000;

        if (_bgSprite != null)
        {
            var size = _bgSprite.bounds.size;
            const float viewWidth = 17.78f;   // 16:9 при orthographicSize = 5
            const float viewHeight = 10f;
            const float margin = 1.08f;
            float scale = Mathf.Max(
                viewWidth * margin / Mathf.Max(0.01f, size.x),
                viewHeight * margin / Mathf.Max(0.01f, size.y));
            bgGo.transform.localScale = new Vector3(scale, scale, 1f);
        }

        var follow = bgGo.AddComponent<BackgroundFollow>();
        follow.targetCamera = camera;
        follow.offset = new Vector2(0f, 0.15f);
    }

    // ─── Персонажи ──────────────────────────────────────────────────────────

    private static PlayerController BuildPlayer(CameraFollow camFollow, LevelAudio levelAudio)
    {
        var go = new GameObject("Player");
        go.layer = LayerPlayer;
        go.transform.position = new Vector3(-77.6f, 1.02f, WorldZ);

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sortingOrder = 0;

        var visual = go.AddComponent<CharacterVisual>();
        visual.race = CharacterRace.Human;
        visual.seed = 11;
        visual.pixelsPerUnit = 10f;
        visual.stick = false;
        visual.startingAnimation = ForgeAnimation.Idle;

        AddDynamicBody(go, 3.8f);

        var col = go.AddComponent<BoxCollider2D>();
        col.size = new Vector2(0.58f, 1.66f);
        col.offset = new Vector2(0f, 0.83f);

        var pc = go.AddComponent<PlayerController>();
        pc.visual = visual;
        pc.cameraFollow = camFollow;
        pc.audioPlayer = levelAudio;
        pc.acornSprite = _acornSprite;
        pc.maxHealth = 5;
        pc.startingAcorns = 4;
        pc.punchDamage = 1;
        pc.acornDamage = 1;
        pc.acornSpeed = 16.5f;
        pc.acornGravity = 9f;
        pc.exitSpeed = 7.2f;
        pc.moveSpeed = 5.2f;
        pc.jumpVelocity = 12.5f;
        pc.gravityScale = 3.6f;
        pc.respawnY = 0.25f;

        return pc;
    }

    private static void BuildWalker(LevelAudio levelAudio)
    {
        var go = new GameObject("Walker Enemy");
        go.layer = LayerEnemy;
        go.transform.position = new Vector3(-50f, 1.05f, WorldZ);

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sortingOrder = 0;

        var visual = go.AddComponent<CharacterVisual>();
        visual.race = CharacterRace.Orc;
        visual.seed = 101;
        visual.pixelsPerUnit = 10f;
        visual.stick = false;
        visual.startingAnimation = ForgeAnimation.Walk;

        AddDynamicBody(go, 3.8f);

        var col = go.AddComponent<BoxCollider2D>();
        col.size = new Vector2(0.8f, 1.6f);
        col.offset = new Vector2(0f, 0.8f);

        var walker = go.AddComponent<WalkerEnemy>();
        walker.visual = visual;
        walker.audioPlayer = levelAudio;
        walker.maxHealth = 2;
        walker.contactDamage = 1;
        // Границы патруля шире реальных препятствий: ходок разворачивается
        // у стены (горшков) и у края платформы по рейкастам.
        walker.patrolLeft = -68f;
        walker.patrolRight = -30f;
        walker.moveSpeed = 2.2f;
        walker.gravityScale = 3.8f;
        walker.groundAheadDistance = 0.55f;
        walker.wallCheckDistance = 0.65f;
    }

    private static void BuildThrower(LevelAudio levelAudio)
    {
        var go = new GameObject("Thrower Enemy");
        go.layer = LayerEnemy;
        go.transform.position = new Vector3(-29.5f, 1.05f, WorldZ);

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sortingOrder = 0;

        var visual = go.AddComponent<CharacterVisual>();
        visual.race = CharacterRace.Goblin;
        visual.seed = 7;
        visual.pixelsPerUnit = 10f;
        visual.stick = false;
        visual.startingAnimation = ForgeAnimation.Idle;

        AddDynamicBody(go, 3.8f);

        var col = go.AddComponent<BoxCollider2D>();
        col.size = new Vector2(0.75f, 1.6f);
        col.offset = new Vector2(0f, 0.8f);

        var thrower = go.AddComponent<ThrowerEnemy>();
        thrower.visual = visual;
        thrower.audioPlayer = levelAudio;
        thrower.maxHealth = 2;
        thrower.contactDamage = 1;
        // Метатель стоит под каменным сводом (верхний этаж): при такой дальности
        // обзора его навесные жёлуди не задевают потолок.
        thrower.sightRange = 9.5f;
        thrower.sightHeight = 3.5f;
        thrower.throwCooldown = 2.1f;
        thrower.firstThrowDelay = 0.5f;
        thrower.acornSpeed = 9f;
        thrower.acornGravity = 11f;
        thrower.acornSprite = _acornSprite;
    }

    private static void AddDynamicBody(GameObject go, float gravityScale)
    {
        var rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.gravityScale = gravityScale;
        rb.freezeRotation = true;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.sleepMode = RigidbodySleepMode2D.NeverSleep;
    }

    // ─── Сундуки и финиш ────────────────────────────────────────────────────

    private static LevelTrigger BuildFinishTrigger()
    {
        var go = new GameObject("Level Finish");
        go.layer = LayerInteractable;
        go.transform.position = new Vector3(-5.75f, 3.6f, WorldZ);

        var col = go.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(1.3f, 2.5f);

        return go.AddComponent<LevelTrigger>();
    }

    private static void BuildChests(GameObject sceneRoot, LevelAudio levelAudio)
    {
        var chests = new List<Chest>();
        foreach (var chest in Object.FindObjectsByType<Chest>(FindObjectsSortMode.None))
        {
            if (chest != null && chest.transform.position.y > -5f)
                chests.Add(chest);
        }

        chests.Sort((a, b) => a.transform.position.x.CompareTo(b.transform.position.x));

        foreach (var chest in chests)
        {
            var chestGo = chest.gameObject;
            chestGo.layer = LayerInteractable;

            var col = chestGo.GetComponent<BoxCollider2D>();
            if (col == null) col = chestGo.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(1.15f, 1.5f);
            col.offset = new Vector2(0f, 0.72f);

            var loot = chestGo.AddComponent<ChestLoot>();
            loot.chest = chest;
            loot.audioPlayer = levelAudio;

            EditorUtility.SetDirty(chestGo);
        }

        Debug.Log("[LevelSceneBuilder] Сундуков с наградой: " + chests.Count);
    }

    // ─── Интерфейс ──────────────────────────────────────────────────────────

    private static LevelHUD BuildHud(PlayerController player, ToastRefs toast)
    {
        var hudGo = CreateCanvas("Level HUD Canvas", 50);
        var hud = hudGo.AddComponent<LevelHUD>();

        // Здоровье (слева сверху).
        var healthPlate = UiRect("Health Plate", hudGo.transform,
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f),
            new Vector2(36f, -30f), new Vector2(424f, 108f));
        AddPlate(healthPlate, PlateColor);

        var hearts = new Image[player.maxHealth];
        for (int i = 0; i < hearts.Length; i++)
        {
            var heartRect = UiRect("Heart " + (i + 1), healthPlate,
                new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(22f + i * 78f, 0f), new Vector2(68f, 68f));
            var heart = heartRect.gameObject.AddComponent<Image>();
            heart.sprite = _heartSprite;
            heart.type = Image.Type.Simple;
            heart.preserveAspect = true;
            heart.color = Color.white;
            heart.raycastTarget = false;
            hearts[i] = heart;
        }

        // Жёлуди (справа сверху).
        var acornPlate = UiRect("Acorn Plate", hudGo.transform,
            new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
            new Vector2(-36f, -30f), new Vector2(236f, 108f));
        AddPlate(acornPlate, PlateColor);

        var acornIconRect = UiRect("Acorn Icon", acornPlate,
            new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
            new Vector2(20f, 0f), new Vector2(66f, 66f));
        var acornIcon = acornIconRect.gameObject.AddComponent<Image>();
        acornIcon.sprite = _acornSprite;
        acornIcon.type = Image.Type.Simple;
        acornIcon.preserveAspect = true;
        acornIcon.color = Color.white;
        acornIcon.raycastTarget = false;

        var acornLabelRect = UiRect("Acorn Label", acornPlate,
            new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
            new Vector2(98f, 0f), new Vector2(126f, 70f));
        var acornLabel = Txt(acornLabelRect, "x " + player.startingAcorns, 46, Cream,
            TextAnchor.MiddleLeft, true);
        acornLabel.horizontalOverflow = HorizontalWrapMode.Overflow;

        // Подсказка по управлению (слева снизу).
        var controlsPlate = UiRect("Controls Plate", hudGo.transform,
            new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f),
            new Vector2(36f, 30f), new Vector2(1240f, 66f));
        AddPlate(controlsPlate, new Color(0.06f, 0.10f, 0.05f, 0.64f));

        var controlsLabelRect = UiRect("Controls Label", controlsPlate,
            Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        controlsLabelRect.offsetMin = new Vector2(24f, 4f);
        controlsLabelRect.offsetMax = new Vector2(-24f, -4f);
        var controlsLabel = Txt(controlsLabelRect,
            "A/D — идти   ·   Пробел/W — прыжок   ·   J / ЛКМ — удар   ·   K / ПКМ — бросок",
            26, Cream, TextAnchor.MiddleCenter, true);
        controlsLabel.resizeTextForBestFit = true;
        controlsLabel.resizeTextMinSize = 15;
        controlsLabel.resizeTextMaxSize = 26;

        hud.player = player;
        hud.hearts = hearts;
        hud.acornLabel = acornLabel;
        hud.toastGroup = toast.group;
        hud.toastPlate = toast.plate;
        hud.toastLabel = toast.label;
        hud.toastHold = 1.9f;
        hud.toastFade = 0.15f;

        return hud;
    }

    private struct ToastRefs
    {
        public CanvasGroup group;
        public RectTransform plate;
        public Text label;
    }

    private static ToastRefs BuildToast()
    {
        var canvasGo = CreateCanvas("Toast Canvas", 60);
        var group = canvasGo.GetComponent<CanvasGroup>();

        var plateRect = UiRect("Toast Plate", canvasGo.transform,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -36f), new Vector2(860f, 88f));
        AddPlate(plateRect, new Color(0.06f, 0.10f, 0.05f, 0.92f));

        var labelRect = UiRect("Toast Label", plateRect,
            Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        labelRect.offsetMin = new Vector2(30f, 8f);
        labelRect.offsetMax = new Vector2(-30f, -8f);

        var label = Txt(labelRect, "Сообщение", 28, Cream, TextAnchor.MiddleCenter, true);
        label.resizeTextForBestFit = true;
        label.resizeTextMinSize = 16;
        label.resizeTextMaxSize = 28;

        return new ToastRefs { group = group, plate = plateRect, label = label };
    }

    private static CanvasGroup BuildFade()
    {
        var canvasGo = CreateCanvas("Fade Canvas", 150);
        var group = canvasGo.GetComponent<CanvasGroup>();
        group.alpha = 0f;
        group.interactable = false;
        group.blocksRaycasts = false;

        var fadeRect = UiRect("Fade", canvasGo.transform,
            Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        var fade = fadeRect.gameObject.AddComponent<Image>();
        fade.color = new Color(0.02f, 0.02f, 0.04f, 1f);
        fade.raycastTarget = false;

        return group;
    }

    private static LevelCompletePanel BuildCompletePanel()
    {
        var canvasGo = CreateCanvas("Level Complete Canvas", 200);
        var group = canvasGo.GetComponent<CanvasGroup>();
        group.alpha = 0f;
        group.interactable = false;
        group.blocksRaycasts = false;

        var panelRect = UiRect("Complete Panel", canvasGo.transform,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, 6f), new Vector2(980f, 640f));
        var panelImage = panelRect.gameObject.AddComponent<Image>();
        panelImage.sprite = S("GUI_27");
        panelImage.type = Image.Type.Simple;
        panelImage.color = Color.white;
        panelImage.raycastTarget = false;

        Ribbon(panelRect, "УРОВЕНЬ ПРОЙДЕН!",
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, 234f), new Vector2(780f, 196f), 56);

        var statsRect = UiRect("Stats", panelRect,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, 82f), new Vector2(780f, 58f));
        var statsLabel = Txt(statsRect, "Собрано желудей: 0", 36, Ink, TextAnchor.MiddleCenter, false);

        var hintRect = UiRect("Hint", panelRect,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, 16f), new Vector2(820f, 52f));
        var hintLabel = Txt(hintRect, "", 28, SoftRed, TextAnchor.MiddleCenter, false);
        hintLabel.resizeTextForBestFit = true;
        hintLabel.resizeTextMinSize = 18;
        hintLabel.resizeTextMaxSize = 28;

        var nextButton = MakeButton(panelRect, "Next Button", "ДАЛЕЕ", 38,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(-200f, -160f), new Vector2(360f, 100f));
        var menuButton = MakeButton(panelRect, "To Menu Button", "В МЕНЮ", 38,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(200f, -160f), new Vector2(360f, 100f));

        var panel = canvasGo.AddComponent<LevelCompletePanel>();
        panel.group = group;
        panel.statsLabel = statsLabel;
        panel.hintLabel = hintLabel;
        panel.nextButton = nextButton;
        panel.menuButton = menuButton;

        return panel;
    }

    private static GameOverPanel BuildGameOverPanel()
    {
        var canvasGo = CreateCanvas("Game Over Canvas", 200);
        var group = canvasGo.GetComponent<CanvasGroup>();
        group.alpha = 0f;
        group.interactable = false;
        group.blocksRaycasts = false;

        var dimRect = UiRect("Dim", canvasGo.transform,
            Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        var dim = dimRect.gameObject.AddComponent<Image>();
        dim.color = new Color(0.03f, 0.02f, 0.05f, 0.72f);
        dim.raycastTarget = true;

        var panelRect = UiRect("Game Over Panel", canvasGo.transform,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, 6f), new Vector2(900f, 580f));
        var panelImage = panelRect.gameObject.AddComponent<Image>();
        panelImage.sprite = S("GUI_27");
        panelImage.type = Image.Type.Simple;
        panelImage.color = Color.white;
        panelImage.raycastTarget = false;

        Ribbon(panelRect, "ИГРА ОКОНЧЕНА",
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, 214f), new Vector2(700f, 180f), 50);

        var messageRect = UiRect("Message", panelRect,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, 62f), new Vector2(720f, 110f));
        Txt(messageRect, "Герой пал в бою. Попробуешь ещё раз?", 30, Ink, TextAnchor.MiddleCenter, false);

        var retryButton = MakeButton(panelRect, "Retry Button", "ЗАНОВО", 36,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(-190f, -140f), new Vector2(330f, 96f));
        var menuButton = MakeButton(panelRect, "To Menu Button", "В МЕНЮ", 36,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(190f, -140f), new Vector2(330f, 96f));

        var panel = canvasGo.AddComponent<GameOverPanel>();
        panel.group = group;
        panel.retryButton = retryButton;
        panel.menuButton = menuButton;

        return panel;
    }

    // ─── Элементы UI ────────────────────────────────────────────────────────

    private static void AddPlate(RectTransform rect, Color color)
    {
        var image = rect.gameObject.AddComponent<Image>();
        image.sprite = S("GUI_10");
        image.type = Image.Type.Sliced;
        image.color = color;
        image.raycastTarget = false;
    }

    private static GameObject CreateCanvas(string name, int sortingOrder)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortingOrder;
        canvas.pixelPerfect = false;

        var scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        go.AddComponent<GraphicRaycaster>();
        go.AddComponent<CanvasGroup>();

        return go;
    }

    private static RectTransform UiRect(string name, Transform parent,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 position, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = LayerMask.NameToLayer("UI");

        var rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        return rect;
    }

    private static Text Ribbon(Transform parent, string text,
        Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size, int fontSize)
    {
        var rect = UiRect("Ribbon", parent, anchor, anchor, pivot, position, size);

        var image = rect.gameObject.AddComponent<Image>();
        image.sprite = S(fontSize > 70 ? "GUI_58" : "GUI_68");
        image.type = fontSize > 70 ? Image.Type.Simple : Image.Type.Sliced;
        image.preserveAspect = false;
        image.raycastTarget = false;

        var labelRect = UiRect("Title", rect,
            Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        labelRect.offsetMin = new Vector2(36f, 26f);
        labelRect.offsetMax = new Vector2(-36f, -18f);

        var label = Txt(labelRect, text, fontSize, Cream, TextAnchor.MiddleCenter, true);
        label.resizeTextForBestFit = true;
        label.resizeTextMinSize = 18;
        label.resizeTextMaxSize = fontSize;
        label.horizontalOverflow = HorizontalWrapMode.Wrap;

        return label;
    }

    private static Text Txt(RectTransform rect, string text, int fontSize, Color color,
        TextAnchor alignment, bool outlined)
    {
        var label = rect.gameObject.AddComponent<Text>();
        label.font = _font;
        label.text = text;
        label.fontSize = fontSize;
        label.fontStyle = FontStyle.Bold;
        label.color = color;
        label.alignment = alignment;
        label.supportRichText = true;
        label.raycastTarget = false;
        label.horizontalOverflow = HorizontalWrapMode.Wrap;
        label.verticalOverflow = VerticalWrapMode.Overflow;

        if (outlined)
        {
            var outline = rect.gameObject.AddComponent<Outline>();
            outline.effectColor = OutlineColor;
            outline.effectDistance = new Vector2(2f, -2.5f);
            outline.useGraphicAlpha = true;
        }

        return label;
    }

    private static Button MakeButton(Transform parent, string name, string label, int fontSize,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 position, Vector2 size)
    {
        var rect = UiRect(name, parent, anchorMin, anchorMax, pivot, position, size);

        var image = rect.gameObject.AddComponent<Image>();
        image.sprite = S("GUI_9");
        image.type = Image.Type.Sliced;
        image.color = Color.white;
        image.raycastTarget = true;

        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.transition = Selectable.Transition.ColorTint;

        var colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1f, 1f, 0.8f, 1f);
        colors.pressedColor = new Color(0.82f, 0.88f, 0.7f, 1f);
        colors.selectedColor = new Color(1f, 1f, 0.86f, 1f);
        colors.disabledColor = new Color(0.6f, 0.64f, 0.58f, 0.6f);
        colors.colorMultiplier = 1f;
        colors.fadeDuration = 0.08f;
        button.colors = colors;

        var navigation = button.navigation;
        navigation.mode = Navigation.Mode.Automatic;
        button.navigation = navigation;

        var labelRect = UiRect("Label", rect,
            Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        labelRect.offsetMin = new Vector2(26f, 6f);
        labelRect.offsetMax = new Vector2(-26f, -6f);

        var text = Txt(labelRect, label, fontSize, Cream, TextAnchor.MiddleCenter, true);
        text.resizeTextForBestFit = true;
        text.resizeTextMinSize = 14;
        text.resizeTextMaxSize = fontSize;

        var fx = rect.gameObject.AddComponent<MenuButtonFx>();
        fx.playHoverSound = true;
        fx.playClickSound = true;

        return button;
    }
}
