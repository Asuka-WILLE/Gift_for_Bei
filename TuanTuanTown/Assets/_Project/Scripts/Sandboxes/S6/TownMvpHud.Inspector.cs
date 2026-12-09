using TuanTuanTown.Core;
using TuanTuanTown.EconomyProd;
using TuanTuanTown.GridBuilding;
using TuanTuanTown.UIAudioPolish;
using UnityEngine;
using UnityEngine.UI;

namespace TuanTuanTown.Sandbox.S6
{
    /// <summary>
    /// Phase 3B-2: building inspector (right side, under the action block). All original content is kept -
    /// upgrade / demolish / relocate / variant, + assign / reassign / recall, per-worker unassign, bread info and
    /// the plaza operations - restyled with cream + cocoa panels, soft dividers, round buttons and job pills.
    /// </summary>
    public partial class TownMvpHud
    {
        private Text _insTitle;
        private Text _insInfo;
        private Image _insBarFill;
        private Text _insWorkersHeader;
        private readonly Text[] _workerRowTexts = new Text[MaxWorkerRows];
        private readonly Button[] _workerRowButtons = new Button[MaxWorkerRows];
        private readonly GameObject[] _workerRowBgs = new GameObject[MaxWorkerRows];
        private readonly ITownWorkerInfo[] _workerRowTargets = new ITownWorkerInfo[MaxWorkerRows];
        private Button _btnAssignIdle;
        private Button _btnAssignAny;
        private Button _btnUnassign;
        private Button _btnUpgrade;
        private Text _btnUpgradeText;
        private Button _btnRelocate;
        private Button _btnDemolish;
        private readonly Button[] _variantBtns = new Button[4];
        private readonly Image[] _variantImgs = new Image[4];
        private Button _btnRecruit;
        private Text _btnRecruitText;
        private Button _btnRally;
        private Text _goalListText;
        private GameObject _plazaExtras;
        private GameObject _variantRow;

        private int _inspectorSignature = int.MinValue;

        private void BuildInspector(Transform parent)
        {
            Image panel = CozyUiTheme.MakePanel(parent, "BuildingInspector", new Vector2(InspectorWidth, InspectorHeight),
                CozyUiTheme.PanelCream, shadow: true, raycastTarget: true);
            _inspector = panel.rectTransform;
            PlaceAnchored(_inspector, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-SideMargin, -SidePanelTop), new Vector2(InspectorWidth, InspectorHeight));

            _insTitle = Label(_inspector, "Title", "", 12f, 6f, InspectorWidth - 60f, 26f, 15,
                CozyUiTheme.InkText, TextAnchor.MiddleLeft, FontStyle.Bold);

            CircleIconButton(_inspector, "Close", CozyUiTheme.GetUiIcon(_iconSet, CozyUiIconId.Close),
                InspectorWidth - 38f, 8f, 26f, CozyUiTheme.CardCream, () =>
                {
                    if (_ctrl != null && _ctrl.GridBuilding != null) _ctrl.GridBuilding.SelectBuilding(null);
                }, 0.5f);

            Divider(_inspector, 12f, 36f, InspectorWidth - 24f);

            _insInfo = WrappedLabel(_inspector, "Info", "", 12f, 40f, InspectorWidth - 24f, 70f, 11, CozyUiTheme.InkText);

            Image barBg = CozyUiTheme.MakePill(_inspector, "BarBg", new Vector2(InspectorWidth - 24f, 8f),
                CozyUiTheme.CardCream, shadow: false, raycastTarget: false);
            PlaceTopLeft(barBg.rectTransform, 12f, 112f, InspectorWidth - 24f, 8f);

            _insBarFill = CozyUiTheme.MakePill(barBg.rectTransform, "Fill", new Vector2(InspectorWidth - 24f, 8f),
                CozyUiTheme.PositiveGreen, shadow: false, raycastTarget: false);
            RectTransform fill = _insBarFill.rectTransform;
            fill.anchorMin = new Vector2(0f, 0f);
            fill.anchorMax = new Vector2(0f, 1f);
            fill.pivot = new Vector2(0f, 0.5f);
            fill.offsetMin = Vector2.zero;
            fill.offsetMax = Vector2.zero;

            _insWorkersHeader = Label(_inspector, "WorkersHeader", "", 12f, 122f, InspectorWidth - 24f, 18f, 12,
                CozyUiTheme.SubtleText, TextAnchor.MiddleLeft, FontStyle.Bold);

            for (int i = 0; i < MaxWorkerRows; i++)
            {
                int idx = i;
                float y = 142f + i * 20f;

                Image rowBg = CozyUiTheme.MakePill(_inspector, "WorkerRowBg" + i, new Vector2(InspectorWidth - 56f, 19f),
                    CozyUiTheme.CardCream, shadow: false, raycastTarget: false);
                PlaceTopLeft(rowBg.rectTransform, 12f, y, InspectorWidth - 56f, 19f);
                _workerRowBgs[i] = rowBg.gameObject;

                _workerRowTexts[i] = Label(_inspector, "WorkerRow" + i, "", 20f, y, InspectorWidth - 72f, 19f, 11,
                    CozyUiTheme.InkText, TextAnchor.MiddleLeft);

                _workerRowButtons[i] = CircleIconButton(_inspector, "WorkerOff" + i,
                    CozyUiTheme.GetUiIcon(_iconSet, CozyUiIconId.Close), InspectorWidth - 38f, y, 19f,
                    CozyUiTheme.CardCream, () => OnWorkerRowUnassign(idx), 0.5f);
                Button offButton = _workerRowButtons[i];
                AddPointerHandlers(offButton.gameObject,
                    () => ShowInfoTooltip(offButton.GetComponent<RectTransform>(), "下岗", "撤回这只团子的当前岗位"),
                    HideTooltip);
            }

            _btnAssignIdle = CozyButton(_inspector, "AssignIdle", "+ 空闲团子", 12f, 246f, 106f, 26f,
                CozyUiTheme.PositiveGreen, 12, OnAssignIdle, CozyUiTheme.HeaderText);
            _btnAssignAny = CozyButton(_inspector, "AssignAny", "他岗调派", 122f, 246f, 106f, 26f,
                CozyUiTheme.CardCream, 12, OnAssignAny);
            _btnUnassign = CozyButton(_inspector, "Unassign", "- 撤回1人", 232f, 246f, 106f, 26f,
                CozyUiTheme.WarningCoral, 12, OnUnassign, CozyUiTheme.HeaderText);

            _btnUpgrade = CozyButton(_inspector, "Upgrade", "升级", 12f, 276f, 150f, 32f,
                CozyUiTheme.HighlightHoney, 12, OnUpgrade);
            _btnUpgradeText = _btnUpgrade.GetComponentInChildren<Text>();
            _btnRelocate = CozyButton(_inspector, "Relocate", "免费搬迁", 166f, 276f, 88f, 32f,
                CozyUiTheme.CardCream, 12, OnRelocate);
            _btnDemolish = CozyButton(_inspector, "DemolishSel", "拆除50%", 258f, 276f, 80f, 32f,
                CozyUiTheme.WarningCoral, 12, OnDemolish, CozyUiTheme.HeaderText);

            var variantRowGo = new GameObject("VariantRow", typeof(RectTransform));
            variantRowGo.transform.SetParent(_inspector, false);
            PlaceTopLeft((RectTransform)variantRowGo.transform, 12f, 312f, InspectorWidth - 24f, 24f);
            _variantRow = variantRowGo;
            for (int i = 0; i < 4; i++)
            {
                int idx = i;
                _variantBtns[i] = CircleGlyphButton(variantRowGo.transform, "Variant" + i, ((char)('A' + i)).ToString(),
                    i * 32f, 0f, 24f, CozyUiTheme.CardCream, () => OnVariant(idx));
                _variantImgs[i] = _variantBtns[i].targetGraphic as Image;
            }

            Label(variantRowGo.transform, "VariantHint", "款式", 136f, 0f, 60f, 24f, 12, CozyUiTheme.SubtleText, TextAnchor.MiddleLeft);

            var extras = new GameObject("PlazaExtras", typeof(RectTransform));
            extras.transform.SetParent(_inspector, false);
            PlaceTopLeft((RectTransform)extras.transform, 12f, 340f, InspectorWidth - 24f, 112f);
            _plazaExtras = extras;

            _btnRecruit = CozyButton(extras.transform, "Recruit", "招募新团子", 0f, 0f, 180f, 34f,
                CozyUiTheme.PositiveGreen, 12, OnRecruit, CozyUiTheme.HeaderText);
            _btnRecruitText = _btnRecruit.GetComponentInChildren<Text>();
            _btnRally = CozyButton(extras.transform, "Rally", "全镇集合鼓舞", 184f, 0f, 144f, 34f,
                CozyUiTheme.HighlightHoney, 12, OnRally);
            _goalListText = WrappedLabel(extras.transform, "Goals", "", 0f, 38f, InspectorWidth - 24f, 74f, 11,
                CozyUiTheme.InkText);

            _inspector.gameObject.SetActive(false);
        }

        // ---------------------------------------------------------------------
        // Inspector button handlers (unchanged gameplay calls)
        // ---------------------------------------------------------------------

        private PlacedBuildingInstance Selected => _ctrl != null && _ctrl.GridBuilding != null ? _ctrl.GridBuilding.SelectedBuilding : null;

        private void OnAssignIdle()
        {
            var b = Selected;
            if (b != null) _ctrl.PanelAssign(b, false, out _);
        }

        private void OnAssignAny()
        {
            var b = Selected;
            if (b != null) _ctrl.PanelAssign(b, true, out _);
        }

        private void OnUnassign()
        {
            var b = Selected;
            if (b != null) _ctrl.PanelUnassign(b, out _);
        }

        private void OnWorkerRowUnassign(int idx)
        {
            var w = _workerRowTargets[idx];
            if (w != null && _ctrl.Economy != null) _ctrl.Economy.TryPanelUnassignSpecific(w, out _);
        }

        private void OnUpgrade()
        {
            var b = Selected;
            if (b != null) _ctrl.PanelUpgrade(b, out _);
        }

        private void OnRelocate()
        {
            var b = Selected;
            if (b != null) _ctrl.PanelRelocate(b);
        }

        private void OnDemolish()
        {
            var b = Selected;
            if (b != null) _ctrl.PanelDemolish(b);
        }

        private void OnVariant(int idx)
        {
            var b = Selected;
            if (b != null) _ctrl.PanelSetVariant(b, idx);
        }

        private void OnRecruit()
        {
            _ctrl.RecruitNewTuanzi(out _, out _);
        }

        private void OnRally()
        {
            var b = Selected;
            if (b != null) _ctrl.PanelRally(b, out _);
        }

        // ---------------------------------------------------------------------
        // Refresh
        // ---------------------------------------------------------------------

        private void RefreshInspector()
        {
            var sel = Selected;
            bool show = sel != null && _visible;
            if (_inspector.gameObject.activeSelf != show) _inspector.gameObject.SetActive(show);
            if (!show)
            {
                _inspectorSignature = int.MinValue;
                return;
            }

            var eco = _ctrl.Economy;
            var rule = eco != null && eco.Config != null ? eco.Config.FindRule(sel.BuildingId) : null;
            var state = eco != null ? eco.GetProductionState(sel) : null;

            int max = eco != null ? eco.GetMaxWorkers(sel) : 0;
            if (eco != null) eco.GetBuildingWorkers(sel, _workerScratch);
            else _workerScratch.Clear();

            float progress = state != null ? state.CycleProgress : (sel.IsConstructed ? 0f : sel.ConstructionProgress);
            _insBarFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(progress), 1f);

            int signature = BuildInspectorSignature(sel, eco, state, rule, max, progress);
            bool changed = signature != _inspectorSignature;
            if (changed)
            {
                _inspectorSignature = signature;
                RebuildInspectorTexts(sel, eco, rule, state, max);
            }

            bool isPlaza = sel.BuildingId == "B_TownPlaza";
            if (_plazaExtras.activeSelf != isPlaza) _plazaExtras.SetActive(isPlaza);
            if (!isPlaza || eco == null) return;
            if (!changed && !ShouldRefreshSlow()) return;

            _btnRecruitText.text = $"招募新团子\n<size=10>{eco.FormatRecruitCost()}</size>";
            eco.GetStar1Goals(_goalScratch);
            _sb.Length = 0;
            _sb.Append("<b>1★ 荒草小村 目标</b>\n");
            for (int i = 0; i < _goalScratch.Count; i++)
            {
                var g = _goalScratch[i];
                _sb.Append(g.Done ? "<color=#5EA364>[完成]</color> " : "<color=#D98D26>[进行]</color> ");
                _sb.Append(g.Label).Append(' ').Append(g.Detail).Append('\n');
            }

            _goalListText.text = _sb.ToString();
        }

        private void RebuildInspectorTexts(PlacedBuildingInstance sel, TownEconomyManager eco,
            BuildingEconomyRule rule, BuildingProductionState state, int max)
        {
            string variantName = ((BuildingVariant)sel.CurrentVariant).ToString();
            string constructing = sel.IsConstructed
                ? string.Empty
                : $"  <color=#D98D26>[施工中 {sel.ConstructionProgress * 100f:0}%]</color>";
            _insTitle.text = $"{sel.DisplayName}  Lv{sel.CurrentLevel}·{variantName}{constructing}";

            _sb.Length = 0;
            if (rule != null && rule.hasRecipe)
            {
                _sb.Append("配方: ");
                if (rule.inputs != null && rule.inputs.Length > 0)
                {
                    _sb.Append(ResourceInventory.FormatCosts(rule.inputs)).Append(" → ");
                }

                _sb.Append(ResourceInventory.FormatCosts(rule.outputs)).Append($"  /{rule.cycleSeconds:0.#}s\n");
                if (state != null)
                {
                    _sb.Append($"进度 {state.CycleProgress * 100f:0}%  效率 x{state.CombinedEfficiencyMultiplier:0.00}  约 {state.LastOutputPerMinute:0.0}/分\n");
                    _sb.Append($"状态: {state.StatusText}\n");
                }
            }
            else if (rule != null && rule.populationCapBonus > 0)
            {
                int bonus = rule.GetPopulationBonus(sel.CurrentLevel);
                _sb.Append($"提供人口上限 +{bonus}   回体力加成 +{15 * (sel.CurrentLevel - 1)}%\n");
                _sb.Append($"当前人口 {eco.CurrentPopulation}/{eco.PopulationCapacity}\n");
            }
            else
            {
                _sb.Append("该建筑暂无产出配方\n");
            }

            if (sel.BuildingId == "B_CozyBakery" && eco != null)
            {
                _sb.Append($"面包库存 {eco.GetAmount(TownResourceType.Bread)} · 已供餐 {eco.TotalMealsConsumed} 次 · 干粮 {eco.TotalFallbackRations} 次\n");
            }

            _sb.Append($"岗位 {_workerScratch.Count}/{max}");
            _insInfo.text = _sb.ToString();

            _insWorkersHeader.text = $"在岗团子 {_workerScratch.Count}/{max}";
            if (_workerScratch.Count > MaxWorkerRows) _insWorkersHeader.text += $"  (仅显示前{MaxWorkerRows}个)";

            for (int i = 0; i < MaxWorkerRows; i++)
            {
                if (i < _workerScratch.Count)
                {
                    var w = _workerScratch[i];
                    _workerRowTargets[i] = w;
                    _workerRowTexts[i].text = $"{w.DisplayName} · {StateLabel(w.AIStateName)} ×{w.WorkEfficiencyMultiplier:0.0}";
                    _workerRowTexts[i].gameObject.SetActive(true);
                    _workerRowButtons[i].gameObject.SetActive(true);
                    _workerRowBgs[i].SetActive(true);
                }
                else
                {
                    _workerRowTargets[i] = null;
                    _workerRowTexts[i].gameObject.SetActive(false);
                    _workerRowButtons[i].gameObject.SetActive(false);
                    _workerRowBgs[i].SetActive(false);
                }
            }

            if (eco != null && sel.Definition != null)
            {
                bool canUp = sel.CurrentLevel < 4;
                string upCost = canUp
                    ? (eco.FreeBuildMode ? "免费" : ResourceInventory.FormatCosts(eco.GetUpgradeCost(sel.BuildingId, sel.CurrentLevel, sel.CurrentLevel + 1)))
                    : "已满级";
                _btnUpgradeText.text = canUp ? $"升级 Lv{sel.CurrentLevel + 1}\n<size=10>{upCost}</size>" : "已满级";
                _btnUpgrade.interactable = canUp;
            }

            for (int i = 0; i < 4; i++)
            {
                Color tint = i == sel.CurrentVariant ? CozyUiTheme.HighlightHoney : CozyUiTheme.CardCream;
                SetTint(_variantBtns[i], tint);
                SetTint(_variantImgs[i], tint);
            }
        }

        private int BuildInspectorSignature(PlacedBuildingInstance sel, TownEconomyManager eco,
            BuildingProductionState state, BuildingEconomyRule rule, int max, float progress)
        {
            int signature = 17;
            signature = signature * 31 + sel.GetInstanceID();
            signature = signature * 31 + sel.CurrentLevel;
            signature = signature * 31 + sel.CurrentVariant;
            signature = signature * 31 + (sel.IsConstructed ? 1 : 0);
            signature = signature * 31 + Mathf.RoundToInt(progress * 20f);
            signature = signature * 31 + _workerScratch.Count;
            signature = signature * 31 + max;
            signature = signature * 31 + (state != null && state.StatusText != null ? state.StatusText.GetHashCode() : 0);

            if (state != null && rule != null && rule.hasRecipe)
            {
                signature = signature * 31 + Mathf.RoundToInt(state.CombinedEfficiencyMultiplier * 100f);
                signature = signature * 31 + Mathf.RoundToInt(state.LastOutputPerMinute * 10f);
            }

            for (int i = 0; i < _workerScratch.Count && i < MaxWorkerRows; i++)
            {
                var w = _workerScratch[i];
                if (w == null) continue;
                signature = signature * 31 + (w.DisplayName != null ? w.DisplayName.GetHashCode() : 0);
                signature = signature * 31 + (w.AIStateName != null ? w.AIStateName.GetHashCode() : 0);
                signature = signature * 31 + Mathf.RoundToInt(w.WorkEfficiencyMultiplier * 10f);
            }

            if (eco != null)
            {
                signature = signature * 31 + eco.CurrentPopulation;
                signature = signature * 31 + eco.TotalMealsConsumed;
                signature = signature * 31 + eco.TotalFallbackRations;
                if (sel.BuildingId == "B_CozyBakery") signature = signature * 31 + eco.GetAmount(TownResourceType.Bread);
                if (eco.FreeBuildMode) signature = signature * 31 + 7;
            }

            return signature;
        }
    }
}
