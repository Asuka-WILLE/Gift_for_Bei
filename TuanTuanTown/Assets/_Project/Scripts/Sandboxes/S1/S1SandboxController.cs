using System.Collections.Generic;
using TuanTuanTown.Camera;
using TuanTuanTown.Core;
using TuanTuanTown.TuanziVisual;
using UnityEngine;

namespace TuanTuanTown.Sandbox.S1
{
    /// <summary>
    /// S1 Sandbox Controller for Test_S1_VisualAndCamera.unity.
    /// Hosts 5 showcase Tuanzis (distinct expressions + candy tints + animations),
    /// supports toggling 100-Tuanzi stress test (>= 60 FPS check), and provides an
    /// interactive live inspection HUD for M1_Camera and M2_TuanziVisual review.
    /// </summary>
    public class S1SandboxController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private TuanziVisualFacade tuanziPrefab = null;
        [SerializeField] private TownCameraController cameraController = null;
        [SerializeField] private Transform showcaseRoot = null;
        [SerializeField] private Transform stressRoot = null;

        [Header("Showcase (5 Tuanzis)")]
        [SerializeField] private List<TuanziVisualFacade> showcaseTuanzis = new List<TuanziVisualFacade>();

        [Header("100-Tuanzi Stress Test")]
        [SerializeField] private int totalStressTargetCount = 100;
        [SerializeField] private float stressGridSpacing = 1.65f;

        private readonly List<TuanziVisualFacade> _stressTuanzis = new List<TuanziVisualFacade>();
        private bool _stressModeActive;
        private bool _showHud = true;

        // Rolling FPS telemetry
        private int _frameCountWindow;
        private float _timeWindow;
        private float _currentFps;
        private float _minFpsSinceModeChange = float.MaxValue;
        private float _modeChangeTime;

        // Interactive hero sliders
        private float _heroSquash;
        private float _heroStretch;
        private float _heroCheekPuff;

        public Transform ShowcaseRoot => showcaseRoot;
        public bool IsStressModeActive => _stressModeActive;
        public int ActiveTuanziCount => showcaseTuanzis.Count + _stressTuanzis.Count;
        public float CurrentFps => _currentFps;
        public float MinFps => _minFpsSinceModeChange < 10000f ? _minFpsSinceModeChange : _currentFps;

        private void Awake()
        {
            if (cameraController == null)
            {
                cameraController = FindObjectOfType<TownCameraController>();
            }
            _modeChangeTime = Time.unscaledTime;
        }

        private void Start()
        {
            // Ensure all pre-placed showcase Tuanzis have their MaterialPropertyBlock applied on play
            for (int i = 0; i < showcaseTuanzis.Count; i++)
            {
                if (showcaseTuanzis[i] != null && showcaseTuanzis[i].ExpressionController != null)
                {
                    showcaseTuanzis[i].ExpressionController.ApplyAll();
                }
            }
        }

        private void Update()
        {
            UpdateFpsTelemetry();
            HandleHotkeys();
        }

        private void UpdateFpsTelemetry()
        {
            _frameCountWindow++;
            _timeWindow += Time.unscaledDeltaTime;

            if (_timeWindow >= 0.4f)
            {
                _currentFps = _frameCountWindow / _timeWindow;
                // Ignore the very first 0.6s after spawning while JIT/alloc settles
                if (Time.unscaledTime - _modeChangeTime > 0.6f)
                {
                    _minFpsSinceModeChange = Mathf.Min(_minFpsSinceModeChange, _currentFps);
                }
                _frameCountWindow = 0;
                _timeWindow = 0f;
            }
        }

        private void HandleHotkeys()
        {
            if (Input.GetKeyDown(KeyCode.F1)) _showHud = !_showHud;
            if (Input.GetKeyDown(KeyCode.F2)) SetStressMode(!_stressModeActive);

            // Number keys 1..8 switch the center Milky-White Hero Tuanzi's expression live
            for (int i = 0; i < 8; i++)
            {
                if (Input.GetKeyDown(KeyCode.Alpha1 + i))
                {
                    SetHeroExpression((TuanziExpressionController.TuanziExpression)i);
                }
            }
        }

        public TuanziVisualFacade GetHeroTuanzi()
        {
            return showcaseTuanzis.Count > 0 ? showcaseTuanzis[0] : null;
        }

        public void SetHeroExpression(TuanziExpressionController.TuanziExpression expr)
        {
            var hero = GetHeroTuanzi();
            if (hero == null || hero.ExpressionController == null) return;
            hero.ExpressionController.SetExpression(expr);
            _heroCheekPuff = hero.ExpressionController.CheekPuff;
        }

        public void SetHeroAnimation(TuanziVisualFacade.TuanziAnimState anim)
        {
            var hero = GetHeroTuanzi();
            if (hero == null) return;
            hero.PlayAnimation(anim, 0f);
        }

        public void SetStressMode(bool enabled)
        {
            if (_stressModeActive == enabled) return;
            _stressModeActive = enabled;
            _minFpsSinceModeChange = float.MaxValue;
            _modeChangeTime = Time.unscaledTime;

            if (_stressModeActive)
            {
                SpawnStressTuanzis();
            }
            else
            {
                ClearStressTuanzis();
            }
        }

        private void SpawnStressTuanzis()
        {
            ClearStressTuanzis();
            if (tuanziPrefab == null)
            {
                Debug.LogWarning("[S1Sandbox] tuanziPrefab is not assigned; cannot spawn 100-Tuanzi stress test.");
                return;
            }

            if (stressRoot == null)
            {
                var go = new GameObject("StressTest_Tuanzis");
                go.transform.SetParent(transform, false);
                stressRoot = go.transform;
            }

            int extraNeeded = Mathf.Max(0, totalStressTargetCount - showcaseTuanzis.Count);
            int cols = 10;
            int placed = 0;

            var anims = new[]
            {
                TuanziVisualFacade.TuanziAnimState.Idle,
                TuanziVisualFacade.TuanziAnimState.Run,
                TuanziVisualFacade.TuanziAnimState.Work,
                TuanziVisualFacade.TuanziAnimState.Slack_Sleep
            };

            for (int r = 0; placed < extraNeeded; r++)
            {
                for (int c = 0; c < cols && placed < extraNeeded; c++)
                {
                    float x = (c - (cols - 1) * 0.5f) * stressGridSpacing;
                    float z = (r - 4.5f) * stressGridSpacing;

                    // Leave the center showcase podium clear (z in [-1.4, 1.4], x in [-4.5, 4.5])
                    if (Mathf.Abs(z) < 1.8f && Mathf.Abs(x) < 4.8f)
                        continue;

                    // Small organic jitter so crowd looks lively
                    float jx = Mathf.Sin(placed * 1.73f) * 0.18f;
                    float jz = Mathf.Cos(placed * 2.11f) * 0.18f;
                    var heroRef = GetHeroTuanzi();
                    float baseYaw = heroRef != null ? heroRef.transform.eulerAngles.y : 180f;
                    float yaw = baseYaw + Mathf.Sin(placed * 0.91f) * 28f;

                    var inst = Instantiate(
                        tuanziPrefab,
                        new Vector3(x + jx, 0f, z + jz),
                        Quaternion.Euler(0f, yaw, 0f),
                        stressRoot);

                    var expr = (TuanziExpressionController.TuanziExpression)(placed % 8);
                    var tint = (TuanziExpressionController.CandyTintPreset)(placed % 6);
                    var anim = anims[placed % anims.Length];
                    float phase = (placed * 0.137f) % 1f;

                    inst.ConfigureAppearance($"Crowd_{placed + 1:00}", expr, tint, anim, phase);
                    _stressTuanzis.Add(inst);
                    placed++;
                }
            }
        }

        private void ClearStressTuanzis()
        {
            for (int i = 0; i < _stressTuanzis.Count; i++)
            {
                if (_stressTuanzis[i] != null)
                {
                    Destroy(_stressTuanzis[i].gameObject);
                }
            }
            _stressTuanzis.Clear();
        }

        private void OnGUI()
        {
            if (!_showHud) return;

            GUI.color = Color.white;
            const float panelW = 330f;
            GUILayout.BeginArea(new Rect(14f, 14f, panelW, 520f), GUI.skin.box);
            GUILayout.Label("<b>S1 工程与镜头沙盒 (Test_S1_VisualAndCamera)</b>");
            GUILayout.Space(4f);

            // Live FPS & Camera Telemetry
            string fpsColor = _currentFps >= 60f ? "#7CFF8A" : "#FFD166";
            GUILayout.Label($"团子总数: <b>{ActiveTuanziCount}</b>  |  FPS: <color={fpsColor}><b>{_currentFps:F1}</b></color> (Min: {MinFps:F1})");

            if (cameraController != null)
            {
                string mode = cameraController.IsFollowing
                    ? $"特写跟拍 ({cameraController.CurrentFollowTarget?.DisplayName})"
                    : "斜35°沙盘视角";
                GUILayout.Label($"镜头模式: <b>{mode}</b>");
                GUILayout.Label($"Dist: {cameraController.CurrentDistance:F1}m | Pitch: {cameraController.CurrentPitch:F1}° | FOV: {cameraController.CurrentFov:F1}°");
            }

            GUILayout.Space(6f);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(_stressModeActive ? "切换: 5 只展示模式" : "开启: 100 只团子压测 (F2)", GUILayout.Height(28f)))
            {
                SetStressMode(!_stressModeActive);
            }
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("跟拍奶白团子"))
            {
                var hero = GetHeroTuanzi();
                if (hero != null) EventBus.Publish(new CameraFollowRequestedEvent(hero));
            }
            if (GUILayout.Button("复位默认35°视角 (R)"))
            {
                if (cameraController != null) cameraController.ResetToHomeView();
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(6f);
            GUILayout.Label("<b>居中奶白团子 8 表情测试 (按键 1~8):</b>");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("1 默认")) SetHeroExpression(TuanziExpressionController.TuanziExpression.Default);
            if (GUILayout.Button("2 开心")) SetHeroExpression(TuanziExpressionController.TuanziExpression.Happy);
            if (GUILayout.Button("3 惊恐")) SetHeroExpression(TuanziExpressionController.TuanziExpression.GrabbedPanic);
            if (GUILayout.Button("4 晕眩")) SetHeroExpression(TuanziExpressionController.TuanziExpression.Dizzy);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("5 含泪")) SetHeroExpression(TuanziExpressionController.TuanziExpression.Cry);
            if (GUILayout.Button("6 干活")) SetHeroExpression(TuanziExpressionController.TuanziExpression.Work);
            if (GUILayout.Button("7 摸鱼")) SetHeroExpression(TuanziExpressionController.TuanziExpression.SlackSleep);
            if (GUILayout.Button("8 鼓腮")) SetHeroExpression(TuanziExpressionController.TuanziExpression.Pout);
            GUILayout.EndHorizontal();

            GUILayout.Space(4f);
            GUILayout.Label("<b>居中团子 6 动画测试:</b>");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Idle")) SetHeroAnimation(TuanziVisualFacade.TuanziAnimState.Idle);
            if (GUILayout.Button("Run")) SetHeroAnimation(TuanziVisualFacade.TuanziAnimState.Run);
            if (GUILayout.Button("Struggle")) SetHeroAnimation(TuanziVisualFacade.TuanziAnimState.Grabbed_Struggle);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Work")) SetHeroAnimation(TuanziVisualFacade.TuanziAnimState.Work);
            if (GUILayout.Button("Sleep")) SetHeroAnimation(TuanziVisualFacade.TuanziAnimState.Slack_Sleep);
            if (GUILayout.Button("GetUp")) SetHeroAnimation(TuanziVisualFacade.TuanziAnimState.GetUp);
            GUILayout.EndHorizontal();

            GUILayout.Space(4f);
            GUILayout.Label("<b>Q弹形态键联动 (Body + Face):</b>");
            var heroTuanzi = GetHeroTuanzi();
            if (heroTuanzi != null && heroTuanzi.ExpressionController != null)
            {
                float newSq = LabeledSlider("Squash", _heroSquash, 0f, 100f);
                float newSt = LabeledSlider("Stretch", _heroStretch, 0f, 100f);
                float newPf = LabeledSlider("CheekPuff", _heroCheekPuff, 0f, 100f);
                if (!Mathf.Approximately(newSq, _heroSquash) ||
                    !Mathf.Approximately(newSt, _heroStretch) ||
                    !Mathf.Approximately(newPf, _heroCheekPuff))
                {
                    _heroSquash = newSq;
                    _heroStretch = newSt;
                    _heroCheekPuff = newPf;
                    heroTuanzi.ExpressionController.SetDeform(_heroSquash, _heroStretch, _heroCheekPuff);
                }
            }

            GUILayout.Space(6f);
            GUILayout.Label("<size=11>操作: WASD/右键平移 | 滚轮缩放 | 中键拖拽调俯仰与旋转 | Q/E旋转 | 双击团子跟拍 | Esc退出 | R复位 | F1隐藏HUD</size>");
            GUILayout.EndArea();
        }

        private static float LabeledSlider(string label, float value, float min, float max)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label($"{label}: {value:F0}", GUILayout.Width(92f));
            float res = GUILayout.HorizontalSlider(value, min, max);
            GUILayout.EndHorizontal();
            return res;
        }
    }
}
