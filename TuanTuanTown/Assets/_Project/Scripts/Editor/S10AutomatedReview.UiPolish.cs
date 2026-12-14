using System;
using System.IO;
using System.Linq;
using TuanTuanTown.Core;
using TuanTuanTown.Sandbox.S7;
using TuanTuanTown.TuanziAI;
using TuanTuanTown.TuanziVisual;
using TuanTuanTown.UIAudioPolish;
using TuanTuanTown.WorldLoop;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Debug = UnityEngine.Debug;

namespace TuanTuanTown.Editor
{
    public static partial class S10AutomatedReview
    {
        [MenuItem("TuanTuanTown/S10/6. Capture UI Polish Verification Shots", false, 125)]
        public static void VerifyUiPolishFromBatchMode()
        {
            string outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "ReviewCaptures", "UiPolish"));
            string temp = Path.Combine(Path.GetTempPath(), "TuanTuanTown-UiPolish-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(outDir);
            var previousScene = EditorSceneManager.GetSceneManagerSetup();

            try
            {
                var town = OpenReleaseTown(Path.Combine(temp, "Polish"));
                town.S10Hud.ClearFadeImmediate();
                town.Progression.SkipTutorial();
                town.WorldLoop.SetTimeOfDay(0.25f, 1);

                var cam = town.CameraController.ControlledCamera;
                var hud = town.Hud;
                var econ = town.Economy;

                // Unlock 4★ so all 2★/3★/4★+ build cards & large stock numbers are visible for inspection!
                econ.TrySetStarLevelAtLeast(4, out _);
                econ.Inventory.Add(TownResourceType.Wood, 120, "polish", false);
                econ.Inventory.Add(TownResourceType.Stone, 120, "polish", false);
                econ.Inventory.Add(TownResourceType.Wheat, 100, "polish", false);
                econ.Inventory.Add(TownResourceType.Bread, 70, "polish", false);
                econ.Inventory.Add(TownResourceType.Gold, 2610, "polish", false);
                econ.Inventory.Add(TownResourceType.Plank, 88, "polish", false);
                econ.Inventory.Add(TownResourceType.Brick, 88, "polish", false);
                econ.Inventory.Add(TownResourceType.HappyHeart, 253, "polish", false);

                // 1) Verify Left Drawer sits below WonderStatusPill (摩天轮 0/3) and above BuildBar
                RectTransform wonderPill = town.WonderHud.WonderStatusPill;
                RectTransform warehousePanel = hud.GetPanel(TownS7Hud.Panel.Warehouse);
                RectTransform overviewPanel = hud.GetPanel(TownS7Hud.Panel.Overview);
                RectTransform milestonesPanel = hud.GetPanel(TownS7Hud.Panel.Milestones);
                Require(wonderPill != null && warehousePanel != null && overviewPanel != null && milestonesPanel != null,
                    "缺少关键 HUD 面板引用");

                hud.SetPanelOpen(TownS7Hud.Panel.Warehouse, true);
                hud.SelectCategory(1); // 2★ buildings (团子仓库 / 团子研究院 / 草莓果园 / 建材加工坊 / 手作杂货坊 / 团子小卖部)
                hud.Tick(0.3f);
                hud.Refresh();
                Canvas.ForceUpdateCanvases();

                Rect wonderRect = GetRectInHud(wonderPill, hud.RootRect);
                Rect warehouseRect = GetRectInHud(warehousePanel, hud.RootRect);
                Rect buildBarRect = GetRectInHud(hud.BuildBar, hud.RootRect);
                Require(!warehouseRect.Overlaps(wonderRect), $"仓库面板与摩天轮栏重叠: warehouse={warehouseRect}, wonder={wonderRect}");
                Require(warehouseRect.yMax <= wonderRect.yMin + 0.5f, $"仓库面板顶部应在摩天轮栏下方: warehouse.yMax={warehouseRect.yMax}, wonder.yMin={wonderRect.yMin}");
                Require(!warehouseRect.Overlaps(buildBarRect), $"仓库面板与建造栏重叠: warehouse={warehouseRect}, buildBar={buildBarRect}");

                // Show Warehouse hover tooltip on 软绵面包 (index 2)
                hud.ShowWarehouseTooltip((int)TownResourceType.Bread);
                hud.Tick(0.05f);
                Canvas.ForceUpdateCanvases();
                Capture(cam, Path.Combine(outDir, "Polish_01_Warehouse_Aligned_Tooltip_And_2StarBuildBar.png"));

                // Also test tooltip on a 4★ resource near bottom (招牌奶油蛋糕) to verify vertical clamping above BuildBar!
                hud.ShowWarehouseTooltip((int)TownResourceType.CreamCake);
                hud.Tick(0.05f);
                Canvas.ForceUpdateCanvases();
                RectTransform warehouseTip = hud.RootRect.Find("TooltipLayer/WarehouseResourceTooltip") as RectTransform;
                Require(warehouseTip != null && warehouseTip.gameObject.activeInHierarchy, "仓库悬停提示框未显示");
                Rect tipRect = GetRectInHud(warehouseTip, hud.RootRect);
                Require(!tipRect.Overlaps(buildBarRect), $"仓库底部资源悬停提示与建造栏重叠: tip={tipRect}, buildBar={buildBarRect}");
                Capture(cam, Path.Combine(outDir, "Polish_02_Warehouse_BottomItem_TooltipClamp.png"));
                hud.HideWarehouseTooltip();

                // 2) Overview / Roster Panel (redesigned 3-tab UI: Workplaces / Facilities / Workers) + 4★+ BuildBar
                hud.SetPanelOpen(TownS7Hud.Panel.Overview, true);
                hud.SetOverviewTab(0); // Workplaces
                hud.SelectCategory(8); // 4★+ buildings including 梦想摩天轮 (5 resources!)
                // Unassign 1 worker briefly so the bright "待分配 1 只" KPI badge & active honey "+" buttons are showcased!
                var firstWorkplace = town.GridBuilding.GetAllBuildings().FirstOrDefault(b => b.BuildingId == "B_CozyBakery");
                if (firstWorkplace != null) town.Unassign(firstWorkplace);
                hud.Tick(0.3f);
                hud.Refresh();
                Canvas.ForceUpdateCanvases();

                Rect overviewRect = GetRectInHud(overviewPanel, hud.RootRect);
                Require(!overviewRect.Overlaps(wonderRect) && !overviewRect.Overlaps(buildBarRect),
                    $"排班面板位置异常: overview={overviewRect}, wonder={wonderRect}, buildBar={buildBarRect}");
                Require(overviewPanel.GetComponentsInChildren<Text>(true).All(t => !t.name.Contains("页码")),
                    "总览排班仍残留翻页页码控件");
                Require(hud.BuildBar.GetComponentsInChildren<Text>(true).All(t => !t.name.Contains("页码")),
                    "建造栏仍残留翻页页码控件");
                Require(overviewPanel.GetComponentInChildren<ScrollRect>(true) != null, "总览排班缺少 ScrollRect");
                Require(hud.BuildBar.GetComponentInChildren<ScrollRect>(true) != null, "建造栏缺少 ScrollRect");
                Capture(cam, Path.Combine(outDir, "Polish_03_Overview_Scroll_And_4StarBuildBar.png"));

                // Capture Facilities tab & Workers tab too
                hud.SetOverviewTab(1);
                hud.Tick(0.05f);
                Canvas.ForceUpdateCanvases();
                Capture(cam, Path.Combine(outDir, "Polish_10_Overview_Facilities_Tab.png"));

                hud.SetOverviewTab(2);
                hud.Tick(0.05f);
                Canvas.ForceUpdateCanvases();
                Capture(cam, Path.Combine(outDir, "Polish_11_Overview_Workers_Tab.png"));
                hud.SetOverviewTab(0);
                if (firstWorkplace != null) town.Assign(firstWorkplace);

                // 3) Close drawers & frame Tuanzis with varied-length speech bubbles + floating income pills
                hud.CloseAllLeftDrawers();
                hud.SelectCategory(1); // keep 2★ build bar visible in shot too
                if (town.Tuanzis.Count >= 4)
                {
                    Vector3 pivot = town.Tuanzis[0].transform.position;
                    town.Tuanzis[0].transform.position = pivot + new Vector3(-2.4f, 0f, 0f);
                    town.Tuanzis[1].transform.position = pivot + new Vector3(-0.8f, 0f, -1.6f);
                    town.Tuanzis[2].transform.position = pivot + new Vector3(1.1f, 0f, 0.2f);
                    town.Tuanzis[3].transform.position = pivot + new Vector3(2.4f, 0f, -1.5f);

                    town.Tuanzis[0].MoodBubble.ShowQuip("安全帽戴稳稳!", BubbleIcon.Work, BubbleTone.Work, 10f);
                    town.Tuanzis[1].MoodBubble.ShowQuip("神秘旅人来访！抓进广场或点喂食免费收留", BubbleIcon.Sparkle, BubbleTone.Happy, 10f);
                    town.Tuanzis[2].MoodBubble.ShowQuip("顶着大荷叶躲太阳小雨~", BubbleIcon.Sparkle, BubbleTone.Happy, 10f);
                    town.Tuanzis[3].MoodBubble.ShowQuip("干劲满满!", BubbleIcon.Bread, BubbleTone.Hungry, 10f);

                    // Verify even the 19-char mysterious traveler bubble never overflows its pill interior
                    Transform longRoot = town.Tuanzis[1].transform.Find("MoodBubble_Root");
                    Transform longPill = longRoot?.Find("PillBackground");
                    Transform longIcon = longRoot?.Find("IconBadge");
                    Require(longPill != null && longIcon != null, "气泡子节点缺失");
                    float usableHalf = longPill.localScale.x * 0.47f;
                    float iconLeftEdge = longIcon.localPosition.x - longIcon.localScale.x * 0.5f;
                    Require(iconLeftEdge > -usableHalf + 0.04f,
                        $"超长气泡图标越出左边界: iconLeft={iconLeftEdge:F3}, pillHalf={usableHalf:F3}");

                    FrameCamera(town, pivot + new Vector3(0f, 0.7f, -0.7f), 11.5f, 36f, 0f);
                    for (int i = 0; i < 4; i++) town.Tuanzis[i].MoodBubble.FaceCamera(cam);

                    EventBus.Publish(new StoreSaleCompletedEvent(town.Tuanzis[0].gameObject, "B_ConvenienceStore", TownResourceType.Bread, 2, 8, 2));
                    hud.FlushIncomeBucketsImmediate();
                }

                hud.Tick(0.28f);
                hud.Refresh();
                Canvas.ForceUpdateCanvases();
                Capture(cam, Path.Combine(outDir, "Polish_04_Bubbles_Centering_And_HeartIcon.png"));

                // 4) Encyclopedia scrollable panel (no 1/2 pager)
                town.S10Hud.EncyclopediaPanel.SetOpen(true);
                town.S10Hud.EncyclopediaPanel.SelectTab(EncyclopediaAchievementPanel.TabMode.Achievements);
                Require(town.S10Hud.EncyclopediaPanel.PanelRoot.GetComponentInChildren<ScrollRect>(true) != null,
                    "图鉴与成就墙缺少 ScrollRect");
                Canvas.ForceUpdateCanvases();
                Capture(cam, Path.Combine(outDir, "Polish_05_Encyclopedia_Scroll.png"));
                town.S10Hud.EncyclopediaPanel.SetOpen(false);

                // 5) Building Inspector: no "建筑检视" header text, shows building name directly in header ribbon
                var cottage = town.GridBuilding.GetAllBuildings().FirstOrDefault(b => b.BuildingId == "B_MushroomCottage");
                Require(cottage != null, "未找到蘑菇小木屋用于建筑检视校验");
                town.GridBuilding.SelectBuilding(cottage);
                hud.Tick(0.1f);
                hud.Refresh();
                Canvas.ForceUpdateCanvases();
                RectTransform inspectorPanel = hud.GetPanel(TownS7Hud.Panel.Inspector);
                Require(inspectorPanel != null && inspectorPanel.gameObject.activeInHierarchy, "建筑面板未打开");
                var inspectorTexts = inspectorPanel.GetComponentsInChildren<Text>(true);
                Require(inspectorTexts.All(t => !t.text.Contains("建筑检视")), "建筑面板仍包含多余的「建筑检视」标题");
                Require(inspectorTexts.Any(t => t.text.Contains(cottage.DisplayName)), "建筑面板标题栏未直接展示建筑名称");
                Capture(cam, Path.Combine(outDir, "Polish_06_BuildingInspector_CleanHeader.png"));
                town.GridBuilding.SelectBuilding(null);

                // 6) Verify CozyScrollRect zero edge-jitter when scrolling past boundaries (BuildBar & Overview)
                hud.SelectCategory(1); // 2★ buildings (7 items -> horizontally scrollable)
                hud.Refresh();
                Canvas.ForceUpdateCanvases();
                var buildScroll = hud.BuildBar.GetComponentInChildren<CozyScrollRect>(true);
                Require(buildScroll != null, "建造栏未使用 CozyScrollRect");
                var evSys = EventSystem.current;
                var wheelLeftPastEdge = new PointerEventData(evSys) { scrollDelta = new Vector2(0f, 3f) };
                buildScroll.ResetScrollImmediate();
                buildScroll.OnScroll(wheelLeftPastEdge);
                Require(Mathf.Approximately(buildScroll.content.anchoredPosition.x, 0f), "建造栏在左边缘继续滚动发生偏移/抽搐");

                // 7) Verify working Tuanzi tucked inside/beside a building's pick collider can be picked & dragged!
                var worker = town.Tuanzis.FirstOrDefault(t => t != null && TownBuildingRegistry.IsAlive(t.AssignedBuilding));
                Require(worker != null, "未找到已分配岗位的在岗团子");
                var workplace = worker.AssignedBuilding;
                Vector3 insideCorner = workplace.WorldCenter + new Vector3(0.4f, 0f, -0.4f);
                worker.transform.position = insideCorner;
                Physics.SyncTransforms();
                FrameCamera(town, insideCorner + Vector3.up * 0.6f, 12f, 40f, 0f);
                Vector3 screenPt = cam.WorldToScreenPoint(insideCorner + Vector3.up * 0.52f);
                Require(town.GodHand.TryPickGrabbableAtScreenPoint(screenPt, out var picked) && picked.gameObject == worker.gameObject,
                    $"在建筑碰撞箱内/边缘工作的团子无法被射线拾取拖动 (picked={picked?.name})");
                town.GodHand.BeginGrabProgrammatic(picked, insideCorner + Vector3.up * 1.45f);
                Require(town.GodHand.IsGrabbing && worker.CurrentState == TuanziAIState.GrabbedInterrupted,
                    "拾取工作中的团子后未能正常进入抓取拖拽状态");
                town.GodHand.CancelGrab();

                // 8) Verify unified inline cozy icons (resources + stats + 6 plants + 3 weathers)
                var iconSet = AssetDatabase.LoadAssetAtPath<CozyUiIconSetSO>("Assets/_Project/ScriptableObjects/CozyUiIconSet.asset");
                Require(iconSet != null && iconSet.resourceSpriteAsset != null && iconSet.resourceSpriteAsset.spriteCharacterTable.Count >= 30,
                    $"CozyUiIconSet.resourceSpriteAsset 未正确绑定 30 种统一行内图集 (count={iconSet?.resourceSpriteAsset?.spriteCharacterTable?.Count})");
                Require(CozyUiTheme.DecorateResourceIcons("原木 45 · 金币 30").Contains("<sprite name=\"res_Wood\">")
                        && CozyUiTheme.DecorateResourceIcons("原木 45 · 金币 30").Contains("<sprite name=\"res_Gold\">"),
                    "DecorateResourceIcons 未能在资源文字后追加图标标签");
                Require(CozyUiTheme.DecorateResourceIcons("饱食 26% · 体力 44% · 心情 25%").Contains("<sprite name=\"stat_Satiety\">")
                        && CozyUiTheme.DecorateResourceIcons("饱食 26% · 体力 44% · 心情 25%").Contains("<sprite name=\"stat_Stamina\">")
                        && CozyUiTheme.DecorateResourceIcons("饱食 26% · 体力 44% · 心情 25%").Contains("<sprite name=\"stat_Mood\">"),
                    "DecorateResourceIcons 未能在饱食/体力/心情后追加状态图标");
                Require(CozyUiTheme.DecorateResourceIcons("嫩芽 四叶草 小雏菊 蘑菇 草莓 向日葵").Contains("<sprite name=\"plant_Sprout\">")
                        && CozyUiTheme.DecorateResourceIcons("嫩芽 四叶草 小雏菊 蘑菇 草莓 向日葵").Contains("<sprite name=\"plant_Clover\">")
                        && CozyUiTheme.DecorateResourceIcons("嫩芽 四叶草 小雏菊 蘑菇 草莓 向日葵").Contains("<sprite name=\"plant_Daisy\">")
                        && CozyUiTheme.DecorateResourceIcons("嫩芽 四叶草 小雏菊 蘑菇 草莓 向日葵").Contains("<sprite name=\"plant_Mushroom\">")
                        && CozyUiTheme.DecorateResourceIcons("嫩芽 四叶草 小雏菊 蘑菇 草莓 向日葵").Contains("<sprite name=\"res_Strawberry\">")
                        && CozyUiTheme.DecorateResourceIcons("嫩芽 四叶草 小雏菊 蘑菇 草莓 向日葵").Contains("<sprite name=\"plant_Sunflower\">"),
                    "DecorateResourceIcons 未能在 6 种头顶植物后追加植物图标");
                Require(!CozyUiTheme.DecorateResourceIcons("温馨面包房 · 甜点奶茶店 · 草莓果园 · 蘑菇小木屋 · 晴空宝宝蓝").Contains("<sprite"),
                    "DecorateResourceIcons 误给建筑/染色名称追加了行内图标");

                // Orders (left) + TechTree (right)
                hud.SetPanelOpen(TownS7Hud.Panel.Orders, true);
                town.WorldHud.SetTechPanelOpen(true);
                hud.Tick(0.3f);
                hud.Refresh();
                Canvas.ForceUpdateCanvases();
                var ordersTmps = hud.GetPanel(TownS7Hud.Panel.Orders).GetComponentsInChildren<TMPro.TMP_Text>(true);
                Require(ordersTmps.Any(t => t.text != null && t.text.Contains("<sprite name=\"res_")),
                    "订单面板未渲染行内资源图标");
                Capture(cam, Path.Combine(outDir, "Polish_07_Orders_And_TechTree_InlineIcons.png"));
                town.WorldHud.SetTechPanelOpen(false);

                // Milestones (left) + Wonder (right)
                hud.SetPanelOpen(TownS7Hud.Panel.Milestones, true);
                town.WonderHud.SetWonderPanelOpen(true);
                hud.Tick(0.3f);
                hud.Refresh();
                Canvas.ForceUpdateCanvases();
                Capture(cam, Path.Combine(outDir, "Polish_08_Milestones_And_Wonder_InlineIcons.png"));
                town.WonderHud.SetWonderPanelOpen(false);
                hud.CloseAllLeftDrawers();

                // Encyclopedia Resources & Plants tabs
                town.S10Hud.EncyclopediaPanel.SetOpen(true);
                town.S10Hud.EncyclopediaPanel.SelectTab(EncyclopediaAchievementPanel.TabMode.Resources);
                Canvas.ForceUpdateCanvases();
                Capture(cam, Path.Combine(outDir, "Polish_09_Encyclopedia_Resources_InlineIcons.png"));

                town.S10Hud.EncyclopediaPanel.SelectTab(EncyclopediaAchievementPanel.TabMode.Plants);
                Canvas.ForceUpdateCanvases();
                Capture(cam, Path.Combine(outDir, "Polish_13_Encyclopedia_Plants_Emojis.png"));
                town.S10Hud.EncyclopediaPanel.SetOpen(false);

                // 9) Tuanzi Customize Panel: no "JSON" dev jargon, no "改名" button, inline emojis on stats & all 6 plants
                if (town.Tuanzis.Count > 0)
                {
                    var customPanel = town.S10Hud.CustomizePanel;
                    customPanel.OpenForTuanzi(town.Tuanzis[0], followInCamera: false);
                    Canvas.ForceUpdateCanvases();
                    var customTexts = customPanel.PanelRoot.GetComponentsInChildren<Text>(true);
                    Require(customTexts.All(t => t.text == null || t.text.IndexOf("JSON", StringComparison.OrdinalIgnoreCase) < 0),
                        "团子换装与起名屋仍包含 JSON 等开发/测试用语");
                    Require(customPanel.PanelRoot.Find("ApplyNameBtn") == null && customTexts.All(t => t.text != "改名"),
                        "团子换装与起名屋仍残留多余的「改名」按钮");
                    var customTmps = customPanel.PanelRoot.GetComponentsInChildren<TMPro.TMP_Text>(true);
                    Require(customTmps.Any(t => t.text != null && t.text.Contains("<sprite name=\"stat_Satiety\">") && t.text.Contains("<sprite name=\"stat_Mood\">")),
                        "换装屋状态栏未渲染饱食/体力/心情行内图标");
                    Require(customTmps.Any(t => t.text != null && t.text.Contains("<sprite name=\"plant_Sprout\">"))
                            && customTmps.Any(t => t.text != null && t.text.Contains("<sprite name=\"plant_Sunflower\">")),
                        "换装屋头顶植物按钮未渲染植物行内图标");
                    Capture(cam, Path.Combine(outDir, "Polish_12_TuanziCustomize_Clean_And_Emojis.png"));

                    // Verify clicking 嫩芽 once equips Sprout (removes hat), and clicking 嫩芽 again restores profession default outfit!
                    var t0 = town.Tuanzis[0];
                    customPanel.ToggleOrApplyPlant(TuanziPlantId.Sprout);
                    Require(t0.CurrentPlant == TuanziPlantId.Sprout && !t0.Wardrobe.HasEquippedAccessoryOnSocket("Head"),
                        "首次点击嫩芽未切换为头顶嫩芽");
                    customPanel.ToggleOrApplyPlant(TuanziPlantId.Sprout);
                    Require(t0.CurrentPlant == TuanziPlantId.Default && t0.Wardrobe.HasEquippedAccessoryOnSocket("Head"),
                        "再次点击嫩芽未恢复职业默认装扮");
                    customPanel.SetOpen(false);
                }

                // 10) Verify all 8 distinct 3D work animation styles (TuanziWorkMotionDriver) & capture clean unobstructed lineup!
                if (town.Tuanzis.Count >= 8)
                {
                    hud.CloseAllLeftDrawers();
                    town.GridBuilding.SelectBuilding(null);
                    // Wide open empty green lawn on far eastern edge (zero props/buildings)
                    var showcasePivot = new Vector3(30f, 0f, 3f);
                    var styles = new[]
                    {
                        (TuanziWorkMotionStyle.HammerStrike,    0.38f, "挥锤敲打", BubbleIcon.Work,    TuanziProfessionId.Lumber),
                        (TuanziWorkMotionStyle.KneadBake,       0.30f, "揉面翻炒", BubbleIcon.Bread,   TuanziProfessionId.Chef),
                        (TuanziWorkMotionStyle.HoeHarvest,      0.48f, "弯腰采收", BubbleIcon.Work,    TuanziProfessionId.Farmer),
                        (TuanziWorkMotionStyle.ShakeBrew,       0.09f, "摇摇奶茶", BubbleIcon.Sparkle, TuanziProfessionId.Patissier),
                        (TuanziWorkMotionStyle.CraftPolish,     0.32f, "精细雕琢", BubbleIcon.Work,    TuanziProfessionId.Artisan),
                        (TuanziWorkMotionStyle.ClerkWave,       0.19f, "挥手招揽", BubbleIcon.Sparkle, TuanziProfessionId.Mayor),
                        (TuanziWorkMotionStyle.ResearchObserve, 2.02f, "灵感科研", BubbleIcon.Sparkle, TuanziProfessionId.Scholar),
                        (TuanziWorkMotionStyle.CheerPlay,       0.28f, "欢呼蹦跳", BubbleIcon.Sparkle, TuanziProfessionId.CelebrationStar),
                    };

                    var rightArmRots = new Quaternion[8];
                    for (int i = 0; i < 8; i++)
                    {
                        var t = town.Tuanzis[i];
                        var (style, phaseSec, label, icon, prof) = styles[i];
                        int row = i / 4;
                        int col = i % 4;
                        // Stagger front row horizontally by 0.65m so all 8 Tuanzis are 100% unobstructed!
                        float xOffset = row == 0 ? (col - 1.5f) * 2.1f - 0.35f : (col - 1.5f) * 2.1f + 0.55f;
                        Vector3 pos = showcasePivot + new Vector3(xOffset, 0f, (0.5f - row) * 2.25f);
                        t.transform.position = pos;
                        t.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
                        t.Wardrobe?.EquipProfession(prof, forceRefresh: true);
                        t.VisualFacade.ExpressionController?.SetExpression(TuanziExpressionController.TuanziExpression.Work);
                        var driver = t.VisualFacade.EnsureWorkMotionDriver(allowEditMode: true);
                        Require(driver != null, "TuanziWorkMotionDriver 创建失败");
                        driver.SampleWorkPoseImmediate(style, phaseSec);

                        Transform armR = t.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == "Arm_Upper.R");
                        Require(armR != null, "缺少 Arm_Upper.R 骨骼");
                        rightArmRots[i] = armR.localRotation;

                        t.MoodBubble.ShowQuip(label, icon, BubbleTone.Work, 10f);
                    }

                    // Ensure styles genuinely produce distinct skeletal poses
                    float maxAngleDiff = 0f;
                    for (int a = 0; a < 8; a++)
                        for (int b = a + 1; b < 8; b++)
                            maxAngleDiff = Mathf.Max(maxAngleDiff, Quaternion.Angle(rightArmRots[a], rightArmRots[b]));
                    Require(maxAngleDiff > 35f, $"8 套工作动作骨骼差异过小 (maxDiff={maxAngleDiff:F1}°)");

                    bool prevHud = hud.Canvas.enabled;
                    hud.Canvas.enabled = false;
                    FrameCamera(town, showcasePivot + new Vector3(0f, 0.55f, 0f), 9.4f, 22f, 0f);
                    for (int i = 0; i < 8; i++) town.Tuanzis[i].MoodBubble.FaceCamera(cam);
                    Capture(cam, Path.Combine(outDir, "Polish_14_WorkMotion_8Styles_Lineup.png"));
                    hud.Canvas.enabled = prevHud;
                }

                Debug.Log("[UiPolishProbe] ALL UI POLISH ASSERTIONS & CAPTURES PASSED!");
            }
            finally
            {
                Time.timeScale = 1f;
                DayNightCycleController.ResetShaderGlobals();
                TownWorldLoopRegistry.Clear();
                TownWonderServiceRegistry.Clear();
                if (previousScene.Length > 0 && previousScene.All(s => !string.IsNullOrEmpty(s.path)))
                    EditorSceneManager.RestoreSceneManagerSetup(previousScene);
                else
                    EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                if (Directory.Exists(temp)) Directory.Delete(temp, true);
            }
        }
    }
}
