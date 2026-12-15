using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class GameUIBuilder
{
    private const string UiScenePath = "Assets/Scenes/UI.unity";
    private const string ConceptScenePath = "Assets/Scenes/ConceptScene.unity";
    private const string PrefabPath = "Assets/Prefabs/GameUI.prefab";

    private const string PackHud = "Assets/Layer Lab/GUI Pro-MinimalGame/Theme_Dark/Sprites/HUD";
    private const string PackCommon = "Assets/Layer Lab/GUI Pro-MinimalGame/Shared/Sprite_Common";
    private const string PackIcons = "Assets/Layer Lab/GUI Pro-MinimalGame/Shared/Icons/UniqueIcon/128";
    private const string IconFolder = "Assets/UI/Icons";

    private const float RefWidth = 2160f;
    private const float RefHeight = 1080f;

    private static TMP_FontAsset cachedFont;
    private static Material cachedFontMaterial;

    [MenuItem("JumpGuy/UI/1. Build GameUI Prefab")]
    public static void BuildPrefab()
    {
        Scene uiScene = SceneManager.GetSceneByPath(UiScenePath);
        if (!uiScene.isLoaded)
        {
            uiScene = EditorSceneManager.OpenScene(UiScenePath, OpenSceneMode.Additive);
        }

        GameObject sourceCanvas = FindRoot(uiScene, "Canvas");
        if (sourceCanvas == null)
        {
            Debug.LogError("[GameUIBuilder] source Canvas not found in " + UiScenePath);
            return;
        }

        Canvas sourceCanvasComponent = sourceCanvas.GetComponent<Canvas>();

        GameObject root = new GameObject("GameUI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        canvas.pixelPerfect = false;

        CanvasScaler scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(RefWidth, RefHeight);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0f;

        List<GameObject> copies = new List<GameObject>();
        for (int i = 0; i < sourceCanvas.transform.childCount; i++)
        {
            GameObject copy = Object.Instantiate(sourceCanvas.transform.GetChild(i).gameObject);
            copy.name = sourceCanvas.transform.GetChild(i).gameObject.name;
            copy.transform.SetParent(root.transform, false);
            copies.Add(copy);
        }

        TextMeshProUGUI[] sourceTexts = sourceCanvas.GetComponentsInChildren<TextMeshProUGUI>(true);
        for (int i = 0; i < sourceTexts.Length; i++)
        {
            if (sourceTexts[i].font == null) continue;

            cachedFont = sourceTexts[i].font;
            cachedFontMaterial = sourceTexts[i].fontSharedMaterial;
            break;
        }

        Debug.Log("[GameUIBuilder] copied " + copies.Count + " canvas children, font=" + (cachedFont != null ? cachedFont.name : "none"));

        RemoveLegacyComponents(root);
        ReplaceSprites(root);
        EnsureButtons(root);
        StripMainPanelBackgrounds(root);
        CleanupShopCurrencyBars(root);
        ApplyVersionLabel(root);

        BuildHud(root);
        BuildStatsPanel(root);
        BuildDevStatsPanel(root);

        WirePanels(root);
        WireShopNavigation(root);
        WireProfile(root);
        WireHearts(root);
        WireHighScore(root);
        WireResourceBars(root);
        WireHud(root);
        WireLootBoxes(root);
        WireAdRemove(root);
        WireDevMode(root);
        WireSettingsSwitches(root);
        WireRunButton(root);
        WireDeathPanel(root);
        BakePressAnimations(root);
        WireProfileAvatar(root);
        ApplyLayerOrder(root);

        EnsureFolder("Assets/Prefabs");
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath, out bool success);
        Object.DestroyImmediate(root);

        if (success) Debug.Log("[GameUIBuilder] prefab saved: " + PrefabPath);
        else Debug.LogError("[GameUIBuilder] prefab save failed");

        EditorSceneManager.CloseScene(uiScene, true);
        EditorSceneManager.SaveOpenScenes();

        Selection.activeObject = prefab;
    }

    [MenuItem("JumpGuy/UI/4. Debug Play Mode")]
    public static void DebugPlayMode()
    {
        EditorApplication.playModeStateChanged -= OnPlayModeChanged;
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
        EditorApplication.isPlaying = true;
    }

    private static void OnPlayModeChanged(PlayModeStateChange state)
    {
        Debug.Log("[GameUIBuilder] PlayModeStateChange: " + state);

        if (state == PlayModeStateChange.ExitingEditMode || state == PlayModeStateChange.EnteredPlayMode)
        {
            Scene concept = SceneManager.GetActiveScene();
            Debug.Log("[GameUIBuilder] active scene at " + state + ": " + concept.name + " path=" + concept.path);

            GameObject[] roots = concept.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                Debug.Log("[GameUIBuilder]   root " + roots[i].name + " active=" + roots[i].activeSelf);
            }
        }

        if (state == PlayModeStateChange.ExitingPlayMode)
        {
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
        }
    }

    [MenuItem("JumpGuy/UI/2. Install Into ConceptScene")]
    public static void InstallIntoConceptScene()
    {
        Scene concept = EditorSceneManager.GetSceneByPath(ConceptScenePath);
        bool wasLoaded = concept.isLoaded;

        if (!wasLoaded) concept = EditorSceneManager.OpenScene(ConceptScenePath, OpenSceneMode.Single);

        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        if (prefab == null)
        {
            Debug.LogError("[GameUIBuilder] prefab missing, run step 1 first");
            return;
        }

        GameObject oldCanvas = FindRoot(concept, "Canvas");
        if (oldCanvas != null)
        {
            GameObject boosterPanel = oldCanvas.transform.Find("BoosterPanel") != null
                ? oldCanvas.transform.Find("BoosterPanel").gameObject
                : null;

            if (boosterPanel != null) boosterPanel.transform.SetParent(null, true);

            string[] legacy = new string[] { "FPS text", "Speed index text", "Phase Text", "HUDPanel", "StatsPanel", "Button (Legacy)", "Button (Legacy) (1)" };
            for (int i = 0; i < legacy.Length; i++)
            {
                Transform found = oldCanvas.transform.Find(legacy[i]);
                if (found != null) Object.DestroyImmediate(found.gameObject);
            }

            StripComponent<MainMenuUiController>(oldCanvas);
            StripComponent<GameMenuUIController>(oldCanvas);
            StripLegacyComponents(oldCanvas);
            if (boosterPanel == null) Object.DestroyImmediate(oldCanvas);
        }

        GameObject existingUI = FindRoot(concept, "GameUI");
        if (existingUI != null) Object.DestroyImmediate(existingUI);

        GameObject gameManager = FindRoot(concept, "GameManager");
        if (gameManager != null) StripLegacyComponents(gameManager);

        GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, concept);
        instance.name = "GameUI";

        if (gameManager != null)
        {
            if (gameManager.GetComponent<PlayerDataManager>() == null)
                gameManager.AddComponent<PlayerDataManager>();

            if (gameManager.GetComponent<RunWallet>() == null)
                gameManager.AddComponent<RunWallet>();
        }
        else
        {
            Debug.LogError("[GameUIBuilder] GameManager not found in ConceptScene");
        }

        EditorSceneManager.MarkSceneDirty(concept);
        EditorSceneManager.SaveScene(concept);
        AssetDatabase.SaveAssets();

        Debug.Log("[GameUIBuilder] GameUI installed into ConceptScene");
    }

    [MenuItem("JumpGuy/UI/3. Verify")]
    public static void Verify()
    {
        Scene concept = SceneManager.GetSceneByPath(ConceptScenePath);
        if (!concept.isLoaded) concept = EditorSceneManager.OpenScene(ConceptScenePath, OpenSceneMode.Single);

        GameObject instance = FindRoot(concept, "GameUI");
        if (instance == null) { Debug.LogError("[GameUIBuilder] GameUI not installed"); return; }

        Debug.Log("[GameUIBuilder] panels/components on GameUI: " + instance.GetComponentsInChildren<MonoBehaviour>(true).Length);

        foreach (UIPanel p in instance.GetComponentsInChildren<UIPanel>(true))
        {
            Debug.Log("[GameUIBuilder] panel " + p.name + " type=" + p.panelType + " close=" + (p.closeButton != null) + " popup=" + (p.popup != null) + " active=" + p.gameObject.activeSelf);
        }

        UIPanelRegistry registry = instance.GetComponent<UIPanelRegistry>();
        if (registry != null)
        {
            Debug.Log("[GameUIBuilder] registry bindings=" + (registry.bindings != null ? registry.bindings.Length : 0) + " panels=" + (registry.panels != null ? registry.panels.Length : 0));
        }

        Button[] buttons = instance.GetComponentsInChildren<Button>(true);
        int animated = 0;
        for (int i = 0; i < buttons.Length; i++)
        {
            if (buttons[i].GetComponent<UIButtonPress>() != null) animated++;
        }

        Debug.Log("[GameUIBuilder] buttons=" + buttons.Length + " pressAnimated=" + animated);

        GameObject hud = UITools.FindPath(instance.transform, "HUDPanel") != null ? UITools.FindPath(instance.transform, "HUDPanel").gameObject : null;
        Debug.Log("[GameUIBuilder] HUD=" + (hud != null ? "ok" : "MISSING"));

        GameObject devStats = UITools.FindPath(instance.transform, "DevStatsPanel") != null ? UITools.FindPath(instance.transform, "DevStatsPanel").gameObject : null;
        Debug.Log("[GameUIBuilder] DevStatsPanel=" + (devStats != null ? "ok" : "MISSING"));

        GameObject stats = UITools.FindPath(instance.transform, "StatsPanel") != null ? UITools.FindPath(instance.transform, "StatsPanel").gameObject : null;
        Debug.Log("[GameUIBuilder] StatsPanel=" + (stats != null ? "ok" : "MISSING"));

        GameObject gameManager = FindRoot(concept, "GameManager");
        if (gameManager != null)
        {
            Debug.Log("[GameUIBuilder] PlayerDataManager=" + (gameManager.GetComponent<PlayerDataManager>() != null) + " RunWallet=" + (gameManager.GetComponent<RunWallet>() != null));
        }
    }

    private static void RemoveLegacyComponents(GameObject root)
    {
        LayerLab.CasualGame.PanelView[] views = root.GetComponentsInChildren<LayerLab.CasualGame.PanelView>(true);
        for (int i = 0; i < views.Length; i++) Object.DestroyImmediate(views[i]);
    }

    // На левой и правой панелях меню остаётся только иконка с фоном.
    private static void StripMainPanelBackgrounds(GameObject root)
    {
        string[] panels = new string[] { "LeftMainPanel", "RightMainPanel" };
        int stripped = 0;

        for (int i = 0; i < panels.Length; i++)
        {
            Transform panel = root.transform.Find(panels[i]);
            if (panel == null) continue;

            Image image = panel.GetComponent<Image>();
            if (image != null)
            {
                Object.DestroyImmediate(image);
                stripped++;
            }

            GraphicRaycaster raycaster = panel.GetComponent<GraphicRaycaster>();
            if (raycaster != null) Object.DestroyImmediate(raycaster);
        }

        Debug.Log("[GameUIBuilder] main panel backgrounds stripped: " + stripped);
    }

    // В магазине валютные бары шли тройкой: Coin / Gem / GemStone.
    // GemStone — дубликат Gem, у него не было ResourceBarUI, поэтому он
    // навсегда оставался с текстом-заглушкой 999.
    // Плюс у Coin/Gem было ДВА текста в одной области: управляемый
    // Icon/Text (TMP) и неуправляемый Text (TMP) с зашитой заглушкой 999,
    // из-за чего цифры накладывались друг на друга. Оставляем просторный
    // Text (TMP) (он же становится valueText) и убираем тесный Icon/Text (TMP).
    // Вызывается ДО WireResourceBars, поэтому опознаём по имени, а не по компоненту.
    private static void CleanupShopCurrencyBars(GameObject root)
    {
        Transform group = UITools.FindPath(root.transform, "Shop/Shop_List/ResourceBar_Group (1)");
        if (group == null) { Debug.LogWarning("[GameUIBuilder] shop currency group missing"); return; }

        int removed = 0;
        for (int i = group.childCount - 1; i >= 0; i--)
        {
            Transform child = group.GetChild(i);
            if (child.name.Contains("GemStone"))
            {
                Object.DestroyImmediate(child.gameObject);
                removed++;
                continue;
            }

            Transform roomy = child.Find("Text (TMP)");
            Transform cramped = child.Find("Icon/Text (TMP)");
            if (roomy == null || cramped == null) continue;

            Object.DestroyImmediate(cramped.gameObject);
            removed++;
        }

        Debug.Log("[GameUIBuilder] shop currency bars cleaned: removed=" + removed);
    }

    private static void ApplyVersionLabel(GameObject root)
    {
        Transform version = UITools.FindPath(root.transform, "Settings/Popup/Text_Version");
        if (version == null) { Debug.LogWarning("[GameUIBuilder] Text_Version missing"); return; }

        TextMeshProUGUI text = version.GetComponent<TextMeshProUGUI>();
        if (text != null) text.text = "Version 0.2";
    }

    private static void ReplaceSprites(GameObject root)
    {
        Sprite chip = LoadSprite(IconFolder + "/Chip.png");
        Sprite rareChip = LoadSprite(IconFolder + "/RareChip.png");
        Sprite box1 = LoadSprite(IconFolder + "/LootBox1.png");
        Sprite box2 = LoadSprite(IconFolder + "/LootBox2.png");
        Sprite box3 = LoadSprite(IconFolder + "/LootBox3.png");
        Sprite box4 = LoadSprite(IconFolder + "/LootBox4.png");

        int replaced = 0;
        Image[] images = root.GetComponentsInChildren<Image>(true);
        for (int i = 0; i < images.Length; i++)
        {
            Image image = images[i];
            if (image.sprite == null) continue;

            Sprite target = null;
            switch (image.sprite.name)
            {
                case "ResourceBar_Icon_Gold": target = chip; break;
                case "ResourceBar_Icon_Gem": target = rareChip; break;
                case "ResourceBar_Icon_GemStone_Blue": target = rareChip; break;
                case "Economy_Gem_04_Red": target = rareChip; break;
                case "Economy_Gem_04_Purple": target = rareChip; break;
                case "Economy_Gem_04_Blue": target = rareChip; break;
                case "Economy_Gem_04_Green": target = rareChip; break;
                case "Economy_Gem_04_Yellow": target = rareChip; break;
                case "Chest_01_Wood": target = box3; break;
                case "Chest_01_Silver": target = box2; break;
                case "Chest_01_Gold": target = box1; break;
                case "Chest_01_Wood_Open": target = box3; break;
                case "Chest_01_Silver_Open": target = box2; break;
                case "Chest_01_Gold_Open": target = box1; break;
                case "Item_Chest_01_Purple": target = box4; break;
                case "Item_Chest_01_Red": target = box1; break;
            }

            if (target == null) continue;

            image.sprite = target;
            replaced++;
        }

        Image boxesIcon = UITools.ImageAt(root.transform, "RightMainPanel/Button_Boxes/Image");
        if (boxesIcon != null && box2 != null) boxesIcon.sprite = box2;

        Debug.Log("[GameUIBuilder] sprite swaps: " + replaced);
    }

    private static void EnsureButtons(GameObject root)
    {
        List<Transform> candidates = new List<Transform>();
        CollectButtonNodes(root.transform, candidates);

        int added = 0;
        for (int i = 0; i < candidates.Count; i++)
        {
            Transform node = candidates[i];
            if (node.GetComponent<Button>() != null) continue;

            Image target = node.GetComponent<Image>();
            if (target == null)
            {
                Transform bg = node.Find("Bg");
                if (bg != null) target = bg.GetComponent<Image>();
            }
            if (target == null) target = node.GetComponentInChildren<Image>(true);
            if (target == null) continue;

            Button button = node.gameObject.AddComponent<Button>();
            button.targetGraphic = target;
            button.transition = Selectable.Transition.None;
            added++;
        }

        Debug.Log("[GameUIBuilder] buttons added: " + added + " of " + candidates.Count + " candidates");
    }

    private static void CollectButtonNodes(Transform node, List<Transform> output)
    {
        bool reactable = (node.name.StartsWith("Button_") || node.name.StartsWith("Tab_")) && !HasButtonAncestor(node) && !IsTabContainer(node);

        if (reactable) output.Add(node);

        for (int i = 0; i < node.childCount; i++)
        {
            CollectButtonNodes(node.GetChild(i), output);
        }
    }

    private static bool IsTabContainer(Transform node)
    {
        return node.name == "Tab_01_BottomFlushMenu" || node.name == "Tab_03_BoxMenu_Text";
    }

    private static bool HasButtonAncestor(Transform node)
    {
        Transform parent = node.parent;
        while (parent != null)
        {
            if (parent.name.StartsWith("Button_") || parent.name.StartsWith("Tab_")) return true;
            parent = parent.parent;
        }

        return false;
    }

    private static void BuildHud(GameObject root)
    {
        Sprite barBg = LoadSprite(PackHud + "/ResourceBar_Bg.png");
        Sprite chip = LoadSprite(IconFolder + "/Chip.png");
        Sprite rareChip = LoadSprite(IconFolder + "/RareChip.png");
        Sprite trophy = LoadSprite(PackIcons + "/UI_Rewards_Trophy_01_Gold.png");

        GameObject hud = NewRect("HUDPanel", root.transform);
        RectTransform hudRt = hud.GetComponent<RectTransform>();
        hudRt.anchorMin = new Vector2(1f, 1f);
        hudRt.anchorMax = new Vector2(1f, 1f);
        hudRt.pivot = new Vector2(1f, 1f);
        hudRt.anchoredPosition = new Vector2(-24f, -24f);
        hudRt.sizeDelta = new Vector2(360f, 260f);

        VerticalLayoutGroup layout = hud.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 12f;
        layout.childAlignment = TextAnchor.UpperRight;
        layout.childControlWidth = true;
        layout.childControlHeight = false;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        GameObject scoreBar = MakeBar("ScoreBar", hud.transform, barBg, trophy, "0", new Color(1f, 1f, 1f, 0.72f));
        GameObject coinsBar = MakeBar("CoinsBar", hud.transform, barBg, chip, "0", new Color(1f, 1f, 1f, 0.72f));
        GameObject rareBar = MakeBar("RareCoinsBar", hud.transform, barBg, rareChip, "0", new Color(1f, 1f, 1f, 0.72f));

        hud.SetActive(false);
        Debug.Log("[GameUIBuilder] HUD built with " + hud.transform.childCount + " bars");
    }

    private static GameObject MakeBar(string name, Transform parent, Sprite background, Sprite icon, string value, Color backgroundColor)
    {
        GameObject bar = NewRect(name, parent);
        LayoutElement element = bar.AddComponent<LayoutElement>();
        element.preferredHeight = 76f;
        element.minHeight = 76f;

        GameObject bg = NewRect("Bg", bar.transform);
        Stretch(bg, 0f);
        Image bgImage = bg.AddComponent<Image>();
        bgImage.sprite = background;
        bgImage.type = Image.Type.Sliced;
        bgImage.color = backgroundColor;
        bgImage.raycastTarget = false;

        GameObject iconGo = NewRect("Icon", bar.transform);
        RectTransform iconRt = iconGo.GetComponent<RectTransform>();
        iconRt.anchorMin = new Vector2(0f, 0.5f);
        iconRt.anchorMax = new Vector2(0f, 0.5f);
        iconRt.pivot = new Vector2(0f, 0.5f);
        iconRt.anchoredPosition = new Vector2(14f, 0f);
        iconRt.sizeDelta = new Vector2(56f, 56f);
        Image iconImage = iconGo.AddComponent<Image>();
        iconImage.sprite = icon;
        iconImage.preserveAspect = true;
        iconImage.raycastTarget = false;

        GameObject textGo = NewRect("Text (TMP)", bar.transform);
        RectTransform textRt = textGo.GetComponent<RectTransform>();
        textRt.anchorMin = new Vector2(0f, 0f);
        textRt.anchorMax = new Vector2(1f, 1f);
        textRt.offsetMin = new Vector2(82f, 0f);
        textRt.offsetMax = new Vector2(-14f, 0f);

        TextMeshProUGUI text = textGo.AddComponent<TextMeshProUGUI>();
        ApplyFont(text, 44f);
        text.text = value;
        text.alignment = TextAlignmentOptions.Left;
        text.color = Color.white;
        text.raycastTarget = false;

        return bar;
    }

    private static void BuildStatsPanel(GameObject root)
    {
        Sprite popupBg = LoadSprite(PackCommon + "/Popup/Popup_Box_01~03_White_Bg.png");
        Sprite popupBorder = LoadSprite(PackCommon + "/Popup/Popup_Box_01~03_White_Border.png");
        Sprite popupInner = LoadSprite(PackCommon + "/Popup/Popup_Box_01_White_InnerBorder.png");
        Sprite titleSprite = LoadSprite(LoadSpritePath("Title_Tapered_01"));
        Sprite buttonBgSprite = LoadSprite(PackCommon + "/Button/Button_02_White_Bg.png");
        Sprite buttonLight = LoadSprite(PackCommon + "/Button/Button_02_White_Light.png");
        Sprite buttonHighlight = LoadSprite(PackCommon + "/Button/Button_02_White_HighLight.png");

        GameObject panel = NewRect("StatsPanel", root.transform);
        Center(panel, new Vector2(900f, 760f));

        GameObject box = NewRect("Popup_Box_01_InnerBorder", panel.transform);
        Stretch(box, 0f);
        AddImage(box, popupBg, Image.Type.Sliced, new Color(1f, 1f, 1f, 0.72f));

        GameObject border = NewRect("Border", box.transform);
        Stretch(border, 0f);
        AddImage(border, popupBorder, Image.Type.Sliced, new Color(1f, 1f, 1f, 0.85f));

        GameObject inner = NewRect("InnerBorder", box.transform);
        Stretch(inner, 0f);
        ((RectTransform)inner.transform).offsetMin = new Vector2(7f, 8f);
        ((RectTransform)inner.transform).offsetMax = new Vector2(-7f, -9f);
        AddImage(inner, popupInner, Image.Type.Sliced, new Color(1f, 1f, 1f, 0.6f));

        GameObject title = NewRect("Title_Tapered_01_Brown", panel.transform);
        RectTransform titleRt = title.GetComponent<RectTransform>();
        titleRt.anchorMin = new Vector2(0.5f, 1f);
        titleRt.anchorMax = new Vector2(0.5f, 1f);
        titleRt.pivot = new Vector2(0.5f, 0.5f);
        titleRt.anchoredPosition = new Vector2(0f, 38f);
        titleRt.sizeDelta = new Vector2(554f, 98f);
        AddImage(title, titleSprite, Image.Type.Simple, Color.white);

        GameObject titleText = NewRect("Text (TMP)", title.transform);
        Stretch(titleText, 0f);
        TextMeshProUGUI titleTmp = titleText.AddComponent<TextMeshProUGUI>();
        ApplyFont(titleTmp, 48f);
        titleTmp.text = "Difficulty Stats";
        titleTmp.alignment = TextAlignmentOptions.Center;
        titleTmp.color = Color.white;
        titleTmp.raycastTarget = false;

        GameObject statsText = NewRect("Score text", panel.transform);
        RectTransform statsRt = statsText.GetComponent<RectTransform>();
        statsRt.anchorMin = new Vector2(0f, 1f);
        statsRt.anchorMax = new Vector2(1f, 1f);
        statsRt.pivot = new Vector2(0.5f, 1f);
        statsRt.anchoredPosition = new Vector2(0f, -120f);
        statsRt.sizeDelta = new Vector2(-120f, 480f);
        TextMeshProUGUI statsTmp = statsText.AddComponent<TextMeshProUGUI>();
        ApplyFont(statsTmp, 34f);
        statsTmp.text = "Stats:";
        statsTmp.alignment = TextAlignmentOptions.TopLeft;
        statsTmp.color = new Color(0.16f, 0.16f, 0.2f, 1f);
        statsTmp.raycastTarget = false;

        GameObject button = NewRect("Button (Legacy)", panel.transform);
        RectTransform buttonRt = button.GetComponent<RectTransform>();
        buttonRt.anchorMin = new Vector2(0.5f, 0f);
        buttonRt.anchorMax = new Vector2(0.5f, 0f);
        buttonRt.pivot = new Vector2(0.5f, 0.5f);
        buttonRt.anchoredPosition = new Vector2(0f, 78f);
        buttonRt.sizeDelta = new Vector2(420f, 110f);
        Image buttonTarget = button.AddComponent<Image>();
        buttonTarget.sprite = buttonLight;
        buttonTarget.type = Image.Type.Sliced;
        buttonTarget.color = new Color(0.92f, 0.33f, 0.33f, 1f);
        Button resetButton = button.AddComponent<Button>();
        resetButton.targetGraphic = buttonTarget;

        GameObject buttonBg = NewRect("Bg", button.transform);
        Stretch(buttonBg, 0f);
        AddImage(buttonBg, buttonBgSprite, Image.Type.Sliced, new Color(1f, 1f, 1f, 0.35f));

        GameObject buttonText = NewRect("Text (TMP)", button.transform);
        Stretch(buttonText, 0f);
        TextMeshProUGUI buttonTmp = buttonText.AddComponent<TextMeshProUGUI>();
        ApplyFont(buttonTmp, 42f);
        buttonTmp.text = "RESET STATS";
        buttonTmp.alignment = TextAlignmentOptions.Center;
        buttonTmp.color = Color.white;
        buttonTmp.raycastTarget = false;

        panel.SetActive(false);
        Debug.Log("[GameUIBuilder] StatsPanel built");
    }

    private static void BuildDevStatsPanel(GameObject root)
    {
        Sprite barBg = LoadSprite(PackHud + "/ResourceBar_Bg.png");

        GameObject panel = NewRect("DevStatsPanel", root.transform);
        RectTransform panelRt = panel.GetComponent<RectTransform>();
        panelRt.anchorMin = new Vector2(0.5f, 1f);
        panelRt.anchorMax = new Vector2(0.5f, 1f);
        panelRt.pivot = new Vector2(0.5f, 1f);
        panelRt.anchoredPosition = new Vector2(0f, -16f);
        panelRt.sizeDelta = new Vector2(260f, 96f);

        VerticalLayoutGroup layout = panel.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 3f;
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = false;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        MakeDevRow("FPS text", panel.transform, barBg, "FPS: 0.0");
        MakeDevRow("Speed index text", panel.transform, barBg, "Speed: 1.000");
        MakeDevRow("Phase Text", panel.transform, barBg, "Phase: 1");

        panel.SetActive(false);
        Debug.Log("[GameUIBuilder] DevStatsPanel built");
    }

    private static void MakeDevRow(string name, Transform parent, Sprite background, string value)
    {
        GameObject row = NewRect(name, parent);
        LayoutElement element = row.AddComponent<LayoutElement>();
        element.preferredHeight = 28f;
        element.minHeight = 28f;

        GameObject bg = NewRect("Bg", row.transform);
        Stretch(bg, 0f);
        Image bgImage = bg.AddComponent<Image>();
        bgImage.sprite = background;
        bgImage.type = Image.Type.Sliced;
        bgImage.color = new Color(1f, 1f, 1f, 0.72f);
        bgImage.raycastTarget = false;

        // Текст вешается на сам ряд: DevStatsHUD ищет его по имени ряда
        // (UITools.Text(devStats, "FPS text")), а не по вложенному "Text (TMP)".
        TextMeshProUGUI text = row.AddComponent<TextMeshProUGUI>();
        ApplyFont(text, 17f);
        text.text = value;
        text.alignment = TextAlignmentOptions.Center;
        text.color = Color.white;
        text.raycastTarget = false;
    }

    private static void WireRunButton(GameObject root)
    {
        Transform run = UITools.FindPath(root.transform, "LeftMainPanel/Button_Run");
        if (run == null) { Debug.LogError("[GameUIBuilder] Button_Run missing"); return; }

        if (run.GetComponent<RunButtonUI>() == null) run.gameObject.AddComponent<RunButtonUI>();

        Button button = run.GetComponent<Button>();
        if (button == null) button = run.gameObject.AddComponent<Button>();

        if (button.targetGraphic == null)
        {
            Image target = run.GetComponent<Image>();
            if (target == null)
            {
                Transform bg = run.Find("Bg");
                if (bg != null) target = bg.GetComponent<Image>();
            }

            button.targetGraphic = target;
        }
    }

    private static void WireShopNavigation(GameObject root)
    {
        WireBottomNav(root, "Shop");
        WireBottomNav(root, "Inventory");
        WireCategoryTabs(root, "Shop");
        WireCategoryTabs(root, "Inventory");
    }

    private static void WireBottomNav(GameObject root, string panelName)
    {
        Transform panel = UITools.FindPath(root.transform, panelName);
        if (panel == null) { Debug.LogError("[GameUIBuilder] bottom nav panel missing: " + panelName); return; }

        Transform menu = UITools.FindPath(panel, "Shop_List/Tab_01_BottomFlushMenu");
        if (menu == null) { Debug.LogError("[GameUIBuilder] bottom nav menu missing in " + panelName); return; }

        BottomNavBar nav = panel.GetComponent<BottomNavBar>();
        if (nav == null) nav = panel.gameObject.AddComponent<BottomNavBar>();

        List<BottomNavBar.NavEntry> entries = new List<BottomNavBar.NavEntry>();

        AddNavEntry(entries, menu, "Tab_01 (1)", BottomNavBar.NavTarget.None);
        AddNavEntry(entries, menu, "Tab_01 (2)", BottomNavBar.NavTarget.None);
        AddNavEntry(entries, menu, "Tab_01 (3)", BottomNavBar.NavTarget.Inventory);
        AddNavEntry(entries, menu, "Tab_01 (4)", BottomNavBar.NavTarget.Shop);

        nav.entries = entries.ToArray();
        nav.registry = root.GetComponent<UIPanelRegistry>();
        nav.initialTarget = panelName == "Shop" ? BottomNavBar.NavTarget.Shop : BottomNavBar.NavTarget.Inventory;

        Debug.Log("[GameUIBuilder] bottom nav wired in " + panelName + " entries=" + entries.Count);
    }

    private static void AddNavEntry(List<BottomNavBar.NavEntry> list, Transform menu, string childName, BottomNavBar.NavTarget target)
    {
        Transform node = menu.Find(childName);
        if (node == null) { Debug.LogError("[GameUIBuilder] nav tab missing: " + childName); return; }

        Button button = node.GetComponent<Button>();
        if (button == null)
        {
            Image target2 = node.GetComponent<Image>();
            if (target2 == null) target2 = node.GetComponentInChildren<Image>(true);

            button = node.gameObject.AddComponent<Button>();
            button.targetGraphic = target2;
            button.transition = Selectable.Transition.None;
        }

        list.Add(new BottomNavBar.NavEntry
        {
            button = button,
            normalVisual = node.Find("Normal") != null ? node.Find("Normal").gameObject : null,
            focusVisual = node.Find("Focus") != null ? node.Find("Focus").gameObject : null,
            target = target
        });
    }

    private static void WireCategoryTabs(GameObject root, string panelName)
    {
        Transform panel = UITools.FindPath(root.transform, panelName);
        if (panel == null) { Debug.LogError("[GameUIBuilder] category panel missing: " + panelName); return; }

        Transform menu = UITools.FindPath(panel, "Shop_List/Bottom/Tab_03_BoxMenu_Text");
        if (menu == null) { Debug.LogError("[GameUIBuilder] category menu missing in " + panelName); return; }

        Transform content = UITools.FindPath(panel, "Shop_List/ScrollRect/Content");
        if (content == null) { Debug.LogError("[GameUIBuilder] category content missing in " + panelName); return; }

        ShopCategoryTabs tabs = panel.GetComponent<ShopCategoryTabs>();
        if (tabs == null) tabs = panel.gameObject.AddComponent<ShopCategoryTabs>();

        string[] tabNames = new string[] { "Tab_03", "Tab_03 (1)", "Tab_03 (4)", "Tab_03 (2)", "Tab_03 (3)" };
        string[] titleNames = new string[] { "Title_Skins", "Title_Trails", "Title_Chips", "Title_Effects", "Title_Boosts" };
        string[] groupNames = new string[]
        {
            "Group_Skins1,Group_Skins2",
            "Group_Trails1,Group_Trails2",
            "Group_Chips1,Group_Chips2",
            "Group_Effects1,Group_Effects2",
            "Group_Boosts"
        };

        List<ShopCategoryTabs.Category> categories = new List<ShopCategoryTabs.Category>();

        for (int i = 0; i < tabNames.Length; i++)
        {
            Transform node = menu.Find(tabNames[i]);
            if (node == null) { Debug.LogError("[GameUIBuilder] category tab missing: " + tabNames[i]); continue; }

            Button button = node.GetComponent<Button>();
            if (button == null)
            {
                Image target = node.GetComponent<Image>();
                if (target == null) target = node.GetComponentInChildren<Image>(true);

                button = node.gameObject.AddComponent<Button>();
                button.targetGraphic = target;
                button.transition = Selectable.Transition.None;
            }

            List<GameObject> sections = new List<GameObject>();
            AddSection(sections, content, titleNames[i]);

            string[] groups = groupNames[i].Split(',');
            for (int g = 0; g < groups.Length; g++) AddSection(sections, content, groups[g]);

            Transform normal = node.Find("Normal_01");
            Transform focus = node.Find("Focus");

            categories.Add(new ShopCategoryTabs.Category
            {
                tab = button,
                normalVisual = normal != null ? normal.gameObject : null,
                focusVisual = focus != null ? focus.gameObject : null,
                sectionObjects = sections.ToArray()
            });
        }

        tabs.categories = categories.ToArray();
        tabs.defaultIndex = 0;

        Debug.Log("[GameUIBuilder] category tabs wired in " + panelName + " tabs=" + categories.Count);
    }

    private static void AddSection(List<GameObject> list, Transform content, string name)
    {
        Transform found = content.Find(name);
        if (found == null) { Debug.LogError("[GameUIBuilder] category section missing: " + name); return; }

        list.Add(found.gameObject);
    }

    private static void WireDeathPanel(GameObject root)
    {
        Transform panel = UITools.FindPath(root.transform, "DeathPanel");
        if (panel == null) { Debug.LogError("[GameUIBuilder] DeathPanel missing"); return; }

        DeathPanelUI ui = panel.GetComponent<DeathPanelUI>();
        if (ui == null) ui = panel.gameObject.AddComponent<DeathPanelUI>();

        ui.popup = UITools.RectAt(panel, "Popup");
        ui.group = panel.GetComponent<CanvasGroup>();
        if (ui.group == null) ui.group = panel.gameObject.AddComponent<CanvasGroup>();

        ui.continueAdButton = UITools.ButtonAt(panel, "Popup/Group_Buttons/Button_01_AD");
        ui.continueHeartButton = UITools.ButtonAt(panel, "Popup/Group_Buttons/Button_03_Heart");
        ui.menuButton = UITools.ButtonAt(panel, "Popup/Group_Buttons/Button_02_Menu");

        Transform menuRoot = UITools.FindPath(panel, "Popup/Group_Buttons/Button_02_Menu");
        ui.menuButtonRoot = menuRoot != null ? menuRoot.gameObject : null;

        ui.heartButtonText = UITools.Text(panel, "Popup/Group_Buttons/Button_03_Heart/Text (TMP)");
        ui.heartButtonIcon = UITools.ImageAt(panel, "Popup/Group_Buttons/Button_03_Heart/AD_Icon");

        if (menuRoot != null) menuRoot.gameObject.SetActive(false);

        panel.gameObject.SetActive(false);

        Debug.Log("[GameUIBuilder] DeathPanel wired");
    }

    private static void BakePressAnimations(GameObject root)
    {
        Button[] buttons = root.GetComponentsInChildren<Button>(true);
        int added = 0;

        for (int i = 0; i < buttons.Length; i++)
        {
            if (buttons[i].GetComponent<UIButtonPress>() != null) continue;

            buttons[i].gameObject.AddComponent<UIButtonPress>();
            added++;
        }

        Debug.Log("[GameUIBuilder] press animation baked on " + added + " of " + buttons.Length + " buttons");
    }

    private static void WirePanels(GameObject root)
    {
        UIPanelRegistry registry = root.AddComponent<UIPanelRegistry>();

        UIPanel shop = AddPanel(root, "Shop", UIPanelType.Shop);
        UIPanel inventory = AddPanel(root, "Inventory", UIPanelType.Inventory);
        UIPanel settings = AddPanel(root, "Settings", UIPanelType.Settings);
        UIPanel boxes = AddPanel(root, "Boxes", UIPanelType.Boxes);
        UIPanel weekly = AddPanel(root, "Progression_Mission_Weekly", UIPanelType.MissionsWeekly);
        UIPanel daily = AddPanel(root, "Progression_Mission_Daily", UIPanelType.MissionsDaily);
        UIPanel adRemove = AddPanel(root, "AD_Remove_Panel", UIPanelType.AdRemove);

        registry.panels = new UIPanel[] { shop, inventory, settings, boxes, weekly, daily, adRemove };

        List<UIPanelRegistry.PanelBinding> bindings = new List<UIPanelRegistry.PanelBinding>();
        AddBinding(bindings, root, "RightMainPanel/Button_Shop", UIPanelType.Shop);
        AddBinding(bindings, root, "RightMainPanel/Button_Inventory", UIPanelType.Inventory);
        AddBinding(bindings, root, "RightMainPanel/Button_Settings", UIPanelType.Settings);
        AddBinding(bindings, root, "RightMainPanel/Button_Boxes", UIPanelType.Boxes);
        AddBinding(bindings, root, "LeftMainPanel/Button_Weekly", UIPanelType.MissionsWeekly);
        AddBinding(bindings, root, "LeftMainPanel/Button_Daily", UIPanelType.MissionsDaily);
        AddBinding(bindings, root, "RightMainPanel/Button_AD_Free", UIPanelType.AdRemove);

        registry.bindings = bindings.ToArray();

        Debug.Log("[GameUIBuilder] panels wired: " + registry.panels.Length + " bindings=" + registry.bindings.Length);
    }

    private static UIPanel AddPanel(GameObject root, string path, UIPanelType type)
    {
        Transform found = UITools.FindPath(root.transform, path);
        if (found == null)
        {
            Debug.LogError("[GameUIBuilder] panel missing: " + path);
            return null;
        }

        UIPanel panel = found.GetComponent<UIPanel>();
        if (panel == null) panel = found.gameObject.AddComponent<UIPanel>();

        panel.panelType = type;

        Transform listRoot = found.Find("Shop_List");
        if (listRoot != null)
        {
            panel.popup = listRoot as RectTransform;
            panel.animateScale = false;
        }
        else
        {
            panel.popup = UITools.RectAt(found, "Popup");
            panel.animateScale = true;
        }

        panel.closeButton = UITools.ButtonAt(found, "Popup/Button_Close_02");
        if (panel.closeButton == null) panel.closeButton = UITools.ButtonAt(found, "Button_Close_02");
        if (panel.closeButton == null) panel.closeButton = BuildCloseButton(found);

        panel.Initialize();
        panel.CloseImmediate();

        return panel;
    }

    private static Button BuildCloseButton(Transform panel)
    {
        Sprite mainBg = LoadSprite(PackCommon + "/Button/Button_02_White_Bg.png");
        Sprite innerBorder = LoadSprite(PackCommon + "/Button/Button_01_White_InnerBorder2.png");
        Sprite closeIcon = LoadSprite(LoadSpritePath("Icon_Close"));

        Transform parent = UITools.FindPath(panel, "Popup");
        if (parent == null) parent = panel;

        GameObject closeRoot = NewRect("Button_Close_02", parent);
        RectTransform closeRt = closeRoot.GetComponent<RectTransform>();
        closeRt.anchorMin = new Vector2(1f, 1f);
        closeRt.anchorMax = new Vector2(1f, 1f);
        closeRt.pivot = new Vector2(0.5f, 0.5f);
        closeRt.anchoredPosition = new Vector2(-25f, -25f);
        closeRt.sizeDelta = new Vector2(100f, 100f);

        GameObject body = NewRect("Button_01_White", closeRoot.transform);
        Stretch(body, 0f);

        GameObject mainBgGo = NewRect("Bg_MainColor", body.transform);
        Stretch(mainBgGo, 0f);
        Image mainBgImage = AddImage(mainBgGo, mainBg, Image.Type.Sliced, Color.white);
        mainBgImage.raycastTarget = true;

        GameObject innerGo = NewRect("InnerBorder2", body.transform);
        Stretch(innerGo, 0f);
        AddImage(innerGo, innerBorder, Image.Type.Sliced, Color.white);

        GameObject iconGo = NewRect("Icon", closeRoot.transform);
        RectTransform iconRt = iconGo.GetComponent<RectTransform>();
        iconRt.anchorMin = Vector2.zero;
        iconRt.anchorMax = Vector2.one;
        iconRt.offsetMin = new Vector2(22f, 23f);
        iconRt.offsetMax = new Vector2(-21f, -22f);
        AddImage(iconGo, closeIcon, Image.Type.Simple, Color.white);

        Button button = closeRoot.AddComponent<Button>();
        button.targetGraphic = mainBgImage;
        button.transition = Selectable.Transition.None;

        Debug.Log("[GameUIBuilder] close button created on " + panel.name);
        return button;
    }

    private static void AddBinding(List<UIPanelRegistry.PanelBinding> list, GameObject root, string path, UIPanelType type)
    {
        Transform found = UITools.FindPath(root.transform, path);
        if (found == null) { Debug.LogError("[GameUIBuilder] button missing: " + path); return; }

        Button button = found.GetComponent<Button>();
        if (button == null) button = found.gameObject.AddComponent<Button>();

        if (button.targetGraphic == null)
        {
            Image target = found.GetComponent<Image>();
            if (target == null)
            {
                Transform bg = found.Find("Bg");
                if (bg != null) target = bg.GetComponent<Image>();
            }

            button.targetGraphic = target;
        }

        list.Add(new UIPanelRegistry.PanelBinding { type = type, trigger = button });
    }

    private static void WireProfile(GameObject root)
    {
        Transform profile = UITools.FindPath(root.transform, "LeftMainPanel/Profile_Panel");
        if (profile == null) { Debug.LogError("[GameUIBuilder] Profile_Panel missing"); return; }

        ProfileUI ui = profile.gameObject.AddComponent<ProfileUI>();
        ui.levelText = UITools.Text(profile, "Level/Text (TMP)");
        ui.levelSlider = UITools.SliderAt(profile, "Level/Slider_Level/Slider_02_Orange");
        ui.xpText = UITools.Text(profile, "Level/Slider_Level/Slider_02_Orange/Text (TMP)");
        ui.nameText = UITools.Text(profile, "Title_Name/Text (TMP)");

        if (ui.levelSlider != null)
        {
            ui.levelSlider.interactable = false;
            ui.levelSlider.minValue = 0f;
            ui.levelSlider.maxValue = 1f;
        }
    }

    private static void WireHearts(GameObject root)
    {
        Transform hearts = UITools.FindPath(root.transform, "LeftMainPanel/Profile_Panel/ResourceStats_Heart");
        if (hearts == null) { Debug.LogError("[GameUIBuilder] ResourceStats_Heart missing"); return; }

        Transform legacyTimer = hearts.Find("Timer (TMP)");
        if (legacyTimer != null) Object.DestroyImmediate(legacyTimer.gameObject);

        TextMeshProUGUI existing = UITools.Text(hearts, "Text (TMP)");

        HeartUI ui = hearts.gameObject.AddComponent<HeartUI>();
        ui.heartText = existing;
        ui.heartSlider = UITools.SliderAt(hearts, "Slider_Heart");
    }

    private static void WireHighScore(GameObject root)
    {
        Transform panel = UITools.FindPath(root.transform, "RightMainPanel/HightScore_Panel");
        if (panel == null) { Debug.LogError("[GameUIBuilder] HightScore_Panel missing"); return; }

        HighScoreUI ui = panel.gameObject.AddComponent<HighScoreUI>();
        ui.scoreText = UITools.Text(panel, "Text (TMP)");
    }

    private static void WireResourceBars(GameObject root)
    {
        AddResourceBar(root, "LeftMainPanel/Profile_Panel/ResourceBar_Coin", ResourceKind.Coins, IconFolder + "/Chip.png");
        AddResourceBar(root, "LeftMainPanel/Profile_Panel/ResourceBar_Gem", ResourceKind.RareCoins, IconFolder + "/RareChip.png");
        AddResourceBar(root, "Shop/Shop_List/ResourceBar_Group (1)/ResourceBar_Coin", ResourceKind.Coins, IconFolder + "/Chip.png");
        AddResourceBar(root, "Shop/Shop_List/ResourceBar_Group (1)/ResourceBar_Gem", ResourceKind.RareCoins, IconFolder + "/RareChip.png");
    }

    private static void AddResourceBar(GameObject root, string path, ResourceKind kind, string iconPath)
    {
        Transform bar = UITools.FindPath(root.transform, path);
        if (bar == null) { Debug.LogWarning("[GameUIBuilder] resource bar missing: " + path); return; }

        ResourceBarUI ui = bar.GetComponent<ResourceBarUI>();
        if (ui == null) ui = bar.gameObject.AddComponent<ResourceBarUI>();

        ui.kind = kind;
        ui.icon = UITools.ImageAt(bar, "Icon");
        ui.iconSprite = LoadSprite(iconPath);

        // В магазине цифру показывает просторный прямой Text (TMP),
        // в левой панели — компактный Icon/Text (TMP).
        ui.valueText = UITools.Text(bar, "Text (TMP)");
        if (ui.valueText == null) ui.valueText = UITools.Text(bar, "Icon/Text (TMP)");
        if (ui.valueText == null) ui.valueText = BuildBarValueText(bar);

        // Заглушку из префаба гасим сразу: до первого Refresh() игрок
        // не должен видеть ни 999, ни 999999.
        if (ui.valueText != null)
        {
            ui.valueText.raycastTarget = false;
            ui.valueText.text = "0";
        }

        if (ui.icon != null && ui.iconSprite != null) ui.icon.sprite = ui.iconSprite;
    }

    private static TextMeshProUGUI BuildBarValueText(Transform bar)
    {
        Transform icon = bar.Find("Icon");
        if (icon == null) return null;

        RectTransform template = UITools.RectAt(bar, "Icon/Text (TMP)");
        if (template == null)
        {
            Transform reference = UITools.FindPath(bar.root, "LeftMainPanel/Profile_Panel/ResourceBar_Coin/Icon/Text (TMP)");
            if (reference != null) template = reference as RectTransform;
        }

        GameObject textGo = NewRect("Text (TMP)", icon);
        RectTransform textRt = textGo.GetComponent<RectTransform>();

        if (template != null)
        {
            textRt.anchorMin = template.anchorMin;
            textRt.anchorMax = template.anchorMax;
            textRt.pivot = template.pivot;
            textRt.anchoredPosition = template.anchoredPosition;
            textRt.sizeDelta = template.sizeDelta;
        }
        else
        {
            textRt.anchorMin = new Vector2(0.5f, 0.5f);
            textRt.anchorMax = new Vector2(0.5f, 0.5f);
            textRt.pivot = new Vector2(0.5f, 0.5f);
            textRt.anchoredPosition = new Vector2(20f, 0f);
            textRt.sizeDelta = new Vector2(150f, 50f);
        }

        TextMeshProUGUI text = textGo.AddComponent<TextMeshProUGUI>();
        ApplyFont(text, 40f);
        text.text = "0";
        text.alignment = TextAlignmentOptions.Left;
        text.color = Color.white;
        text.raycastTarget = false;

        return text;
    }

    private static void WireHud(GameObject root)
    {
        Transform hud = UITools.FindPath(root.transform, "HUDPanel");
        if (hud == null) { Debug.LogError("[GameUIBuilder] HUDPanel missing"); return; }

        GameObject hudGo = hud.gameObject;
        GameMenuUIController controller = root.GetComponent<GameMenuUIController>();
        if (controller == null) controller = root.AddComponent<GameMenuUIController>();

        controller.hudPanel = hudGo;
        controller.hudScoreText = UITools.Text(hud, "ScoreBar/Text (TMP)");
        controller.hudCoinsText = UITools.Text(hud, "CoinsBar/Text (TMP)");
        controller.hudRareCoinsText = UITools.Text(hud, "RareCoinsBar/Text (TMP)");

        MainPanelAnimator animator = root.GetComponent<MainPanelAnimator>();
        if (animator == null) animator = root.AddComponent<MainPanelAnimator>();
        controller.mainPanelAnimator = animator;

        MainMenuUiController menu = root.GetComponent<MainMenuUiController>();
        if (menu == null) menu = root.AddComponent<MainMenuUiController>();
        menu.mainPanelAnimator = animator;
    }

    private static void ApplyLayerOrder(GameObject root)
    {
        string[] order = new string[]
        {
            "DevStatsPanel",
            "StatsPanel",
            "LeftMainPanel",
            "RightMainPanel",
            "Shop",
            "Inventory",
            "AD_Remove_Panel",
            "Settings",
            "Boxes",
            "Progression_Mission_Weekly",
            "Progression_Mission_Daily",
            "HUDPanel",
            "DeathPanel"
        };

        int index = 0;
        for (int i = 0; i < order.Length; i++)
        {
            Transform node = root.transform.Find(order[i]);
            if (node == null) continue;

            node.SetSiblingIndex(index);
            index++;
        }

        DisableRaycastOnBackground(root, "StatsPanel");
        DisableRaycastOnBackground(root, "DevStatsPanel");

        Debug.Log("[GameUIBuilder] layer order applied to " + index + " nodes");
    }

    private static void DisableRaycastOnBackground(GameObject root, string panelName)
    {
        Transform panel = root.transform.Find(panelName);
        if (panel == null) return;

        Transform background = panel.Find("Popup_Box_01_InnerBorder");
        if (background == null) background = panel.Find("Bg");

        if (background != null)
        {
            Image[] images = background.GetComponentsInChildren<Image>(true);
            for (int i = 0; i < images.Length; i++) images[i].raycastTarget = false;
        }

        Transform title = panel.Find("Title_Tapered_01_Brown");
        if (title != null)
        {
            Image[] titleImages = title.GetComponentsInChildren<Image>(true);
            for (int i = 0; i < titleImages.Length; i++) titleImages[i].raycastTarget = false;
        }
    }

    private static void WireLootBoxes(GameObject root)
    {
        WireLootBox(root, "LeftMainPanel/Button_AD_Box_2", "LootBox_Ad_NextUtc", 3f);
        WireLootBox(root, "LeftMainPanel/Button_AD_Box_1", "LootBox_Free_NextUtc", 12f);
    }

    private static void WireLootBox(GameObject root, string path, string prefsKey, float hours)
    {
        Transform box = UITools.FindPath(root.transform, path);
        if (box == null) { Debug.LogError("[GameUIBuilder] loot box missing: " + path); return; }

        LootBoxTimerUI ui = box.GetComponent<LootBoxTimerUI>();
        if (ui == null) ui = box.gameObject.AddComponent<LootBoxTimerUI>();

        ui.prefsKey = prefsKey;
        ui.cooldownHours = hours;
        ui.timerText = UITools.Text(box, "Text Timer (TMP)");
        ui.chestImage = UITools.ImageAt(box, "Bg");
        ui.chestSprite = LoadSprite(IconFolder + "/LootBox4.png");
        ui.button = box.GetComponent<Button>();

        if (ui.chestImage != null && ui.chestSprite != null)
        {
            ui.chestImage.sprite = ui.chestSprite;
            ui.chestImage.type = Image.Type.Simple;
            ui.chestImage.preserveAspect = true;
        }

        if (ui.button != null && ui.button.targetGraphic == null) ui.button.targetGraphic = ui.chestImage;
    }

    private static void WireAdRemove(GameObject root)
    {
        Transform panel = UITools.FindPath(root.transform, "AD_Remove_Panel");
        if (panel == null) { Debug.LogError("[GameUIBuilder] AD_Remove_Panel missing"); return; }

        AdRemovePanelUI ui = panel.GetComponent<AdRemovePanelUI>();
        if (ui == null) ui = panel.gameObject.AddComponent<AdRemovePanelUI>();

        Transform button = UITools.FindPath(panel, "Popup/Bottom/Button_02_Green");
        if (button != null)
        {
            ui.purchaseButton = button.GetComponent<Button>();
            if (ui.purchaseButton == null)
            {
                Image target = button.GetComponent<Image>();
                if (target == null)
                {
                    Transform bg = button.Find("Bg");
                    if (bg != null) target = bg.GetComponent<Image>();
                }

                ui.purchaseButton = button.gameObject.AddComponent<Button>();
                ui.purchaseButton.targetGraphic = target;
            }

            ui.purchaseText = UITools.Text(button, "Text (TMP)");
        }

        ui.descriptionText = UITools.Text(panel, "Popup/Text_Description");
    }

    private static void WireDevMode(GameObject root)
    {
        Transform settings = UITools.FindPath(root.transform, "Settings");
        if (settings == null) { Debug.LogError("[GameUIBuilder] Settings missing"); return; }

        Transform devButton = UITools.FindPath(settings, "Popup/Group/Group_Button_1/Button_02_Red (1)");
        if (devButton == null) devButton = UITools.FindPath(settings, "Popup/Group/Group_Button_1/Button_02_Red (1)");

        DevModePanelController controller = root.GetComponent<DevModePanelController>();
        if (controller == null) controller = root.AddComponent<DevModePanelController>();

        if (devButton != null)
        {
            Button button = devButton.GetComponent<Button>();
            if (button == null)
            {
                Image target = devButton.GetComponent<Image>();
                if (target == null)
                {
                    Transform bg = devButton.Find("Bg");
                    if (bg != null) target = bg.GetComponent<Image>();
                }

                button = devButton.gameObject.AddComponent<Button>();
                button.targetGraphic = target;
            }

            controller.devModeButton = button;
        }
        else
        {
            Debug.LogError("[GameUIBuilder] dev mode button missing in Settings");
        }

        Transform statsPanel = UITools.FindPath(root.transform, "StatsPanel");
        Transform devStats = UITools.FindPath(root.transform, "DevStatsPanel");
        controller.difficultyStatsPanel = statsPanel != null ? statsPanel.gameObject : null;
        controller.devStatsPanel = devStats != null ? devStats.gameObject : null;

        if (statsPanel != null)
        {
            statsPanel.SetSiblingIndex(2);

            DifficultyStatsUI statsUi = statsPanel.GetComponent<DifficultyStatsUI>();
            if (statsUi == null) statsUi = statsPanel.gameObject.AddComponent<DifficultyStatsUI>();
            statsUi.statsText = UITools.Text(statsPanel, "Score text");
            statsUi.resetButton = UITools.ButtonAt(statsPanel, "Button (Legacy)");
        }

        if (devStats != null)
        {
            DevStatsHUD hud = devStats.GetComponent<DevStatsHUD>();
            if (hud == null) hud = devStats.gameObject.AddComponent<DevStatsHUD>();
            hud.fpsText = UITools.Text(devStats, "FPS text");
            hud.speedText = UITools.Text(devStats, "Speed index text");
            hud.phaseText = UITools.Text(devStats, "Phase Text");
        }
    }

    // Свитчи в настройках были чистой графикой: кликабельного компонента
    // и обработчика не было вовсе, поэтому OFF-состояние не переключалось.
    private static void WireSettingsSwitches(GameObject root)
    {
        Transform settings = UITools.FindPath(root.transform, "Settings");
        if (settings == null) { Debug.LogError("[GameUIBuilder] Settings missing for switches"); return; }

        string[] names = new string[] { "BGM", "SFX", "Haptic" };
        int wired = 0;

        for (int i = 0; i < names.Length; i++)
        {
            Transform row = UITools.FindPath(settings, "Popup/Group/" + names[i]);
            if (row == null) { Debug.LogWarning("[GameUIBuilder] settings row missing: " + names[i]); continue; }

            Transform switcher = row.Find("Swich_01");
            if (switcher == null) { Debug.LogWarning("[GameUIBuilder] switch missing: " + names[i]); continue; }

            SettingSwitchUI ui = switcher.GetComponent<SettingSwitchUI>();
            if (ui == null) ui = switcher.gameObject.AddComponent<SettingSwitchUI>();

            ui.prefsKey = "Setting_" + names[i];
            ui.defaultValue = true;
            ui.onVisual = switcher.Find("On") != null ? switcher.Find("On").gameObject : null;
            ui.offVisual = switcher.Find("Off") != null ? switcher.Find("Off").gameObject : null;

            Button button = switcher.GetComponent<Button>();
            if (button == null) button = switcher.gameObject.AddComponent<Button>();

            // Клик по всему свитчу: подложка + обе визуальные группы.
            Image target = switcher.GetComponent<Image>();
            if (target == null)
            {
                GameObject hit = NewRect("HitArea", switcher);
                Stretch(hit, 0f);
                target = hit.AddComponent<Image>();
                target.color = new Color(1f, 1f, 1f, 0f);
            }

            target.raycastTarget = true;
            button.targetGraphic = target;
            button.transition = Selectable.Transition.None;
            button.interactable = true;

            wired++;
        }

        Debug.Log("[GameUIBuilder] settings switches wired: " + wired);
    }

    // Аватарка в главном меню не должна быть кликабельной.
    private static void WireProfileAvatar(GameObject root)
    {
        Transform avatar = UITools.FindPath(root.transform, "LeftMainPanel/Profile_Panel/Button_Profile");
        if (avatar == null) { Debug.LogWarning("[GameUIBuilder] Button_Profile missing"); return; }

        Button button = avatar.GetComponent<Button>();
        if (button != null)
        {
            button.onClick.RemoveAllListeners();
            button.interactable = false;
            button.enabled = false;
        }

        Graphic[] graphics = avatar.GetComponentsInChildren<Graphic>(true);
        for (int i = 0; i < graphics.Length; i++) graphics[i].raycastTarget = false;

        UIButtonPress press = avatar.GetComponent<UIButtonPress>();
        if (press != null) Object.DestroyImmediate(press);
    }

    private static string LoadSpritePath(string spriteName)
    {
        string[] guids = AssetDatabase.FindAssets(spriteName + " t:Texture2D");
        for (int i = 0; i < guids.Length; i++)
        {
            string path = AssetDatabase.GUIDToAssetPath(guids[i]);
            if (System.IO.Path.GetFileNameWithoutExtension(path) == spriteName) return path;
        }

        return null;
    }

    private static Sprite LoadSprite(string path)
    {
        if (string.IsNullOrEmpty(path)) return null;

        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (sprite == null) Debug.LogWarning("[GameUIBuilder] sprite missing: " + path);

        return sprite;
    }

    private static GameObject NewRect(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go;
    }

    private static void Stretch(GameObject go, float padding)
    {
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(padding, padding);
        rt.offsetMax = new Vector2(-padding, -padding);
    }

    private static void Center(GameObject go, Vector2 size)
    {
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = size;
    }

    private static Image AddImage(GameObject go, Sprite sprite, Image.Type type, Color color)
    {
        Image image = go.AddComponent<Image>();
        image.sprite = sprite;
        image.type = type;
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static void ApplyFont(TextMeshProUGUI target, float size, TextMeshProUGUI source = null)
    {
        TMP_FontAsset font = cachedFont;
        Material material = cachedFontMaterial;

        if (source != null && source.font != null)
        {
            font = source.font;
            material = source.fontSharedMaterial;
        }

        if (font != null) target.font = font;
        if (material != null) target.fontSharedMaterial = material;

        target.fontSize = size;
        target.enableWordWrapping = true;
        target.overflowMode = TextOverflowModes.Overflow;
    }

    private static GameObject FindRoot(Scene scene, string name)
    {
        GameObject[] roots = scene.GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
        {
            if (roots[i].name == name) return roots[i];
        }

        return null;
    }

    private static void StripComponent<T>(GameObject go) where T : Component
    {
        T component = go.GetComponent<T>();
        if (component != null) Object.DestroyImmediate(component);
    }

    private static void StripLegacyComponents(GameObject go)
    {
        Component[] components = go.GetComponents<Component>();
        for (int i = 0; i < components.Length; i++)
        {
            Component component = components[i];
            if (component == null)
            {
                Debug.Log("[GameUIBuilder] removed missing script on " + go.name);
                GameObjectUtility.RemoveMonoBehavioursWithMissingScript(go);
                break;
            }

            string name = component.GetType().Name;
            if (name == "FPSCounter" || name == "DebugModeController")
            {
                Debug.Log("[GameUIBuilder] stripped legacy " + name + " from " + go.name);
                Object.DestroyImmediate(component);
            }
        }
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;

        int slash = path.LastIndexOf('/');
        if (slash <= 0) return;

        string parent = path.Substring(0, slash);
        string child = path.Substring(slash + 1);

        EnsureFolder(parent);
        if (!AssetDatabase.IsValidFolder(path)) AssetDatabase.CreateFolder(parent, child);
    }
}
