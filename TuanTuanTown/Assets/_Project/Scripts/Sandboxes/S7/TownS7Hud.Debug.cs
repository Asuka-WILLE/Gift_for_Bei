using System.Collections.Generic;
using TuanTuanTown.UIAudioPolish;
using UnityEngine;

namespace TuanTuanTown.Sandbox.S7
{
    public sealed partial class TownS7Hud
    {
        private const float DebugOverlayWidth = 240f;
        private DevDebugOverlay _debug;

        /// <summary>
        /// Rounded root container of the developer overlay. Hidden by default; the controller / review bridge
        /// can locate it through this property (the GameObject is named <c>DevDebugOverlay</c>).
        /// </summary>
        public RectTransform DebugOverlayRect => _debug != null ? _debug.Root : null;

        /// <summary>
        /// Shows / hides the developer overlay (free build, quick save / load, FPS, 5x speed and - only in
        /// Test_S7 - the isolated probe entry). The player HUD never exposes a probe.
        /// </summary>
        public void ToggleDebugOverlay()
        {
            if (_debug == null || _debug.Root == null) return;
            bool open = !_debug.IsVisible;
            if (open)
            {
                CloseSystemMenu();
                _debug.Root.SetAsLastSibling();
            }

            _debug.SetVisible(open);
            Refresh();
        }

        private void BuildDebugOverlay()
        {
            RectTransform rect = CozyHudWidgets.CreateRect(_root, "DevDebugOverlay", BottomLeft, BottomLeft,
                new Vector2(16f, BottomMargin), new Vector2(DebugOverlayWidth, 160f));
            _debug = rect.gameObject.AddComponent<DevDebugOverlay>();

            var entries = new List<DevDebugEntry>
            {
                new DevDebugEntry
                {
                    Label = "免费建造",
                    DynamicLabel = () => _town.Economy.FreeBuildMode ? "免费建造：开" : "免费建造：关",
                    Invoke = _town.ToggleFreeBuild,
                    IsActive = () => _town.Economy.FreeBuildMode
                },
                new DevDebugEntry
                {
                    Label = "5x 速度",
                    Invoke = () => _town.SetSimSpeed(5f),
                    IsActive = () => _town.SimSpeed == 5f
                },
                new DevDebugEntry { Label = "快速存档", Invoke = () => _town.QuickSave() },
                new DevDebugEntry { Label = "快速读档", Invoke = () => _town.QuickLoad() }
            };

            // The isolated probe only exists in Test_S7: the playable Town_S7 HUD never shows it.
            if (_town is S7IsolatedSandboxController sandbox)
            {
                entries.Add(new DevDebugEntry
                {
                    Label = "隔离探针",
                    Invoke = () => SetPanelOpen(Panel.Sandbox, true),
                    IsActive = () => IsOpen(Panel.Sandbox)
                });
            }

            _debug.Build(DebugOverlayWidth, entries, () => $"FPS {_debug.Fps:0}  ·  {_town.SimSpeed:0}x  ·  {_town.GridBuilding.CurrentMode}", _iconSet);
            _blockers.Add(_debug.Root);
            _debug.SetVisible(false);
        }

        public void AppendDebugOverlayEntries(IReadOnlyList<DevDebugEntry> extraEntries)
        {
            if (_debug == null || _debug.Root == null || extraEntries == null || extraEntries.Count == 0) return;

            var entries = new List<DevDebugEntry>
            {
                new DevDebugEntry
                {
                    Label = "免费建造",
                    DynamicLabel = () => _town.Economy.FreeBuildMode ? "免费建造：开" : "免费建造：关",
                    Invoke = _town.ToggleFreeBuild,
                    IsActive = () => _town.Economy.FreeBuildMode
                },
                new DevDebugEntry
                {
                    Label = "5x 速度",
                    Invoke = () => _town.SetSimSpeed(5f),
                    IsActive = () => _town.SimSpeed == 5f
                },
                new DevDebugEntry { Label = "快速存档", Invoke = () => _town.QuickSave() },
                new DevDebugEntry { Label = "快速读档", Invoke = () => _town.QuickLoad() }
            };

            if (_town is S7IsolatedSandboxController sandbox)
            {
                entries.Add(new DevDebugEntry
                {
                    Label = "隔离探针",
                    Invoke = () => SetPanelOpen(Panel.Sandbox, true),
                    IsActive = () => IsOpen(Panel.Sandbox)
                });
            }

            for (int i = 0; i < extraEntries.Count; i++)
            {
                if (extraEntries[i] != null) entries.Add(extraEntries[i]);
            }

            for (int i = _debug.Root.childCount - 1; i >= 0; i--)
            {
                DestroyImmediate(_debug.Root.GetChild(i).gameObject);
            }

            bool wasVisible = _debug.IsVisible;
            _debug.Build(276f, entries, () => $"FPS {_debug.Fps:0}  ·  {_town.SimSpeed:0}x  ·  {_town.GridBuilding.CurrentMode}", _iconSet);
            _debug.SetVisible(wasVisible);
        }
    }
}
