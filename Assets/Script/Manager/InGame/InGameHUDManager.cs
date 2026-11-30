using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 游戏内HUD与界面管理器（纯代码构建，零外部UI预制体依赖，支持自动分辨率缩放）：
/// 1. 左上角：当前关卡名、通关徽章、步数、最佳步数、撤回深度
/// 2. 顶部居中：无YOU实体时的友好提示条（引导按Z撤回或R重置）
/// 3. 右上角：可折叠生效规则面板（Tab键切换，按规则类型彩色高亮）
/// 4. 底部：简洁按键提示栏
/// 5. Esc暂停/系统菜单：继续、重置、返回选关、返回主菜单、BGM/SFX音量滑块、网格开关、通关进度
/// 6. 通关结算卡片：显示步数、历史最佳、新纪录标记，支持Enter/Space返回选关或R再玩一次
/// </summary>
public class InGameHUDManager : MonoBehaviour
{
    public static InGameHUDManager Instance { get; private set; }

    #region UI引用
    private Font uiFont;
    private Canvas hudCanvas;

    // 左上角信息栏
    private Text levelTitleText;
    private Text statsText;

    // 顶部无YOU提示
    private GameObject noYouBanner;

    // 右上角规则面板
    private GameObject rulesPanelBody;
    private Text rulesHeaderText;
    private Text rulesListText;
    private bool isRulesExpanded = true;

    // 暂停菜单
    private GameObject pauseOverlay;
    private Text pauseProgressText;
    private Slider bgmSlider;
    private Text bgmValueText;
    private Slider sfxSlider;
    private Text sfxValueText;
    private Toggle gridToggle;
    private bool isPauseOpen;

    // 通关结算弹窗
    private GameObject victoryOverlay;
    private Text victorySubtitleText;
    private Text victoryStatsText;
    private bool isVictoryOpen;
    #endregion

    #region 生命周期
    public static InGameHUDManager EnsureInstance(Transform parent = null)
    {
        if (Instance != null) return Instance;
        var go = new GameObject("InGameHUDManager");
        if (parent != null) go.transform.SetParent(parent, false);
        return go.AddComponent<InGameHUDManager>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        EnsureEventSystem();
        BuildCanvasAndPanels();
        BindEvents();
    }

    private void OnDestroy()
    {
        UnbindEvents();
        MainManager_InGame.IsInputBlockedByUI = false;
        if (hudCanvas != null) Destroy(hudCanvas.gameObject);
        if (Instance == this) Instance = null;
    }

    private void Update()
    {
        // 通关界面快捷键
        if (isVictoryOpen)
        {
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space))
            {
                SfxManager.PlayUiClick();
                ReturnToHub();
            }
            else if (Input.GetKeyDown(KeyCode.R))
            {
                SfxManager.PlayUiClick();
                ReplayCurrentLevel();
            }
            return;
        }

        // Esc 开关暂停菜单
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            SfxManager.PlayUiClick();
            SetPauseMenuOpen(!isPauseOpen);
            return;
        }

        // Tab 折叠/展开右侧生效规则面板
        if (!isPauseOpen && Input.GetKeyDown(KeyCode.Tab))
        {
            SfxManager.PlayUiClick();
            isRulesExpanded = !isRulesExpanded;
            RefreshRulesPanelVisibility();
        }
    }
    #endregion

    #region 事件绑定
    private void BindEvents()
    {
        EventCenter.GlobalEventManager.AddListener(MapEventType.LevelStart, OnLevelStart);
        EventCenter.GlobalEventManager.AddListener(MapEventType.LevelWin, OnLevelWin);
        RuleEngine.OnRuleChanged += OnRuleChanged;
        MoveSystem.OnTurnCompleted += OnTurnCompleted;
        UndoManager.OnUndoExecuted += OnUndoExecuted;
    }

    private void UnbindEvents()
    {
        EventCenter.GlobalEventManager.RemoveListener(MapEventType.LevelStart, OnLevelStart);
        EventCenter.GlobalEventManager.RemoveListener(MapEventType.LevelWin, OnLevelWin);
        RuleEngine.OnRuleChanged -= OnRuleChanged;
        MoveSystem.OnTurnCompleted -= OnTurnCompleted;
        UndoManager.OnUndoExecuted -= OnUndoExecuted;
    }

    private void OnLevelStart()
    {
        SetPauseMenuOpen(false);
        SetVictoryOpen(false);
        RefreshAllHUD();
    }

    private void OnLevelWin()
    {
        SetPauseMenuOpen(false);
        ShowVictoryCard();
    }

    private void OnRuleChanged(RuleChangeInfo info)
    {
        RefreshRulesList();
        RefreshNoYouBanner();
    }

    private void OnTurnCompleted(int steps)
    {
        RefreshStats();
        RefreshNoYouBanner();
    }

    private void OnUndoExecuted()
    {
        RefreshAllHUD();
    }
    #endregion

    #region HUD刷新逻辑
    public void RefreshAllHUD()
    {
        RefreshLevelHeader();
        RefreshStats();
        RefreshRulesList();
        RefreshNoYouBanner();
    }

    private void RefreshLevelHeader()
    {
        if (levelTitleText == null) return;
        var level = LevelManager.Instance != null ? LevelManager.Instance.CurrentLevel : null;
        if (level == null)
        {
            levelTitleText.text = "WhatIsBox";
            return;
        }
        bool cleared = LevelManager.IsLevelCompleted(level.ID);
        string badge = cleared ? " <color=#66FF88>★已通关</color>" : "";
        levelTitleText.text = $"{level.LevelName}{badge}";
    }

    private void RefreshStats()
    {
        if (statsText == null) return;
        int steps = MoveSystem.Instance != null ? MoveSystem.Instance.CurrentStepCount : 0;
        int undoCount = UndoManager.Instance != null ? UndoManager.Instance.HistoryCount : 0;
        var level = LevelManager.Instance != null ? LevelManager.Instance.CurrentLevel : null;
        int best = level != null ? LevelManager.GetBestSteps(level.ID) : -1;
        string bestStr = best > 0 ? $"  |  最佳: {best}" : "";
        statsText.text = $"步数: {steps}{bestStr}  |  撤回: {undoCount}";
    }

    private void RefreshRulesList()
    {
        if (rulesListText == null || rulesHeaderText == null) return;
        if (RuleEngine.Instance == null)
        {
            rulesHeaderText.text = "生效规则 (0) [Tab]";
            rulesListText.text = "<color=#999999>暂无规则</color>";
            return;
        }

        var rules = RuleEngine.Instance.GetActiveRules().OrderBy(r => r.ToDisplayString()).ToList();
        string arrow = isRulesExpanded ? "▼" : "▶";
        rulesHeaderText.text = $"{arrow} 生效规则 ({rules.Count}) [Tab]";

        if (rules.Count == 0)
        {
            rulesListText.text = "<color=#999999>暂无生效规则</color>";
            return;
        }

        var lines = new List<string>(rules.Count);
        foreach (var r in rules)
        {
            string color = GetRuleColorHex(r);
            lines.Add($"<color={color}>• {r.ToDisplayString()}</color>");
        }
        rulesListText.text = string.Join("\n", lines);
    }

    private static string GetRuleColorHex(Rule r)
    {
        if (r.IsNegated) return "#FF7B7B";
        return r.Type switch
        {
            RuleType.Property => "#80E8FF",
            RuleType.Transform => "#FFD666",
            RuleType.Has => "#7DFF9B",
            RuleType.Make => "#A5FF7D",
            RuleType.ConditionalProperty => "#D8A6FF",
            RuleType.ConditionalTransform => "#FFB870",
            _ => "#FFFFFF"
        };
    }

    private void RefreshRulesPanelVisibility()
    {
        if (rulesPanelBody != null) rulesPanelBody.SetActive(isRulesExpanded);
        RefreshRulesList();
    }

    private void RefreshNoYouBanner()
    {
        if (noYouBanner == null) return;
        if (LevelManager.Instance == null || !LevelManager.Instance.IsLevelActive || GridManager.Instance == null)
        {
            noYouBanner.SetActive(false);
            return;
        }
        var youList = GridManager.Instance.GetAllEntitiesWithFeature<Feature_You>();
        noYouBanner.SetActive(youList.Count == 0);
    }
    #endregion

    #region 暂停菜单与通关弹窗控制
    public void SetPauseMenuOpen(bool open)
    {
        isPauseOpen = open;
        MainManager_InGame.IsInputBlockedByUI = isPauseOpen || isVictoryOpen;
        if (pauseOverlay == null) return;
        pauseOverlay.SetActive(open);

        if (open)
        {
            SyncSettingsToUI();
        }
    }

    private void SyncSettingsToUI()
    {
        if (pauseProgressText != null)
        {
            int completed = LevelManager.GetCompletedLevelCount();
            int totalPlayable = CountPlayableLevels();
            pauseProgressText.text = $"通关进度：{completed} / {totalPlayable} 关";
        }

        if (bgmSlider != null && BgmManager.Instance != null)
        {
            float v = BgmManager.Instance.Volume;
            bgmSlider.SetValueWithoutNotify(v);
            if (bgmValueText != null) bgmValueText.text = $"{Mathf.RoundToInt(v * 100)}%";
        }

        if (sfxSlider != null && SfxManager.Instance != null)
        {
            float v = SfxManager.Instance.Volume;
            sfxSlider.SetValueWithoutNotify(v);
            if (sfxValueText != null) sfxValueText.text = $"{Mathf.RoundToInt(v * 100)}%";
        }

        if (gridToggle != null && MainManager_InGame.GameSetting != null)
        {
            gridToggle.SetIsOnWithoutNotify(MainManager_InGame.GameSetting.ShowGridLines);
        }
    }

    private static int CountPlayableLevels()
    {
        int count = 0;
        foreach (var lvl in DataDict<LevelConfig>.DataList)
        {
            if (lvl == null) continue;
            // 排除主菜单、选关枢纽、模板与感谢游玩页
            if (lvl.ID == LevelManager.HUB_CHAPTER1_ID
                || lvl.ID == LevelManager.MAIN_MENU_LEVEL_ID
                || lvl.ID == LevelManager.HUB_CHAPTER2_ID
                || lvl.ID == 300006
                || lvl.ID == 300014)
                continue;
            count++;
        }
        return Mathf.Max(1, count);
    }

    private void ShowVictoryCard()
    {
        SetVictoryOpen(true);
        var level = LevelManager.Instance != null ? LevelManager.Instance.CurrentLevel : null;
        if (victorySubtitleText != null)
        {
            victorySubtitleText.text = level != null ? level.LevelName : "";
        }
        if (victoryStatsText != null && LevelManager.Instance != null)
        {
            int steps = LevelManager.Instance.LastWinSteps;
            int best = level != null ? LevelManager.GetBestSteps(level.ID) : steps;
            string recordTag = LevelManager.Instance.LastWinWasNewRecord
                ? "  <color=#FFD666>★ 新纪录！</color>"
                : "";
            victoryStatsText.text = $"本次步数：{steps}{recordTag}\n历史最佳：{(best > 0 ? best : steps)} 步";
        }
    }

    private void SetVictoryOpen(bool open)
    {
        isVictoryOpen = open;
        MainManager_InGame.IsInputBlockedByUI = isPauseOpen || isVictoryOpen;
        if (victoryOverlay != null) victoryOverlay.SetActive(open);
    }

    private void ReturnToHub()
    {
        SetPauseMenuOpen(false);
        SetVictoryOpen(false);
        int hubId = LevelManager.Instance != null ? LevelManager.Instance.LastHubLevelId : LevelManager.HUB_CHAPTER1_ID;
        if (!DataDict<LevelConfig>.IdToData.ContainsKey(hubId)) hubId = LevelManager.HUB_CHAPTER1_ID;
        LevelManager.Instance.LoadLevel(hubId);
    }

    private void ReplayCurrentLevel()
    {
        SetPauseMenuOpen(false);
        SetVictoryOpen(false);
        var cur = LevelManager.Instance != null ? LevelManager.Instance.CurrentLevel : null;
        if (cur != null) LevelManager.Instance.LoadLevel(cur.ID);
    }
    #endregion

    #region UI 构建
    private static void EnsureEventSystem()
    {
        if (EventSystem.current != null) return;
        var esGo = new GameObject("EventSystem");
        esGo.AddComponent<EventSystem>();
        esGo.AddComponent<StandaloneInputModule>();
    }

    private void BuildCanvasAndPanels()
    {
        var canvasGo = new GameObject("InGameHUDCanvas");
        canvasGo.transform.SetParent(transform, false);
        hudCanvas = canvasGo.AddComponent<Canvas>();
        hudCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        hudCanvas.sortingOrder = 500;

        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);
        scaler.matchWidthOrHeight = 0.5f;

        canvasGo.AddComponent<GraphicRaycaster>();

        BuildTopLeftInfo(canvasGo.transform);
        BuildNoYouBanner(canvasGo.transform);
        BuildTopRightRulesPanel(canvasGo.transform);
        BuildBottomHintBar(canvasGo.transform);
        BuildPauseOverlay(canvasGo.transform);
        BuildVictoryOverlay(canvasGo.transform);
    }

    private void BuildTopLeftInfo(Transform parent)
    {
        var panel = CreatePanel("TopLeftInfo", parent, new Color(0.06f, 0.08f, 0.13f, 0.72f));
        var rt = panel.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0, 1);
        rt.anchorMax = new Vector2(0, 1);
        rt.pivot = new Vector2(0, 1);
        rt.anchoredPosition = new Vector2(14, -14);
        rt.sizeDelta = new Vector2(340, 62);

        levelTitleText = CreateText("LevelTitle", panel.transform, "WhatIsBox", 20, TextAnchor.UpperLeft, Color.white);
        levelTitleText.supportRichText = true;
        var tRt = levelTitleText.GetComponent<RectTransform>();
        tRt.anchorMin = new Vector2(0, 0.45f);
        tRt.anchorMax = new Vector2(1, 1);
        tRt.offsetMin = new Vector2(12, 0);
        tRt.offsetMax = new Vector2(-10, -6);

        statsText = CreateText("StatsText", panel.transform, "步数: 0  |  撤回: 0", 14, TextAnchor.LowerLeft, new Color(0.78f, 0.85f, 0.95f, 0.95f));
        var sRt = statsText.GetComponent<RectTransform>();
        sRt.anchorMin = new Vector2(0, 0);
        sRt.anchorMax = new Vector2(1, 0.5f);
        sRt.offsetMin = new Vector2(12, 6);
        sRt.offsetMax = new Vector2(-10, 0);
    }

    private void BuildNoYouBanner(Transform parent)
    {
        noYouBanner = CreatePanel("NoYouBanner", parent, new Color(0.65f, 0.15f, 0.15f, 0.88f));
        var rt = noYouBanner.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 1);
        rt.anchorMax = new Vector2(0.5f, 1);
        rt.pivot = new Vector2(0.5f, 1);
        rt.anchoredPosition = new Vector2(0, -14);
        rt.sizeDelta = new Vector2(440, 38);

        var txt = CreateText("NoYouText", noYouBanner.transform, "当前没有可操控的实体！按 [Z] 撤回 或 [R] 重置", 16, TextAnchor.MiddleCenter, Color.white);
        StretchFull(txt.GetComponent<RectTransform>());
        noYouBanner.SetActive(false);
    }

    private void BuildTopRightRulesPanel(Transform parent)
    {
        var container = new GameObject("TopRightRules");
        container.transform.SetParent(parent, false);
        var cRt = container.AddComponent<RectTransform>();
        cRt.anchorMin = new Vector2(1, 1);
        cRt.anchorMax = new Vector2(1, 1);
        cRt.pivot = new Vector2(1, 1);
        cRt.anchoredPosition = new Vector2(-14, -14);
        cRt.sizeDelta = new Vector2(270, 320);

        // 标题按钮（可点击展开/收起）
        var headerGo = CreatePanel("RulesHeader", container.transform, new Color(0.08f, 0.11f, 0.18f, 0.82f));
        var hRt = headerGo.GetComponent<RectTransform>();
        hRt.anchorMin = new Vector2(0, 1);
        hRt.anchorMax = new Vector2(1, 1);
        hRt.pivot = new Vector2(0.5f, 1);
        hRt.anchoredPosition = Vector2.zero;
        hRt.sizeDelta = new Vector2(0, 32);

        var headerBtn = headerGo.AddComponent<Button>();
        headerBtn.onClick.AddListener(() =>
        {
            SfxManager.PlayUiClick();
            isRulesExpanded = !isRulesExpanded;
            RefreshRulesPanelVisibility();
        });

        rulesHeaderText = CreateText("HeaderLabel", headerGo.transform, "▼ 生效规则 (0) [Tab]", 15, TextAnchor.MiddleLeft, new Color(0.95f, 0.95f, 1f, 1f));
        var hlRt = rulesHeaderText.GetComponent<RectTransform>();
        hlRt.anchorMin = Vector2.zero;
        hlRt.anchorMax = Vector2.one;
        hlRt.offsetMin = new Vector2(10, 0);
        hlRt.offsetMax = new Vector2(-8, 0);

        // 规则列表体
        rulesPanelBody = CreatePanel("RulesBody", container.transform, new Color(0.05f, 0.07f, 0.12f, 0.72f));
        var bRt = rulesPanelBody.GetComponent<RectTransform>();
        bRt.anchorMin = new Vector2(0, 0);
        bRt.anchorMax = new Vector2(1, 1);
        bRt.offsetMin = Vector2.zero;
        bRt.offsetMax = new Vector2(0, -34);

        rulesListText = CreateText("RulesList", rulesPanelBody.transform, "", 14, TextAnchor.UpperLeft, Color.white);
        rulesListText.supportRichText = true;
        rulesListText.lineSpacing = 1.25f;
        var rlRt = rulesListText.GetComponent<RectTransform>();
        rlRt.anchorMin = Vector2.zero;
        rlRt.anchorMax = Vector2.one;
        rlRt.offsetMin = new Vector2(10, 8);
        rlRt.offsetMax = new Vector2(-10, -8);
    }

    private void BuildBottomHintBar(Transform parent)
    {
        var bar = CreatePanel("BottomHintBar", parent, new Color(0.05f, 0.07f, 0.12f, 0.65f));
        var rt = bar.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0);
        rt.anchorMax = new Vector2(0.5f, 0);
        rt.pivot = new Vector2(0.5f, 0);
        rt.anchoredPosition = new Vector2(0, 10);
        rt.sizeDelta = new Vector2(680, 30);

        var hint = CreateText("HintLabel", bar.transform,
            "WASD / 方向键 移动    |    Space 等待    |    Z 撤回    |    R 重置(可撤回)    |    Tab 规则    |    Esc 菜单",
            14, TextAnchor.MiddleCenter, new Color(0.85f, 0.9f, 0.96f, 0.88f));
        StretchFull(hint.GetComponent<RectTransform>());
    }

    private void BuildPauseOverlay(Transform parent)
    {
        pauseOverlay = CreatePanel("PauseOverlay", parent, new Color(0f, 0f, 0f, 0.65f));
        StretchFull(pauseOverlay.GetComponent<RectTransform>());

        var card = CreatePanel("PauseCard", pauseOverlay.transform, new Color(0.11f, 0.14f, 0.21f, 0.96f));
        var cRt = card.GetComponent<RectTransform>();
        cRt.anchorMin = new Vector2(0.5f, 0.5f);
        cRt.anchorMax = new Vector2(0.5f, 0.5f);
        cRt.sizeDelta = new Vector2(380, 440);

        var title = CreateText("Title", card.transform, "游戏菜单", 28, TextAnchor.MiddleCenter, Color.white);
        SetRect(title.GetComponent<RectTransform>(), 0, 180, 340, 40);

        pauseProgressText = CreateText("Progress", card.transform, "通关进度：0 / 15 关", 15, TextAnchor.MiddleCenter, new Color(0.6f, 0.95f, 0.72f, 1f));
        SetRect(pauseProgressText.GetComponent<RectTransform>(), 0, 145, 340, 26);

        // 按钮组
        CreateButton("ResumeBtn", card.transform, "继续游戏 (Esc)", 0, 98, 280, 38, new Color(0.22f, 0.52f, 0.82f, 1f), () =>
        {
            SfxManager.PlayUiClick();
            SetPauseMenuOpen(false);
        });
        CreateButton("RestartBtn", card.transform, "重置当前关卡 (R)", 0, 50, 280, 38, new Color(0.28f, 0.34f, 0.45f, 1f), () =>
        {
            SfxManager.PlayUiClick();
            SetPauseMenuOpen(false);
            LevelManager.Instance.RestartCurrentLevelWithUndo();
        });
        CreateButton("HubBtn", card.transform, "返回关卡选择", 0, 2, 280, 38, new Color(0.28f, 0.34f, 0.45f, 1f), () =>
        {
            SfxManager.PlayUiClick();
            ReturnToHub();
        });
        CreateButton("MainMenuBtn", card.transform, "返回主菜单", 0, -46, 280, 38, new Color(0.28f, 0.34f, 0.45f, 1f), () =>
        {
            SfxManager.PlayUiClick();
            SetPauseMenuOpen(false);
            LevelManager.Instance.LoadLevel(LevelManager.MAIN_MENU_LEVEL_ID);
        });

        // BGM音量滑块
        bgmSlider = CreateSliderRow(card.transform, "BGM 音量", -104, out bgmValueText, val =>
        {
            BgmManager.Instance?.SetVolume(val);
            if (bgmValueText != null) bgmValueText.text = $"{Mathf.RoundToInt(val * 100)}%";
        });

        // SFX音量滑块
        sfxSlider = CreateSliderRow(card.transform, "SFX 音量", -146, out sfxValueText, val =>
        {
            SfxManager.Instance?.SetVolume(val);
            if (sfxValueText != null) sfxValueText.text = $"{Mathf.RoundToInt(val * 100)}%";
        });

        // 网格线开关
        gridToggle = CreateToggleRow(card.transform, "显示地图网格线", -188, isOn =>
        {
            SfxManager.PlayUiClick();
            if (MainManager_InGame.GameSetting != null)
                MainManager_InGame.GameSetting.ShowGridLines = isOn;
        });

        pauseOverlay.SetActive(false);
    }

    private void BuildVictoryOverlay(Transform parent)
    {
        victoryOverlay = CreatePanel("VictoryOverlay", parent, new Color(0f, 0f, 0f, 0.68f));
        StretchFull(victoryOverlay.GetComponent<RectTransform>());

        var card = CreatePanel("VictoryCard", victoryOverlay.transform, new Color(0.10f, 0.14f, 0.22f, 0.97f));
        var cRt = card.GetComponent<RectTransform>();
        cRt.anchorMin = new Vector2(0.5f, 0.5f);
        cRt.anchorMax = new Vector2(0.5f, 0.5f);
        cRt.sizeDelta = new Vector2(420, 290);

        var title = CreateText("VictoryTitle", card.transform, "★  关卡通过！ ★", 32, TextAnchor.MiddleCenter, new Color(1f, 0.88f, 0.35f, 1f));
        SetRect(title.GetComponent<RectTransform>(), 0, 96, 380, 48);

        victorySubtitleText = CreateText("VictorySub", card.transform, "", 20, TextAnchor.MiddleCenter, Color.white);
        SetRect(victorySubtitleText.GetComponent<RectTransform>(), 0, 50, 380, 32);

        victoryStatsText = CreateText("VictoryStats", card.transform, "", 17, TextAnchor.MiddleCenter, new Color(0.82f, 0.90f, 1f, 1f));
        victoryStatsText.supportRichText = true;
        victoryStatsText.lineSpacing = 1.35f;
        SetRect(victoryStatsText.GetComponent<RectTransform>(), 0, -6, 380, 64);

        CreateButton("ContinueBtn", card.transform, "返回选关 (Enter / Space)", 0, -72, 300, 40, new Color(0.20f, 0.62f, 0.42f, 1f), () =>
        {
            SfxManager.PlayUiClick();
            ReturnToHub();
        });

        CreateButton("ReplayBtn", card.transform, "再玩一次 (R)", 0, -118, 300, 36, new Color(0.28f, 0.34f, 0.45f, 1f), () =>
        {
            SfxManager.PlayUiClick();
            ReplayCurrentLevel();
        });

        victoryOverlay.SetActive(false);
    }
    #endregion

    #region UI 工厂辅助
    private GameObject CreatePanel(string name, Transform parent, Color color)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var img = go.AddComponent<Image>();
        img.color = color;
        return go;
    }

    private Text CreateText(string name, Transform parent, string content, int fontSize, TextAnchor anchor, Color color)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var txt = go.AddComponent<Text>();
        txt.font = uiFont;
        txt.text = content;
        txt.fontSize = fontSize;
        txt.alignment = anchor;
        txt.color = color;
        return txt;
    }

    private Button CreateButton(string name, Transform parent, string label, float x, float y, float w, float h, Color bgColor, UnityEngine.Events.UnityAction onClick)
    {
        var go = CreatePanel(name, parent, bgColor);
        SetRect(go.GetComponent<RectTransform>(), x, y, w, h);
        var btn = go.AddComponent<Button>();
        var colors = btn.colors;
        colors.highlightedColor = bgColor * 1.18f;
        colors.pressedColor = bgColor * 0.85f;
        btn.colors = colors;
        btn.onClick.AddListener(onClick);

        var txt = CreateText("Label", go.transform, label, 16, TextAnchor.MiddleCenter, Color.white);
        StretchFull(txt.GetComponent<RectTransform>());
        return btn;
    }

    private Slider CreateSliderRow(Transform parent, string label, float y, out Text valueLabel, UnityEngine.Events.UnityAction<float> onChanged)
    {
        var row = new GameObject($"Row_{label}");
        row.transform.SetParent(parent, false);
        SetRect(row.AddComponent<RectTransform>(), 0, y, 310, 30);

        var lbl = CreateText("Label", row.transform, label, 15, TextAnchor.MiddleLeft, Color.white);
        SetRect(lbl.GetComponent<RectTransform>(), -112, 0, 86, 26);

        var sliderGo = new GameObject("Slider");
        sliderGo.transform.SetParent(row.transform, false);
        SetRect(sliderGo.AddComponent<RectTransform>(), 6, 0, 150, 20);
        var slider = sliderGo.AddComponent<Slider>();
        slider.minValue = 0f;
        slider.maxValue = 1f;

        var bg = CreatePanel("Background", sliderGo.transform, new Color(0.22f, 0.26f, 0.34f, 1f));
        var bgRt = bg.GetComponent<RectTransform>();
        bgRt.anchorMin = new Vector2(0, 0.35f);
        bgRt.anchorMax = new Vector2(1, 0.65f);
        bgRt.offsetMin = Vector2.zero;
        bgRt.offsetMax = Vector2.zero;

        var fillArea = new GameObject("FillArea");
        fillArea.transform.SetParent(sliderGo.transform, false);
        var faRt = fillArea.AddComponent<RectTransform>();
        faRt.anchorMin = new Vector2(0, 0.35f);
        faRt.anchorMax = new Vector2(1, 0.65f);
        faRt.offsetMin = Vector2.zero;
        faRt.offsetMax = Vector2.zero;

        var fill = CreatePanel("Fill", fillArea.transform, new Color(0.32f, 0.78f, 0.96f, 1f));
        StretchFull(fill.GetComponent<RectTransform>());
        slider.fillRect = fill.GetComponent<RectTransform>();

        var handleArea = new GameObject("HandleArea");
        handleArea.transform.SetParent(sliderGo.transform, false);
        StretchFull(handleArea.AddComponent<RectTransform>());

        var handle = CreatePanel("Handle", handleArea.transform, Color.white);
        var hRt = handle.GetComponent<RectTransform>();
        hRt.sizeDelta = new Vector2(14, 20);
        slider.handleRect = hRt;
        slider.targetGraphic = handle.GetComponent<Image>();

        slider.onValueChanged.AddListener(onChanged);

        valueLabel = CreateText("Value", row.transform, "50%", 14, TextAnchor.MiddleRight, new Color(0.8f, 0.88f, 0.96f, 1f));
        SetRect(valueLabel.GetComponent<RectTransform>(), 122, 0, 56, 26);

        return slider;
    }

    private Toggle CreateToggleRow(Transform parent, string label, float y, UnityEngine.Events.UnityAction<bool> onChanged)
    {
        var row = new GameObject($"Toggle_{label}");
        row.transform.SetParent(parent, false);
        SetRect(row.AddComponent<RectTransform>(), 0, y, 280, 28);

        var toggle = row.AddComponent<Toggle>();

        var box = CreatePanel("Box", row.transform, new Color(0.24f, 0.28f, 0.38f, 1f));
        SetRect(box.GetComponent<RectTransform>(), -110, 0, 22, 22);

        var check = CreatePanel("Checkmark", box.transform, new Color(0.35f, 0.92f, 0.58f, 1f));
        var ckRt = check.GetComponent<RectTransform>();
        ckRt.anchorMin = new Vector2(0.18f, 0.18f);
        ckRt.anchorMax = new Vector2(0.82f, 0.82f);
        ckRt.offsetMin = Vector2.zero;
        ckRt.offsetMax = Vector2.zero;

        toggle.targetGraphic = box.GetComponent<Image>();
        toggle.graphic = check.GetComponent<Image>();
        toggle.onValueChanged.AddListener(onChanged);

        var txt = CreateText("Label", row.transform, label, 15, TextAnchor.MiddleLeft, Color.white);
        SetRect(txt.GetComponent<RectTransform>(), 24, 0, 220, 26);
        return toggle;
    }

    private static void SetRect(RectTransform rt, float x, float y, float w, float h)
    {
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(x, y);
        rt.sizeDelta = new Vector2(w, h);
    }

    private static void StretchFull(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }
    #endregion
}
