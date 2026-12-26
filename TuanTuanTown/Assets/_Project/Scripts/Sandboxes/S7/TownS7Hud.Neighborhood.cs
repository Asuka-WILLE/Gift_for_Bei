using System.Collections.Generic;
using TuanTuanTown.GridBuilding;
using TuanTuanTown.UIAudioPolish;
using UnityEngine;
using UnityEngine.UI;
using J = TuanTuanTown.UIAudioPolish.JournalUi;
using Plan = TuanTuanTown.GridBuilding.TownUrbanPlanner.NeighborhoodPlan;

namespace TuanTuanTown.Sandbox.S7
{
    public sealed partial class TownS7Hud
    {
        private bool _smart;
        private int _siteVariant;
        private NeighborhoodOverlay _siteOverlay;
        private Vector2Int _planAim, _lastAim;
        private Vector3 _previewCameraPosition, _lastCameraPosition;
        private float _panDelay;
        private float _supplyCheck;
        private Plan _neighborhood, _pendingPlan, _drawnPlan;
        private GameObject _manualBill, _smartBill;
        private Button _modeButton, _siteButton;
        private Text _layoutTitle;
        private readonly Text[] _uses = new Text[4];
        private RectTransform _layoutMap;
        private readonly List<Image> _mapMarks = new List<Image>();
        private static readonly string[] UseLabels = { "住宅", "农牧", "商铺", "配套" };
        private static readonly Color[] UseColors = {
            CozyUiTheme.FromHex("#E6886C"), CozyUiTheme.FromHex("#E6AD3C"),
            CozyUiTheme.FromHex("#639FBE"), CozyUiTheme.FromHex("#9983B6")
        };

        private static readonly string[] LayoutNames = { "花园环街", "林荫长街", "十字街坊", "双巷庭院" };
        private static readonly int[] LotCounts = { 0, 3, 5, 8 };
        private TownUrbanPlanner.NeighborhoodSettings _preferences = TownUrbanPlanner.NeighborhoodSettings.Default;
        private readonly List<(Button button, int row, int value)> _settingButtons = new List<(Button, int, int)>();
        private readonly Text[] _actual = new Text[6];
        private Button _changeLayout, _shufflePlan, _toggleBill;
        private Text _layoutName, _quickStats;
        private GameObject _layoutBar, _customBox;
        private bool _showBill;

        private void BuildNeighborhoodSettings()
        {
            var bar = J.Box(_planPaper, "街区样式", "flat", 22, 101, 406, 44);
            _layoutBar = bar.gameObject;
            bar.color = J.Leaf;
            _layoutName = J.Text(bar.transform, _iconSet, "", 13, 3, 100, 38, 16, J.Mint, TextAnchor.MiddleLeft);
            _changeLayout = J.ActionButton(bar.transform, _iconSet, "换样式", Act(() => ChangeLayout(false)), 106, 5, 86, 34, false, 15);
            J.Tint(_changeLayout, Color.white);
            _shufflePlan = J.ActionButton(bar.transform, _iconSet, "换方案", Act(() => ChangeLayout(true)), 198, 5, 85, 34, false, 15);
            J.Tint(_shufflePlan, J.Honey);
            _toggleBill = J.ActionButton(bar.transform, _iconSet, "施工清单", Act(() => _showBill = !_showBill),
                289, 5, 110, 34, false, 15);
            J.Tint(_toggleBill, Color.white);

            var box = J.Box(_planPaper, "街区设置", "flat", 22, 154, 406, 262);
            _customBox = box.gameObject;
            box.color = J.Sand;
            string[] rows = { "建筑数量", "建筑密度", "绿植数量", "长椅数量", "路灯数量", "娱乐设施" };
            string[] levels = { "关", "低", "中", "高" };
            for (int i = 0; i < rows.Length; i++)
            {
                int row = i;
                int y = 7 + 41 * i + (i > 1 ? 4 : 0);
                if (i == 2) J.Box(box.transform, "分隔", "flat", 14, y-6, 378, 1).color = CozyUiTheme.FromHex("#DFCFB5");
                J.Text(box.transform, _iconSet, rows[i], 14, y, 76, 34, 16, J.Ink, TextAnchor.MiddleLeft);
                _actual[i] = J.Text(box.transform, _iconSet, "", 91, y, 42, 34, 13, J.Muted, TextAnchor.MiddleLeft, false);
                int start = i == 1 ? 1 : 0;
                int width = i == 1 ? 80 : 59;
                for (int j = start; j < 4; j++)
                {
                    int value = j;
                    string label = i == 0 ? (j == 0 ? "自动" : LotCounts[j] + " 栋") : levels[j];
                    var b = J.ActionButton(box.transform, _iconSet, label, Act(() => SetPreference(row, value)),
                        139 + (j - start) * (width + 5), y, width, 34, false, 15);
                    b.name = rows[i] + "_" + label;
                    _settingButtons.Add((b, row, value));
                }
            }
            _quickStats = J.Text(_planPaper, _iconSet, "", 22, 419, 406, 25, 14, J.Ink);
        }

        private int Preference(int row)
        {
            switch (row)
            {
                case 0: return System.Array.IndexOf(LotCounts, _preferences.Buildings);
                case 1: return _preferences.Density;
                case 2: return _preferences.Greenery;
                case 3: return _preferences.Benches;
                case 4: return _preferences.Lamps;
                default: return _preferences.Leisure;
            }
        }

        private void SetPreference(int row, int value)
        {
            if (_pendingPlan != null || _planCompleted || Preference(row) == value) return;
            switch (row)
            {
                case 0: _preferences.Buildings = LotCounts[value]; break;
                case 1: _preferences.Density = value; break;
                case 2: _preferences.Greenery = value; break;
                case 3: _preferences.Benches = value; break;
                case 4: _preferences.Lamps = value; break;
                case 5: _preferences.Leisure = value; break;
            }
            ResetPreview();
        }

        private void ChangeLayout(bool sameStyle)
        {
            if (_pendingPlan != null || _planCompleted || _neighborhood == null || _planAim != ViewCell()) return;
            var next = TownUrbanPlanner.NextLayout(_town.GridBuilding, _neighborhood, sameStyle);
            if (next == _neighborhood)
            {
                _town.Feedback(false, sameStyle ? "暂无新方案" : "空间不足，请减少建筑数量");
                return;
            }
            _preferences = next.Settings;
            _neighborhood = next;
        }

        private void ShowNeighborhoodControls(bool smart, bool details)
        {
            _layoutBar.SetActive(smart);
            _customBox.SetActive(smart && !details);
            _quickStats.gameObject.SetActive(smart && !details);
            _smartBill.SetActive(smart && details);
            _planCost.gameObject.SetActive(!smart || details);
            _planHint.gameObject.SetActive(!smart || details);
            foreach (var row in _planCosts) row.gameObject.SetActive(!smart || details);
        }

        private void RefreshSettings(Plan plan, bool details, bool moving)
        {
            ShowNeighborhoodControls(true, details);
            var layout = (int)plan.Settings.Layout;
            _layoutName.text = LayoutNames[layout];
            bool editable = !_planCompleted && _pendingPlan == null;
            _changeLayout.gameObject.SetActive(editable);
            _changeLayout.interactable = plan.Error == null && !moving;
            _shufflePlan.gameObject.SetActive(editable);
            _shufflePlan.interactable = _changeLayout.interactable;
            _toggleBill.gameObject.SetActive(editable);
            _toggleBill.GetComponentInChildren<Text>(true).text = details ? "调整设置" : "施工清单";
            if (details) return;
            foreach (var option in _settingButtons)
            {
                bool active = Preference(option.row) == option.value;
                J.Tint(option.button, active ? J.Mint : Color.white);
                option.button.GetComponentInChildren<Text>(true).color = active ? Color.white : J.Muted;
            }
            _actual[0].text = plan.Lots.Count + " 栋";
            _actual[1].text = "";
            _actual[2].text = plan.Plants + " 处";
            _actual[3].text = plan.Seats + " 张";
            _actual[4].text = plan.Lights + " 盏";
            _actual[5].text = plan.Attractions + " 处";
            bool limited = plan.Settings.Buildings > plan.Lots.Count;
            _quickStats.color = limited || plan.Error != null ? J.Coral : J.Ink;
            _quickStats.text = plan.Error ?? (limited ? $"可建 {plan.Lots.Count} 栋" : _layoutTitle.text);
        }

        private void BuildNeighborhoodPanel()
        {
            BuildNeighborhoodSettings();
            var overlay = CozyHudWidgets.CreateStretched(_root, "地块预览");
            overlay.SetAsFirstSibling();
            _siteOverlay = overlay.gameObject.AddComponent<NeighborhoodOverlay>();
            _siteOverlay.raycastTarget = false;
            _siteOverlay.enabled = false;
            _modeButton = J.ActionButton(_planPaper, _iconSet, "单项施工", Act(() =>
            {
                _smart = !_smart;
                ResetPreview();
            }), 174, 15, 100, 34);
            _siteButton = J.ActionButton(_planPaper, _iconSet, "换地块", Act(() =>
            {
                _showBill = false;
                _siteVariant = (_siteVariant + 1) % 5;
                ResetPreview();
            }), 219, 58, 100, 34);
            var box = J.Box(_planPaper, "街区总图", "flat", 22, 153, 406, 170);
            box.color = J.Sand;
            _smartBill = box.gameObject;
            _layoutTitle = J.Text(box.transform, _iconSet, "", 14, 6, 380, 29, 15, J.Ink, TextAnchor.MiddleLeft);
            var map = J.Box(box.transform, "街区缩略图", "flat", 20, 34, 171, 171);
            map.color = CozyUiTheme.FromHex("#D2E6C8");
            _layoutMap = map.rectTransform;
            _layoutMap.localScale = Vector3.one * .75f;
            for (int i = 0; i < 4; i++)
            {
                J.Box(box.transform, "图例", "flat", 167, 39 + 32*i, 11, 13).color = UseColors[i];
                J.Text(box.transform, _iconSet, UseLabels[i], 184, 30 + 32*i, 45, 30, 14, J.Ink, TextAnchor.MiddleLeft);
                _uses[i] = J.Text(box.transform, _iconSet, "", 225, 29 + 32*i, 170, 32, 13, J.Muted, TextAnchor.MiddleLeft, false);
                _uses[i].horizontalOverflow = HorizontalWrapMode.Wrap;
                _uses[i].resizeTextForBestFit = true;
                _uses[i].resizeTextMinSize = 10;
                _uses[i].resizeTextMaxSize = 13;
            }
        }

        private void DrawNeighborhood(Plan plan)
        {
            _drawnPlan = plan;
            int used = 0;
            int radius = 7;
            foreach (var lot in plan.Lots)
            {
                var delta = lot.Origin - plan.Center;
                var end = delta + GridMath.GetRotatedSize(lot.Definition.primaryFootprint, lot.Rotation) - Vector2Int.one;
                radius = Mathf.Max(radius, Mathf.Abs(delta.x), Mathf.Abs(delta.y), Mathf.Abs(end.x), Mathf.Abs(end.y));
            }
            radius += 2;
            float unit = 166f / (2 * radius + 1);
            void Mark(Vector2 origin, Vector2 size, Color color, float inset = 0f)
            {
                var delta = origin - (Vector2)plan.Center;
                if (Mathf.Abs(delta.x) > radius || Mathf.Abs(delta.y) > radius) return;
                if (used == _mapMarks.Count)
                {
                    var rect = CozyHudWidgets.CreateRect(_layoutMap, "图块", TopLeft, TopLeft, Vector2.zero, Vector2.zero);
                    rect.gameObject.layer = _layoutMap.gameObject.layer;
                    var img = rect.gameObject.AddComponent<Image>();
                    img.raycastTarget = false;
                    _mapMarks.Add(img);
                }
                var mark = _mapMarks[used++];
                mark.enabled = true;
                mark.color = color;
                mark.rectTransform.anchoredPosition = new Vector2(85.5f + (delta.x - .5f) * unit + inset,
                    -85.5f + (delta.y + size.y - .5f)*unit - inset);
                mark.rectTransform.sizeDelta = size * unit - Vector2.one * (2 * inset);
            }
            var names = new Dictionary<string, int>[4];
            for (int i = 0; i < names.Length; i++) names[i] = new Dictionary<string, int>();
            foreach (var road in plan.Roads) Mark(road, Vector2.one, Color.white);
            foreach (var link in plan.Connections) Mark(link, Vector2.one, J.Mint);
            foreach (var item in plan.Garden)
                Mark((Vector2)item.sub / GridConstants.SubCellsPerPrimary,
                    (Vector2)item.def.subFootprint / GridConstants.SubCellsPerPrimary, J.Mint);
            foreach (var lot in plan.Lots)
            {
                int kind = (int)lot.Use;
                var size = GridMath.GetRotatedSize(lot.Definition.primaryFootprint, lot.Rotation);
                Mark(lot.Origin, size, UseColors[kind], 1);
                string name = lot.Definition.displayName;
                names[kind].TryGetValue(name, out int n);
                names[kind][name] = n + 1;
            }
            for (int i = used; i < _mapMarks.Count; i++) _mapMarks[i].enabled = false;
            for (int i = 0; i < 4; i++)
            {
                var parts = new List<string>();
                foreach (var pair in names[i]) parts.Add(pair.Key + (pair.Value > 1 ? "×" + pair.Value : ""));
                _uses[i].text = parts.Count == 0 ? "本次无需新增" : string.Join("、", parts);
            }
            _layoutTitle.text = plan.Error ?? $"建筑 {plan.Lots.Count} 栋   道路 {plan.Roads.Count} 格   接路 {plan.Connections.Count} 处   景观 {plan.Garden.Count} 处";
        }

        private Vector2Int ViewCell()
        {
            var grid = _town.GridBuilding.Grid;
            var camera = _town.CameraController;
            if (camera == null) return Vector2Int.FloorToInt(grid.UnlockedPrimaryRect.center);
            return grid.WorldToPrimaryCell(camera.PivotPosition);
        }

        private bool InPlanningView(Vector2Int cell)
        {
            if (!_worldCamera) return true;
            var point = _town.GridBuilding.Grid.GetPrimaryFootprintWorldCenter(cell, Vector2Int.one);
            var p = _worldCamera.WorldToViewportPoint(point);
            float panel = _planPaper.rect.width * _planPaper.localScale.x / Mathf.Max(1, _root.rect.width);
            return p.z > 0 && p.x >= .08f && p.x <= Mathf.Max(.52f, .97f - panel) && p.y >= .21f && p.y <= .86f;
        }

        private void TrackPlanningView(float delta)
        {
            if (!_smart || _planTier == 0 || !IsOpen(Panel.Milestones))
            {
                _siteOverlay.enabled = false;
                return;
            }
            if (_pendingPlan != null || _neighborhood == null) return;
            var aim = ViewCell();
            bool reframe = !_planCompleted && _worldCamera && (_neighborhood.Error != null || !InPlanningView(_neighborhood.Center))
                && (_worldCamera.transform.position - _previewCameraPosition).sqrMagnitude > .1f;
            if (aim != _lastAim || reframe && (_worldCamera.transform.position - _lastCameraPosition).sqrMagnitude > .04f)
            {
                _lastAim = aim;
                if (_worldCamera) _lastCameraPosition = _worldCamera.transform.position;
                _panDelay = .22f;
            }
            if (!reframe && (_planAim == aim || _planCompleted && (_planAim - aim).sqrMagnitude < 16)) return;
            _planConfirm.interactable = false;
            _siteOverlay.enabled = false;
            _panDelay -= delta;
            if (_panDelay > 0) return;
            _siteVariant = 0;
            ResetPreview();
            RefreshNeighborhood();
        }

        private void RefreshNeighborhood()
        {
            var grid = _town.GridBuilding;
            _planName.text = grid.GetZoneDisplayName(_planTier);
            var revision = (grid.RoadRevision, grid.BuildingCount, grid.DecorCount, grid.GroundPaintController.PaintRevision);
            if (_pendingPlan != null) _neighborhood = _pendingPlan;
            else if (!_planCompleted && (_neighborhood == null || !_planRevision.Equals(revision) ||
                (_neighborhood.Cost.Length > 0) != (grid.EnforceEconomyCosts && !_town.Economy.FreeBuildMode) && _neighborhood.Error == null))
            {
                _planAim = _lastAim = ViewCell();
                if (_worldCamera) _lastCameraPosition = _previewCameraPosition = _worldCamera.transform.position;
                _neighborhood = TownUrbanPlanner.PreviewNeighborhood(grid, _planTier, _siteVariant, _planAim, InPlanningView, _preferences);
                _planRevision = revision;
            }
            var plan = _neighborhood;
            if (plan != _drawnPlan) DrawNeighborhood(plan);
            bool waiting = _pendingPlan != null;
            bool moving = !waiting && _planAim != ViewCell();
            bool details = _showBill || waiting || _planCompleted;
            RefreshSettings(plan, details, moving);
            _siteOverlay.Show(_planCompleted || moving ? null : plan, _worldCamera, grid.Grid, UseColors);
            bool missing = ShowPlanCosts(_planCompleted ? null : plan.Cost, "整区造价  ·  现有 / 需要");
            if (_planCompleted || plan.Cost.Length == 0)
            {
                _planCost.text = _planCompleted ? "整区已开工" : plan.Error != null ? "没有可施工的地块" : "自由建造";
                _planHint.text = "";
            }
            var label = _planConfirm.GetComponentInChildren<Text>(true);
            _planConfirm.interactable = !_planCompleted && !moving && plan.Error == null;
            label.color = _planConfirm.interactable ? Color.white : J.Muted;
            label.text = waiting ? "取消自动开工" : _planCompleted ? "已开工" : missing ? "备齐后自动开工" : "一键建造";
            if (_planCompleted) return;
            if (!details)
            {
                _planResult.color = missing ? J.Coral : J.Mint;
                _planResult.text = plan.Error != null ? "无可用地块" : moving ? "选址中" :
                    plan.Cost.Length == 0 ? "自由建造" :
                    missing ? _shortfall : FormatResources(plan.Cost, "   ");
                return;
            }
            _planResult.color = missing ? J.Coral : J.Mint;
            _planResult.text = moving ? "选址中" : waiting ? "等料中" : "";
        }

        private void ConfirmNeighborhood()
        {
            if (_pendingPlan != null)
            {
                _pendingPlan = null;
                ResetPreview();
                _town.Feedback(true, "已取消等料");
                return;
            }
            if (_neighborhood == null || _planCompleted || _neighborhood.Error != null) return;
            if (ViewCell() != _planAim || !InPlanningView(_neighborhood.Center)) { ResetPreview(); return; }
            foreach (var item in _neighborhood.Cost)
                if (_town.Economy.GetAmount(item.resource) < item.amount)
                {
                    _pendingPlan = _neighborhood;
                    _town.Feedback(true, "已安排自动开工");
                    return;
                }
            StartNeighborhood(_neighborhood);
        }

        private void TickNeighborhood(float delta)
        {
            _supplyCheck -= delta;
            if (_supplyCheck > 0 || _town.SimSpeed <= 0 || Time.timeScale <= 0) return;
            _supplyCheck = 1;
            foreach (var item in _pendingPlan.Cost)
                if (_town.Economy.GetAmount(item.resource) < item.amount) return;
            var plan = _pendingPlan;
            _pendingPlan = null;
            StartNeighborhood(plan);
        }

        private void StartNeighborhood(Plan plan)
        {
            bool ok = TownUrbanPlanner.BuildNeighborhood(_town.GridBuilding, plan, out string message);
            _town.Feedback(ok, message);
            if (!ok) { ResetPreview(); return; }
            _planCompleted = true;
            _siteOverlay.enabled = false;
            _planAim = _lastAim = ViewCell();
            _neighborhood = plan;
            _planResult.color = J.Mint;
            _planResult.text = message;
        }
    }
}
