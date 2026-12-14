using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Сборщик сцены главного меню. Создаёт канвасы, кнопки из набора 2D Casual UI,
/// фон, музыку, настройки и экран выбора уровней.
/// Меню: Tools → Game → Rebuild Main Menu Scene.
/// </summary>
public static class MenuSceneBuilder
{
    private const string ScenePath = "Assets/Scenes/MainMenu.unity";
    private const string UiSheetPath = "Assets/2D Casual UI/Sprite/GUI.png";
    private const string BackgroundPath = "Assets/Sprites/Фон для меню.png";
    private const string MusicPath = "Assets/Sounds/MenuSondtrack.mp3";

    private static readonly Color Ink = new Color(0.10f, 0.16f, 0.07f, 1f);
    private static readonly Color Cream = new Color(1f, 0.97f, 0.86f, 1f);
    private static readonly Color SoftInk = new Color(0.14f, 0.22f, 0.09f, 0.85f);
    private static readonly Color OutlineColor = new Color(0.10f, 0.08f, 0.03f, 0.9f);

    private static Font _font;
    private static Dictionary<string, Sprite> _sprites;

    [MenuItem("Tools/Game/Rebuild Main Menu Scene", false, 10)]
    public static void RebuildFromMenu()
    {
        Build();
    }

    public static void Build()
    {
        LoadAssets();

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        BuildCamera();
        BuildEventSystem();

        BuildAudio();
        BuildBackground();

        var menuManager = BuildMainPage();
        BuildLevelsPage(menuManager);
        var settingsPanel = BuildSettingsPage(menuManager);
        var toast = BuildToast();
        var confirm = BuildConfirm();

        menuManager.toast = toast;
        menuManager.confirm = confirm;
        settingsPanel.toast = toast;
        settingsPanel.confirm = confirm;
        settingsPanel.menu = menuManager;

        Selection.activeGameObject = menuManager.gameObject;

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);

        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(ScenePath, true),
            new EditorBuildSettingsScene("Assets/Scenes/SampleScene.unity", true)
        };

        AssetDatabase.SaveAssets();
        Debug.Log("[MenuSceneBuilder] Сцена меню собрана: " + ScenePath);
    }

    // ─── Ассеты ──────────────────────────────────────────────────────────────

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

        if (_sprites.Count == 0)
            Debug.LogWarning("[MenuSceneBuilder] Не найдены спрайты в " + UiSheetPath);
    }

    private static Sprite S(string name)
    {
        return _sprites != null && _sprites.TryGetValue(name, out var sprite) ? sprite : null;
    }

    private static Sprite LoadSingleSprite(string path)
    {
        foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(path))
        {
            if (asset is Sprite sprite)
                return sprite;
        }

        return null;
    }

    // ─── Каркас сцены ────────────────────────────────────────────────────────

    private static void BuildCamera()
    {
        var cameraGo = new GameObject("Main Camera");
        cameraGo.tag = "MainCamera";
        cameraGo.transform.position = new Vector3(0f, 0f, -10f);

        var camera = cameraGo.AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.07f, 0.05f, 0.12f, 1f);
        camera.orthographic = true;
        camera.orthographicSize = 5.4f;

        cameraGo.AddComponent<AudioListener>();
    }

    private static void BuildEventSystem()
    {
        var eventSystemGo = new GameObject("EventSystem");
        eventSystemGo.AddComponent<EventSystem>();
        var module = eventSystemGo.AddComponent<InputSystemUIInputModule>();
        module.AssignDefaultActions();
        module.deselectOnBackgroundClick = false;
    }

    private static MenuAudio BuildAudio()
    {
        var audioGo = new GameObject("Menu Audio");

        var music = audioGo.AddComponent<AudioSource>();
        music.playOnAwake = false;
        music.loop = true;
        music.spatialBlend = 0f;

        var sfx = audioGo.AddComponent<AudioSource>();
        sfx.playOnAwake = false;
        sfx.loop = false;
        sfx.spatialBlend = 0f;

        var menuAudio = audioGo.AddComponent<MenuAudio>();
        menuAudio.musicSource = music;
        menuAudio.sfxSource = sfx;
        menuAudio.menuMusic = AssetDatabase.LoadAssetAtPath<AudioClip>(MusicPath);

        return menuAudio;
    }

    private static void BuildBackground()
    {
        var canvasGo = CreateCanvas("Background Canvas", 0);
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        var bgRect = Rect("Background", canvasGo.transform,
            Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

        var image = bgRect.gameObject.AddComponent<Image>();
        image.sprite = LoadSingleSprite(BackgroundPath);
        image.color = Color.white;
        image.type = Image.Type.Simple;
        image.preserveAspect = false;
        image.raycastTarget = false;

        var background = bgRect.gameObject.AddComponent<MenuBackground>();
        background.target = bgRect;

        var overlay = Rect("Dim", canvasGo.transform,
            Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        var dim = overlay.gameObject.AddComponent<Image>();
        dim.color = new Color(0.04f, 0.03f, 0.1f, 0.28f);
        dim.raycastTarget = false;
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

    private static MenuPage CreatePage(string name, int sortingOrder)
    {
        var canvasGo = CreateCanvas(name, sortingOrder);
        var content = Rect("Content", canvasGo.transform,
            Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

        var page = canvasGo.AddComponent<MenuPage>();
        page.group = canvasGo.GetComponent<CanvasGroup>();
        page.content = content;
        page.fadeDuration = 0.18f;
        page.slideDistance = 36f;
        page.slideDirection = Vector2.down;

        return page;
    }

    // ─── Страницы ────────────────────────────────────────────────────────────

    private static MenuManager BuildMainPage()
    {
        var page = CreatePage("Main Menu Canvas", 10);
        var content = page.content;

        Ribbon(content, "ЛЕСНЫЕ ГЕРОИ",
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -26f), new Vector2(1240f, 321f), 100);

        var subtitleRect = Rect("Subtitle", content,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -352f), new Vector2(980f, 44f));
        var subtitle = Txt(subtitleRect, "ПРИКЛЮЧЕНИЕ В ЗАКАТНОМ ЛЕСУ", 30, Cream,
            TextAnchor.MiddleCenter, true);
        subtitle.horizontalOverflow = HorizontalWrapMode.Overflow;

        var buttonsRect = Rect("Buttons", content,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, -185f), new Vector2(500f, 0f));

        var layout = buttonsRect.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 18f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        var fitter = buttonsRect.gameObject.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var continueButton = MakeButton(buttonsRect, "Continue Button", "ПРОДОЛЖИТЬ", 40);
        var newGameButton = MakeButton(buttonsRect, "New Game Button", "НОВАЯ ИГРА", 40);
        var levelsButton = MakeButton(buttonsRect, "Levels Button", "УРОВНИ", 40);
        var settingsButton = MakeButton(buttonsRect, "Settings Button", "НАСТРОЙКИ", 40);
        var quitButton = MakeButton(buttonsRect, "Quit Button", "ВЫХОД", 40);

        var versionRect = Rect("Version", content,
            new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f),
            new Vector2(42f, 34f), new Vector2(520f, 28f));
        Txt(versionRect, "ВЕРСИЯ 0.1 · ПРОТОТИП МЕНЮ", 20, new Color(1f, 1f, 1f, 0.62f),
            TextAnchor.MiddleLeft, false);

        var hintRect = Rect("Hint", content,
            new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f),
            new Vector2(-42f, 34f), new Vector2(420f, 28f));
        Txt(hintRect, "ESC — НАЗАД", 20, new Color(1f, 1f, 1f, 0.62f),
            TextAnchor.MiddleRight, false);

        var managerGo = new GameObject("Menu Manager");
        var manager = managerGo.AddComponent<MenuManager>();
        manager.mainPage = page;
        manager.continueButton = continueButton;
        manager.newGameButton = newGameButton;
        manager.levelsButton = levelsButton;
        manager.settingsButton = settingsButton;
        manager.quitButton = quitButton;

        return manager;
    }

    private static void BuildLevelsPage(MenuManager menuManager)
    {
        var page = CreatePage("Level Select Canvas", 20);
        var content = page.content;

        Ribbon(content, "ВЫБОР УРОВНЯ",
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -28f), new Vector2(820f, 212f), 58);

        var progressRect = Rect("Progress", content,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -252f), new Vector2(700f, 38f));
        var progressLabel = Txt(progressRect, "ПРОЙДЕНО 0 ИЗ 5", 26, Cream,
            TextAnchor.MiddleCenter, true);
        progressLabel.horizontalOverflow = HorizontalWrapMode.Overflow;

        var plateRect = Rect("Levels Plate", content,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, 26f), new Vector2(1500f, 440f));
        var plate = plateRect.gameObject.AddComponent<Image>();
        plate.sprite = S("GUI_10");
        plate.type = Image.Type.Sliced;
        plate.color = new Color(0.06f, 0.1f, 0.05f, 0.66f);
        plate.raycastTarget = false;

        var cards = new LevelCard[ProgressStore.LevelCount];
        for (int i = 0; i < cards.Length; i++)
        {
            float x = (i - (cards.Length - 1) * 0.5f) * 240f;
            cards[i] = BuildLevelCard(content, menuManager, i + 1, new Vector2(x, 44f));
        }

        var backButton = MakeButton(content, "Levels Back Button", "НАЗАД", 32,
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
            new Vector2(0f, 54f), new Vector2(320f, 84f));

        menuManager.levelsPage = page;
        menuManager.levelCards = cards;
        menuManager.levelsProgressLabel = progressLabel;
        menuManager.levelsBackButton = backButton;
    }

    private static SettingsPanel BuildSettingsPage(MenuManager menuManager)
    {
        var page = CreatePage("Settings Canvas", 30);
        var content = page.content;

        var panelRect = Rect("Settings Panel", content,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, -6f), new Vector2(980f, 650f));
        var panelImage = panelRect.gameObject.AddComponent<Image>();
        panelImage.sprite = S("GUI_27");
        panelImage.type = Image.Type.Simple;
        panelImage.color = Color.white;
        panelImage.raycastTarget = false;

        Ribbon(panelRect, "НАСТРОЙКИ",
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, 258f), new Vector2(560f, 162f), 46);

        var musicValue = BuildSettingsRow(panelRect, "МУЗЫКА", 118f, out var musicSlider);
        var sfxValue = BuildSettingsRow(panelRect, "ЗВУКИ", 16f, out var sfxSlider);

        BuildSettingsLabel(panelRect, "ПОЛНЫЙ ЭКРАН", -86f);
        var fullscreenToggle = BuildToggle(panelRect, "Fullscreen Toggle", new Vector2(390f, -86f));

        BuildSettingsLabel(panelRect, "V-SYNC", -188f);
        var vsyncToggle = BuildToggle(panelRect, "VSync Toggle", new Vector2(390f, -188f));

        var resetButton = MakeButton(panelRect, "Reset Progress Button", "СБРОСИТЬ ПРОГРЕСС", 24,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(-236f, -268f), new Vector2(330f, 82f));

        var backButton = MakeButton(panelRect, "Settings Back Button", "НАЗАД", 30,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(270f, -268f), new Vector2(280f, 82f));

        var settings = panelRect.gameObject.AddComponent<SettingsPanel>();
        settings.musicSlider = musicSlider;
        settings.sfxSlider = sfxSlider;
        settings.musicValueLabel = musicValue;
        settings.sfxValueLabel = sfxValue;
        settings.fullscreenToggle = fullscreenToggle;
        settings.vsyncToggle = vsyncToggle;
        settings.resetProgressButton = resetButton;
        settings.backButton = backButton;

        menuManager.settingsPage = page;
        menuManager.settingsBackButton = backButton;
        menuManager.settingsFirstControl = musicSlider;

        return settings;
    }

    private static Text BuildSettingsRow(RectTransform panel, string label, float y, out Slider slider)
    {
        BuildSettingsLabel(panel, label, y);
        slider = BuildSlider(panel, label + " Slider", new Vector2(90f, y));

        var valueRect = Rect(label + " Value", panel,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(382f, y), new Vector2(96f, 44f));
        return Txt(valueRect, "100%", 28, Ink, TextAnchor.MiddleCenter, false);
    }

    private static void BuildSettingsLabel(RectTransform panel, string text, float y)
    {
        var rect = Rect(text + " Label", panel,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(-262f, y), new Vector2(330f, 46f));
        var label = Txt(rect, text, 30, Ink, TextAnchor.MiddleLeft, false);
        label.horizontalOverflow = HorizontalWrapMode.Overflow;
    }

    private static Toast BuildToast()
    {
        var canvasGo = CreateCanvas("Toast Canvas", 100);
        var group = canvasGo.GetComponent<CanvasGroup>();

        var plateRect = Rect("Toast Plate", canvasGo.transform,
            new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
            new Vector2(-36f, -36f), new Vector2(560f, 92f));
        var plate = plateRect.gameObject.AddComponent<Image>();
        plate.sprite = S("GUI_10");
        plate.type = Image.Type.Sliced;
        plate.color = new Color(0.07f, 0.13f, 0.06f, 0.95f);
        plate.raycastTarget = false;

        var labelRect = Rect("Toast Label", plateRect,
            Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        labelRect.offsetMin = new Vector2(28f, 8f);
        labelRect.offsetMax = new Vector2(-28f, -8f);
        var label = Txt(labelRect, "Сообщение", 24, Cream, TextAnchor.MiddleLeft, false);
        label.resizeTextForBestFit = true;
        label.resizeTextMinSize = 14;
        label.resizeTextMaxSize = 24;

        var toast = canvasGo.AddComponent<Toast>();
        toast.group = group;
        toast.label = label;
        toast.plate = plateRect;

        return toast;
    }

    private static ConfirmDialog BuildConfirm()
    {
        var canvasGo = CreateCanvas("Confirm Canvas", 200);
        var group = canvasGo.GetComponent<CanvasGroup>();

        var backdropRect = Rect("Backdrop", canvasGo.transform,
            Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        var backdrop = backdropRect.gameObject.AddComponent<Image>();
        backdrop.color = new Color(0.02f, 0.02f, 0.04f, 0.7f);
        backdrop.raycastTarget = true;
        var backdropButton = backdropRect.gameObject.AddComponent<Button>();
        backdropButton.targetGraphic = backdrop;
        backdropButton.transition = Selectable.Transition.None;

        var panelRect = Rect("Dialog Panel", canvasGo.transform,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, 6f), new Vector2(720f, 478f));
        var panelImage = panelRect.gameObject.AddComponent<Image>();
        panelImage.sprite = S("GUI_27");
        panelImage.type = Image.Type.Simple;
        panelImage.color = Color.white;
        panelImage.raycastTarget = false;

        var title = Ribbon(panelRect, "ПОДТВЕРЖДЕНИЕ",
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, 196f), new Vector2(480f, 139f), 30);

        var messageRect = Rect("Message", panelRect,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, 22f), new Vector2(610f, 150f));
        var message = Txt(messageRect, "Текст подтверждения", 28, Ink, TextAnchor.MiddleCenter, false);

        var confirmButton = MakeButton(panelRect, "Confirm Button", "ДА", 30,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(-160f, -168f), new Vector2(260f, 80f));
        var cancelButton = MakeButton(panelRect, "Cancel Button", "НЕТ", 30,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(160f, -168f), new Vector2(260f, 80f));

        var dialog = canvasGo.AddComponent<ConfirmDialog>();
        dialog.group = group;
        dialog.titleLabel = title;
        dialog.messageLabel = message;
        dialog.confirmLabel = confirmButton.GetComponentInChildren<Text>();
        dialog.cancelLabel = cancelButton.GetComponentInChildren<Text>();
        dialog.confirmButton = confirmButton;
        dialog.cancelButton = cancelButton;
        dialog.backdropButton = backdropButton;

        group.alpha = 0f;
        group.interactable = false;
        group.blocksRaycasts = false;

        return dialog;
    }

    // ─── Элементы UI ─────────────────────────────────────────────────────────

    private static RectTransform Rect(string name, Transform parent,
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
        var rect = Rect("Ribbon", parent, anchor, anchor, pivot, position, size);

        var image = rect.gameObject.AddComponent<Image>();
        image.sprite = S(fontSize > 70 ? "GUI_58" : "GUI_68");
        image.type = fontSize > 70 ? Image.Type.Simple : Image.Type.Sliced;
        image.preserveAspect = false;
        image.raycastTarget = false;

        var labelRect = Rect("Title", rect,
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
        TextAnchor alignment, bool outlined, FontStyle style = FontStyle.Bold)
    {
        var label = rect.gameObject.AddComponent<Text>();
        label.font = _font;
        label.text = text;
        label.fontSize = fontSize;
        label.fontStyle = style;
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

    private static Button MakeButton(Transform parent, string name, string label, int fontSize)
    {
        return MakeButton(parent, name, label, fontSize,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(500f, 104f));
    }

    private static Button MakeButton(Transform parent, string name, string label, int fontSize,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 position, Vector2 size)
    {
        var rect = Rect(name, parent, anchorMin, anchorMax, pivot, position, size);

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

        var labelRect = Rect("Label", rect,
            Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        labelRect.offsetMin = new Vector2(26f, 6f);
        labelRect.offsetMax = new Vector2(-26f, -6f);

        var text = Txt(labelRect, label, fontSize, Cream, TextAnchor.MiddleCenter, true);
        text.resizeTextForBestFit = true;
        text.resizeTextMinSize = 14;
        text.resizeTextMaxSize = fontSize;

        var layoutElement = rect.gameObject.AddComponent<LayoutElement>();
        layoutElement.preferredHeight = size.y;
        layoutElement.minHeight = size.y;
        layoutElement.preferredWidth = size.x;

        var fx = rect.gameObject.AddComponent<MenuButtonFx>();
        fx.playHoverSound = true;
        fx.playClickSound = true;

        return button;
    }

    private static Slider BuildSlider(Transform parent, string name, Vector2 position)
    {
        var rect = Rect(name, parent,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            position, new Vector2(420f, 44f));

        var backgroundRect = Rect("Background", rect,
            Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        var background = backgroundRect.gameObject.AddComponent<Image>();
        background.sprite = S("GUI_12");
        background.type = Image.Type.Sliced;
        background.color = new Color(0.12f, 0.19f, 0.11f, 0.9f);
        background.raycastTarget = true;

        var fillAreaRect = Rect("Fill Area", rect,
            new Vector2(0f, 0.28f), new Vector2(1f, 0.72f), new Vector2(0.5f, 0.5f),
            Vector2.zero, Vector2.zero);
        fillAreaRect.offsetMin = new Vector2(18f, 0f);
        fillAreaRect.offsetMax = new Vector2(-18f, 0f);

        var fillRect = Rect("Fill", fillAreaRect,
            Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        var fill = fillRect.gameObject.AddComponent<Image>();
        fill.sprite = S("GUI_13");
        fill.type = Image.Type.Sliced;
        fill.color = new Color(0.62f, 0.9f, 0.34f, 1f);
        fill.raycastTarget = false;

        var handleAreaRect = Rect("Handle Slide Area", rect,
            Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        handleAreaRect.offsetMin = new Vector2(22f, 0f);
        handleAreaRect.offsetMax = new Vector2(-22f, 0f);

        var handleRect = Rect("Handle", handleAreaRect,
            new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0.5f, 0.5f),
            Vector2.zero, new Vector2(46f, 0f));
        var handle = handleRect.gameObject.AddComponent<Image>();
        handle.sprite = S("GUI_14");
        handle.type = Image.Type.Simple;
        handle.color = Color.white;
        handle.raycastTarget = true;

        var slider = rect.gameObject.AddComponent<Slider>();
        slider.fillRect = fillRect;
        slider.handleRect = handleRect;
        slider.targetGraphic = handle;
        slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.wholeNumbers = false;
        slider.value = 0.65f;

        var colors = slider.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1f, 1f, 0.85f, 1f);
        colors.pressedColor = new Color(0.85f, 0.9f, 0.76f, 1f);
        colors.selectedColor = colors.highlightedColor;
        colors.fadeDuration = 0.08f;
        slider.colors = colors;

        return slider;
    }

    private static Toggle BuildToggle(Transform parent, string name, Vector2 position)
    {
        var rect = Rect(name, parent,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            position, new Vector2(66f, 66f));

        var background = rect.gameObject.AddComponent<Image>();
        background.sprite = S("GUI_52");
        background.type = Image.Type.Sliced;
        background.color = Color.white;
        background.raycastTarget = true;

        var checkRect = Rect("Checkmark", rect,
            Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        checkRect.offsetMin = new Vector2(13f, 13f);
        checkRect.offsetMax = new Vector2(-13f, -13f);

        var checkmark = checkRect.gameObject.AddComponent<Image>();
        checkmark.sprite = S("GUI_66");
        checkmark.type = Image.Type.Simple;
        checkmark.color = new Color(0.1f, 0.18f, 0.05f, 1f);
        checkmark.raycastTarget = false;

        var toggle = rect.gameObject.AddComponent<Toggle>();
        toggle.targetGraphic = background;
        toggle.graphic = checkmark;
        toggle.isOn = true;
        toggle.transition = Selectable.Transition.ColorTint;

        var colors = toggle.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1f, 1f, 0.82f, 1f);
        colors.pressedColor = new Color(0.82f, 0.88f, 0.7f, 1f);
        colors.selectedColor = new Color(1f, 1f, 0.86f, 1f);
        colors.fadeDuration = 0.08f;
        toggle.colors = colors;

        var fx = rect.gameObject.AddComponent<MenuButtonFx>();
        fx.playHoverSound = true;
        fx.playClickSound = false;

        return toggle;
    }

    private static LevelCard BuildLevelCard(Transform parent, MenuManager manager, int level, Vector2 position)
    {
        var rect = Rect("Level " + level, parent,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            position, new Vector2(200f, 200f));

        var cardImage = rect.gameObject.AddComponent<Image>();
        cardImage.sprite = S("GUI_52");
        cardImage.type = Image.Type.Sliced;
        cardImage.color = Color.white;
        cardImage.raycastTarget = true;

        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = cardImage;
        button.transition = Selectable.Transition.ColorTint;

        var colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1f, 1f, 0.8f, 1f);
        colors.pressedColor = new Color(0.82f, 0.88f, 0.7f, 1f);
        colors.selectedColor = new Color(1f, 1f, 0.86f, 1f);
        colors.disabledColor = new Color(0.6f, 0.64f, 0.58f, 0.6f);
        colors.fadeDuration = 0.08f;
        button.colors = colors;

        var numberRect = Rect("Number", rect,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, 22f), new Vector2(160f, 110f));
        var number = Txt(numberRect, level.ToString(), 92, Ink, TextAnchor.MiddleCenter, false);

        var captionRect = Rect("Caption", rect,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, -52f), new Vector2(170f, 24f));
        Txt(captionRect, "УРОВЕНЬ", 18, SoftInk, TextAnchor.MiddleCenter, false);

        var completedBadge = MakeBadge(rect, "Completed", new Vector2(66f, 66f), "GUI_14", "GUI_66");
        var lockBadge = MakeBadge(rect, "Locked", new Vector2(66f, 66f), "GUI_15", "GUI_0");

        var fx = rect.gameObject.AddComponent<MenuButtonFx>();
        fx.playHoverSound = true;
        fx.playClickSound = false;

        var card = rect.gameObject.AddComponent<LevelCard>();
        card.level = level;
        card.menu = manager;
        card.button = button;
        card.cardImage = cardImage;
        card.numberLabel = number;
        card.lockBadge = lockBadge;
        card.completedBadge = completedBadge;

        return card;
    }

    private static GameObject MakeBadge(Transform parent, string name, Vector2 position,
        string circleSprite, string iconSprite)
    {
        var badgeRect = Rect(name + " Badge", parent,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
            position, new Vector2(56f, 56f));

        var circle = badgeRect.gameObject.AddComponent<Image>();
        circle.sprite = S(circleSprite);
        circle.type = Image.Type.Simple;
        circle.color = Color.white;
        circle.raycastTarget = false;

        var iconRect = Rect(name + " Icon", badgeRect,
            Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        iconRect.offsetMin = new Vector2(9f, 9f);
        iconRect.offsetMax = new Vector2(-9f, -9f);

        var icon = iconRect.gameObject.AddComponent<Image>();
        icon.sprite = S(iconSprite);
        icon.type = Image.Type.Simple;
        icon.preserveAspect = true;
        icon.color = new Color(0.12f, 0.18f, 0.07f, 1f);
        icon.raycastTarget = false;

        return badgeRect.gameObject;
    }
}
