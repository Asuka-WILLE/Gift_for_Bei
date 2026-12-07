using System.Collections.Generic;
using TuanTuanTown.Camera;
using TuanTuanTown.Core;
using TuanTuanTown.GrabPhysics;
using TuanTuanTown.TuanziVisual;
using UnityEngine;

namespace TuanTuanTown.Sandbox.S2
{
    /// <summary>
    /// Interactive sandbox controller for Test_S2_GrabPhysics.unity.
    /// Monitors M0_Core grab/land/zone events via EventBus, renders live Q-bounce telemetry,
    /// and offers one-click demo throws & reset controls for rapid feel inspection.
    /// </summary>
    public class S2SandboxController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private GodHandGrabber godHand = null;
        [SerializeField] private TownCameraController cameraController = null;
        [SerializeField] private List<TuanziGrabbable> sandboxTuanzis = new List<TuanziGrabbable>();
        [SerializeField] private List<GrabDropZoneTrigger> dropZones = new List<GrabDropZoneTrigger>();

        private readonly List<Vector3> _initialPositions = new List<Vector3>();
        private readonly List<float> _initialYaws = new List<float>();
        private readonly List<string> _eventLog = new List<string>(8);
        private bool _showHud = true;

        public IReadOnlyList<TuanziGrabbable> SandboxTuanzis => sandboxTuanzis;
        public IReadOnlyList<GrabDropZoneTrigger> DropZones => dropZones;

        private void Awake()
        {
            if (godHand == null) godHand = FindObjectOfType<GodHandGrabber>();
            if (cameraController == null) cameraController = FindObjectOfType<TownCameraController>();

            _initialPositions.Clear();
            _initialYaws.Clear();
            for (int i = 0; i < sandboxTuanzis.Count; i++)
            {
                if (sandboxTuanzis[i] != null)
                {
                    _initialPositions.Add(sandboxTuanzis[i].transform.position);
                    _initialYaws.Add(sandboxTuanzis[i].transform.eulerAngles.y);
                }
                else
                {
                    _initialPositions.Add(Vector3.zero);
                    _initialYaws.Add(180f);
                }
            }
        }

        private void OnEnable()
        {
            EventBus.Subscribe<TuanziGrabbedEvent>(OnTuanziGrabbed);
            EventBus.Subscribe<TuanziReleasedEvent>(OnTuanziReleased);
            EventBus.Subscribe<TuanziLandedEvent>(OnTuanziLanded);
            EventBus.Subscribe<TuanziDroppedInZoneEvent>(OnTuanziDroppedInZone);
            EventBus.Subscribe<TuanziRecoveredEvent>(OnTuanziRecovered);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<TuanziGrabbedEvent>(OnTuanziGrabbed);
            EventBus.Unsubscribe<TuanziReleasedEvent>(OnTuanziReleased);
            EventBus.Unsubscribe<TuanziLandedEvent>(OnTuanziLanded);
            EventBus.Unsubscribe<TuanziDroppedInZoneEvent>(OnTuanziDroppedInZone);
            EventBus.Unsubscribe<TuanziRecoveredEvent>(OnTuanziRecovered);
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.F1)) _showHud = !_showHud;
            if (Input.GetKeyDown(KeyCode.Space)) ResetAllTuanzis();
        }

        public void ResetAllTuanzis()
        {
            for (int i = 0; i < sandboxTuanzis.Count; i++)
            {
                if (sandboxTuanzis[i] != null && i < _initialPositions.Count)
                {
                    sandboxTuanzis[i].ResetToSpot(_initialPositions[i], _initialYaws[i]);
                }
            }

            for (int i = 0; i < dropZones.Count; i++)
            {
                if (dropZones[i] != null) dropZones[i].ResetStats();
            }

            PushLog("已复位全部 6 只团子与 3 个测试光圈");
        }

        public void DemoTossIntoZone(int tuanziIndex, int zoneIndex)
        {
            if (tuanziIndex < 0 || tuanziIndex >= sandboxTuanzis.Count) return;
            if (zoneIndex < 0 || zoneIndex >= dropZones.Count) return;

            var t = sandboxTuanzis[tuanziIndex];
            var z = dropZones[zoneIndex];
            if (t == null || z == null) return;

            Vector3 start = t.transform.position;
            Vector3 liftAnchor = new Vector3(start.x, 1.55f, start.z);
            t.BeginGrab(liftAnchor);
            t.transform.position = new Vector3(start.x, 0.85f, start.z);

            // Solve exact ballistic launch velocity to arc smoothly into the zone center in 0.72s
            float flightTime = 0.72f;
            float g = 25f;
            Vector3 delta = z.CenterPosition - t.transform.position;
            float vx = delta.x / flightTime;
            float vz = delta.z / flightTime;
            float vy = (0f - t.transform.position.y + 0.5f * g * flightTime * flightTime) / flightTime;

            t.ReleaseAndThrow(new Vector3(vx, vy, vz));
        }

        public void DemoPowerFlingWallBounce()
        {
            if (sandboxTuanzis.Count == 0 || sandboxTuanzis[0] == null) return;
            var t = sandboxTuanzis[0];
            Vector3 p = t.transform.position;
            t.BeginGrab(new Vector3(p.x, 1.55f, p.z));
            t.transform.position = new Vector3(p.x, 0.9f, p.z);
            t.ReleaseAndThrow(new Vector3(14.5f, 8.2f, 11.5f));
        }

        private void OnTuanziGrabbed(TuanziGrabbedEvent evt)
        {
            PushLog($"拎起: {GetDisplayName(evt.TuanziObject)} (⊙口⊙)");
        }

        private void OnTuanziReleased(TuanziReleasedEvent evt)
        {
            PushLog($"抛飞: {GetDisplayName(evt.TuanziObject)} ({evt.LaunchVelocity.magnitude:F1} m/s)");
        }

        private void OnTuanziLanded(TuanziLandedEvent evt)
        {
            PushLog($"啪叽落地: {GetDisplayName(evt.TuanziObject)} (@_@) 冲击={evt.ImpactSpeed:F1}");
        }

        private void OnTuanziDroppedInZone(TuanziDroppedInZoneEvent evt)
        {
            PushLog($"★ 光圈吸附回调: {GetDisplayName(evt.TuanziObject)} → 【{evt.Zone?.DisplayName}】");
        }

        private void OnTuanziRecovered(TuanziRecoveredEvent evt)
        {
            PushLog($"弹起恢复: {GetDisplayName(evt.TuanziObject)} (^▽^)");
        }

        private static string GetDisplayName(GameObject go)
        {
            if (go == null) return "?";
            var facade = go.GetComponent<TuanziVisualFacade>();
            return facade != null ? facade.DisplayName : go.name;
        }

        private void PushLog(string message)
        {
            _eventLog.Insert(0, message);
            while (_eventLog.Count > 6)
            {
                _eventLog.RemoveAt(_eventLog.Count - 1);
            }
        }

        private void OnGUI()
        {
            if (!_showHud) return;

            GUILayout.BeginArea(new Rect(14f, 14f, 355f, 500f), GUI.skin.box);
            GUILayout.Label("<b>S2 “无情大手”物理抓扔沙盒 (Test_S2_GrabPhysics)</b>");
            GUILayout.Space(4f);

            if (godHand != null)
            {
                if (godHand.IsGrabbing && godHand.GrabbedTarget != null)
                {
                    var gt = godHand.GrabbedTarget;
                    string hoverName = godHand.HoveredZone != null ? godHand.HoveredZone.DisplayName : "空地";
                    GUILayout.Label($"当前抓取: <color=#FFE066><b>{GetDisplayName(gt.gameObject)}</b></color> | 瞄准: <b>{hoverName}</b>");
                    GUILayout.Label($"甩动初速: {godHand.CurrentCalculatedThrowVelocity.magnitude:F1} m/s | Stretch: {gt.CurrentStretch:F0}");
                }
                else
                {
                    GUILayout.Label("当前状态: <b>左键按住/拖拽任意团子即可拎起甩飞！</b>");
                }
            }

            GUILayout.Space(6f);
            GUILayout.Label("<b>目标吸附光圈回调计数:</b>");
            for (int i = 0; i < dropZones.Count; i++)
            {
                var z = dropZones[i];
                if (z == null) continue;
                string last = string.IsNullOrEmpty(z.LastAcceptedTuanziName) ? "-" : z.LastAcceptedTuanziName;
                GUILayout.Label($"• {z.DisplayName}: <b>{z.AcceptedCount}</b> 次 (最近: {last})");
            }

            GUILayout.Space(6f);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("演示抛进【面包房】", GUILayout.Height(26f))) DemoTossIntoZone(0, 0);
            if (GUILayout.Button("演示抛进【伐木营地】", GUILayout.Height(26f))) DemoTossIntoZone(1, 1);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("大力甩飞测边界弹回", GUILayout.Height(26f))) DemoPowerFlingWallBounce();
            if (GUILayout.Button("全部复位 (Space)", GUILayout.Height(26f))) ResetAllTuanzis();
            GUILayout.EndHorizontal();

            GUILayout.Space(6f);
            GUILayout.Label("<b>实时事件回调日志 (M0_Core.EventBus):</b>");
            for (int i = 0; i < _eventLog.Count; i++)
            {
                GUILayout.Label($"<size=11>{_eventLog[i]}</size>");
            }

            GUILayout.FlexibleSpace();
            GUILayout.Label("<size=11>操作: 左键按住/拖=拎起甩飞 | 双击团子=跟拍 | 右键=平移 | 中键=调俯仰/旋转 | 滚轮=缩放 | Space=复位 | F1=隐藏HUD</size>");
            GUILayout.EndArea();
        }
    }
}
