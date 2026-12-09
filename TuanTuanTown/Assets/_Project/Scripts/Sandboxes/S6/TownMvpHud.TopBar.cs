using TuanTuanTown.Core;
using TuanTuanTown.EconomyProd;
using TuanTuanTown.UIAudioPolish;
using UnityEngine;
using UnityEngine.UI;

namespace TuanTuanTown.Sandbox.S6
{
    /// <summary>
    /// Phase 3B-2: the three floating top blocks (town / resources / actions) plus the hover tooltip.
    /// Nothing here spans the full screen edge - each block floats with an 18px margin on a 1280x720 canvas.
    /// </summary>
    public partial class TownMvpHud
    {
        private const float TownBlockWidth = 236f;
        private const float ResBlockWidth = 394f;
        private const float ActionBlockWidth = 396f;
        private const float ResChipWidth = 88f;
        private const float ResChipHeight = 38f;

        private int _shownPopulation = -1;
        private int _shownPopulationCap = -1;
        private int _shownStar = -1;
        private int _shownGoalsDone = -1;
        private int _shownGoalsTotal = -1;
        private readonly bool[] _resFullShown = new bool[4];

        private void BuildTopBlocks(Transform parent)
        {
            BuildTownBlock(parent);
            BuildResourceBlock(parent);
            BuildActionBlock(parent);
        }

        // ---------------------------------------------------------------------
        // Top-left: town name + star badge + population chip (opens the roster panel)
        // ---------------------------------------------------------------------

        private void BuildTownBlock(Transform parent)
        {
            Image panel = CozyUiTheme.MakePanel(parent, "TownBlock", new Vector2(TownBlockWidth, TopBlockHeight),
                CozyUiTheme.PanelCream, shadow: true, raycastTarget: true);
            _townBlock = panel.rectTransform;
            PlaceAnchored(_townBlock, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(SideMargin, -TopMargin), new Vector2(TownBlockWidth, TopBlockHeight));

            Image badge = CozyUiTheme.MakeCircleBadge(_townBlock, "StarBadge", 42f, CozyUiTheme.CardCream, shadow: false, raycastTarget: false);
            PlaceTopLeft(badge.rectTransform, 8f, 8f, 42f, 42f);
            Image star = CozyUiTheme.MakeIcon(badge.rectTransform, "Star", CozyUiTheme.GetUiIcon(_iconSet, CozyUiIconId.Star), 26f);
            star.rectTransform.anchoredPosition = Vector2.zero;

            Label(_townBlock, "TownName", "团团镇", 56f, 6f, 92f, 24f, 17, CozyUiTheme.InkText, TextAnchor.MiddleLeft, FontStyle.Bold);
            _goalText = Label(_townBlock, "StarGoal", "", 56f, 30f, 92f, 20f, 11, CozyUiTheme.SubtleText, TextAnchor.MiddleLeft);

            Button pop = ChipButton(_townBlock, "Population", CozyUiTheme.GetUiIcon(_iconSet, CozyUiIconId.Population),
                "0/0", 150f, 12f, 78f, 34f, CozyUiTheme.CardCream, 14, () => ToggleSidePanel(SidePanelRoster));
            _popText = pop.GetComponentInChildren<Text>();
            AddPointerHandlers(pop.gameObject,
                () => ShowInfoTooltip(pop.GetComponent<RectTransform>(), "人口", "点击打开排班总览\n团子上岗 / 调派 / 撤回"),
                HideTooltip);
        }

        // ---------------------------------------------------------------------
        // Top-center: wood / wheat / bread / gold (icon + number, pulse, hover tooltip)
        // ---------------------------------------------------------------------

        private void BuildResourceBlock(Transform parent)
        {
            Image panel = CozyUiTheme.MakePanel(parent, "ResourceBlock", new Vector2(ResBlockWidth, TopBlockHeight),
                CozyUiTheme.PanelCream, shadow: true, raycastTarget: true);
            _resBlock = panel.rectTransform;
            PlaceAnchored(_resBlock, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -TopMargin), new Vector2(ResBlockWidth, TopBlockHeight));

            for (int i = 0; i < HudResourceTypes.Length; i++)
            {
                int index = i;
                var type = HudResourceTypes[i];

                Image chip = CozyUiTheme.MakePill(_resBlock, "Res_" + type, new Vector2(ResChipWidth, ResChipHeight),
                    CozyUiTheme.CardCream, shadow: false, raycastTarget: true);
                RectTransform rect = chip.rectTransform;
                PlaceTopLeft(rect, 12f + i * (ResChipWidth + 6f), 10f, ResChipWidth, ResChipHeight);

                Image icon = CozyUiTheme.MakeIcon(rect, "Icon", CozyUiTheme.GetResourceIcon(_iconSet, type), 26f);
                PlaceTopLeft(icon.rectTransform, 8f, 6f, 26f, 26f);

                Text text = Label(rect, "Value", "0", 38f, 0f, ResChipWidth - 44f, ResChipHeight, 16,
                    CozyUiTheme.InkText, TextAnchor.MiddleCenter, FontStyle.Bold);

                _resChips[i] = chip;
                _resRects[i] = rect;
                _resTexts[i] = text;

                AddPointerHandlers(chip.gameObject, () => ShowResourceTooltip(rect, index), HideTooltip);
            }
        }

        // ---------------------------------------------------------------------
        // Top-right: 1x / 2x / 3x, warehouse / roster / goals, gear (settings)
        // ---------------------------------------------------------------------

        private void BuildActionBlock(Transform parent)
        {
            Image panel = CozyUiTheme.MakePanel(parent, "ActionBlock", new Vector2(ActionBlockWidth, TopBlockHeight),
                CozyUiTheme.PanelCream, shadow: true, raycastTarget: true);
            _actionBlock = panel.rectTransform;
            PlaceAnchored(_actionBlock, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-SideMargin, -TopMargin), new Vector2(ActionBlockWidth, TopBlockHeight));

            for (int i = 0; i < MainSpeedValues.Length; i++)
            {
                int index = i;
                Button speed = ChipButton(_actionBlock, "Speed" + i, null, $"{MainSpeedValues[i]:0}x",
                    10f + i * 44f, 12f, 40f, 34f, CozyUiTheme.CardCream, 14, () => _ctrl.SetSimSpeed(MainSpeedValues[index]));
                _speedButtons[i] = speed;
                _speedImgs[i] = speed.targetGraphic as Image;
            }

            float x = 146f;
            Button warehouse = ChipButton(_actionBlock, "Warehouse", CozyUiTheme.GetUiIcon(_iconSet, CozyUiIconId.Warehouse),
                "仓库", x, 12f, 66f, 34f, CozyUiTheme.CardCream, 12, () => ToggleSidePanel(SidePanelWarehouse));
            x += 70f;
            Button roster = ChipButton(_actionBlock, "Roster", CozyUiTheme.GetUiIcon(_iconSet, CozyUiIconId.Roster),
                "排班", x, 12f, 66f, 34f, CozyUiTheme.CardCream, 12, () => ToggleSidePanel(SidePanelRoster));
            x += 70f;
            Button goals = ChipButton(_actionBlock, "Goals", CozyUiTheme.GetUiIcon(_iconSet, CozyUiIconId.Milestones),
                "目标", x, 12f, 66f, 34f, CozyUiTheme.CardCream, 12, () => ToggleSidePanel(SidePanelGoals));
            x += 70f;

            CircleIconButton(_actionBlock, "Settings", CozyUiTheme.GetUiIcon(_iconSet, CozyUiIconId.Gear),
                x + 2f, 12f, 34f, CozyUiTheme.CardCream, () => ToggleSidePanel(SidePanelSettings), 0.6f);

            AddPointerHandlers(warehouse.gameObject,
                () => ShowInfoTooltip(warehouse.GetComponent<RectTransform>(), "仓库", "查看全部资源库存与容量"), HideTooltip);
            AddPointerHandlers(roster.gameObject,
                () => ShowInfoTooltip(roster.GetComponent<RectTransform>(), "排班总览", "岗位与团子一览 · 一键安排空闲团子"), HideTooltip);
            AddPointerHandlers(goals.gameObject,
                () => ShowInfoTooltip(goals.GetComponent<RectTransform>(), "目标", "1★ 荒草小村 阶段目标"), HideTooltip);
        }

        // ---------------------------------------------------------------------
        // Refresh
        // ---------------------------------------------------------------------

        private void RefreshTop()
        {
            var eco = _ctrl.Economy;
            if (eco == null) return;

            for (int i = 0; i < HudResourceTypes.Length; i++)
            {
                var type = HudResourceTypes[i];
                int amount = eco.GetAmount(type);
                int capacity = eco.GetCapacity(type);

                if (amount != _resShownAmount[i] || capacity != _resShownCapacity[i])
                {
                    _resShownAmount[i] = amount;
                    _resShownCapacity[i] = capacity;
                    _resTexts[i].text = amount.ToString();
                }

                bool full = type != TownResourceType.Gold && capacity > 0 && amount >= capacity;
                if (full != _resFullShown[i])
                {
                    _resFullShown[i] = full;
                    _resChips[i].color = full
                        ? Color.Lerp(CozyUiTheme.CardCream, CozyUiTheme.WarningCoral, 0.22f)
                        : CozyUiTheme.CardCream;
                }

                bool pulse = _resPulse[i] > 0f;
                Color color = pulse ? CozyUiTheme.HighlightBorder : (full ? CozyUiTheme.WarningCoral : CozyUiTheme.InkText);
                if (_resTexts[i].color != color) _resTexts[i].color = color;

                float scale = 1f + Mathf.Clamp01(_resPulse[i] / 0.6f) * 0.06f;
                if (_resRects[i] != null) _resRects[i].localScale = new Vector3(scale, scale, 1f);
            }

            int pop = eco.CurrentPopulation;
            int popCap = eco.PopulationCapacity;
            if (pop != _shownPopulation || popCap != _shownPopulationCap)
            {
                _shownPopulation = pop;
                _shownPopulationCap = popCap;
                if (_popText != null) _popText.text = $"{pop}/{popCap}";
            }

            // Goal entries are allocated by M6: only re-query every 5th refresh (~0.5s).
            if (ShouldRefreshSlow() || _shownGoalsTotal < 0)
            {
                eco.GetStar1Goals(_goalScratch);
                int done = 0;
                for (int i = 0; i < _goalScratch.Count; i++)
                {
                    if (_goalScratch[i].Done) done++;
                }

                int star = eco.CurrentStarLevel;
                if (star != _shownStar || done != _shownGoalsDone || _goalScratch.Count != _shownGoalsTotal)
                {
                    _shownStar = star;
                    _shownGoalsDone = done;
                    _shownGoalsTotal = _goalScratch.Count;
                    if (_goalText != null) _goalText.text = $"{star}★ 目标 {done}/{_goalScratch.Count}";
                }
            }

            if (!Mathf.Approximately(_shownSimSpeed, _ctrl.SimSpeed))
            {
                _shownSimSpeed = _ctrl.SimSpeed;
                for (int i = 0; i < _speedButtons.Length; i++)
                {
                    bool active = Mathf.Approximately(_ctrl.SimSpeed, MainSpeedValues[i]);
                    Color tint = active ? CozyUiTheme.HighlightHoney : CozyUiTheme.CardCream;
                    SetTint(_speedButtons[i], tint);
                    SetTint(_speedImgs[i], tint);
                }
            }

            RefreshDevFreeBuildButton(eco);
        }
    }
}
