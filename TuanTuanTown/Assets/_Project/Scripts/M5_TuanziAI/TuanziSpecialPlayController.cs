using System.Collections.Generic;
using TuanTuanTown.Core;
using TuanTuanTown.TuanziVisual;
using UnityEngine;

namespace TuanTuanTown.TuanziAI
{
    /// <summary>
    /// Ace Feature 1 Depth Controller:
    /// - Mochi Stacking (麻薯叠叠乐): gently drop a Tuanzi near/above another grounded Tuanzi to stack!
    ///   Tracks current & best stack height, gentle sway wobble, funny faces, confetti cheer at >= 3 layers.
    ///   Zero physics explosion, zero clipping, clean unstack when grabbed or clicked away.
    /// - Plaza Volley Bounce (排球弹弹乐): spawns a pastel bouncy beach ball in the plaza; players or
    ///   Tuanzis bounce it for rising combo counts + note/confetti bursts!
    /// - Wind Mid-Air Rescue tracking (大风天半空救援): tracks rescue combos when catching wind-borne Tuanzis!
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TuanziSpecialPlayController : MonoBehaviour
    {
        public sealed class MochiStackTower
        {
            public readonly List<TuanziAIController> Members = new List<TuanziAIController>(6);
            public Vector3 BasePos;
            public float WobblePhase;
            public float ElapsedSeconds;
        }

        private const float MaxTowerDurationSeconds = 24f;
        private const float MaxVolleyIdleSeconds = 75f;
        private TownWorkforceCoordinator _workforce;
        private readonly List<MochiStackTower> _towers = new List<MochiStackTower>(4);
        private bool _eventsBound;

        // Plaza Volley Ball state
        private GameObject _volleyBallGo;
        private Vector3 _ballPos;
        private Vector3 _ballVel;
        private Vector3 _volleyHomePos;
        private Material _ballMat;
        private bool _volleyActive;
        private int _volleyCombo;
        private int _bestVolleyCombo;
        private int _windRescueCombo;
        private int _bestStackHeight = 1;
        private float _volleyDecayTimer;
        private float _volleyIdleTimer;

        public int CurrentMaxStackHeight
        {
            get
            {
                int max = 1;
                for (int i = 0; i < _towers.Count; i++)
                    if (_towers[i].Members.Count > max) max = _towers[i].Members.Count;
                return max;
            }
        }
        public int BestStackHeight => _bestStackHeight;
        public int WindRescueCombo => _windRescueCombo;
        public int VolleyCombo => _volleyCombo;
        public int BestVolleyCombo => _bestVolleyCombo;
        public bool IsVolleyBallActive => _volleyActive && _volleyBallGo != null;
        public Vector3 VolleyBallPosition => _ballPos;

        public void Initialize(TownWorkforceCoordinator workforce)
        {
            _workforce = workforce;
            TuanziDepthVfx.EnsureInstance();
            BindEvents();
        }

        private void OnEnable() => BindEvents();
        private void OnDisable() => UnbindEvents();

        private void OnDestroy()
        {
            UnbindEvents();
            ClearAllStacks();
            DestroyVolleyBall();
            if (_ballMat != null)
            {
                if (Application.isPlaying) Destroy(_ballMat);
                else DestroyImmediate(_ballMat);
            }
        }

        private void BindEvents()
        {
            if (_eventsBound) return;
            _eventsBound = true;
            EventBus.Subscribe<TuanziGrabbedEvent>(OnTuanziGrabbed);
            EventBus.Subscribe<TuanziLandedEvent>(OnTuanziLanded);
            EventBus.Subscribe<WorldEventStartedEvent>(OnWorldEventStarted);
            EventBus.Subscribe<WorldEventEndedEvent>(OnWorldEventEnded);
            EventBus.Subscribe<GameWillRestoreEvent>(OnGameWillRestore);
        }

        private void UnbindEvents()
        {
            if (!_eventsBound) return;
            _eventsBound = false;
            EventBus.Unsubscribe<TuanziGrabbedEvent>(OnTuanziGrabbed);
            EventBus.Unsubscribe<TuanziLandedEvent>(OnTuanziLanded);
            EventBus.Unsubscribe<WorldEventStartedEvent>(OnWorldEventStarted);
            EventBus.Unsubscribe<WorldEventEndedEvent>(OnWorldEventEnded);
            EventBus.Unsubscribe<GameWillRestoreEvent>(OnGameWillRestore);
        }

        private void OnGameWillRestore(GameWillRestoreEvent _)
        {
            ClearAllStacks();
            DestroyVolleyBall();
            _bestStackHeight = 1;
            _bestVolleyCombo = 0;
            _volleyCombo = 0;
            _windRescueCombo = 0;
        }

        private void OnWorldEventEnded(WorldEventEndedEvent evt)
        {
            if (evt.EventType == WorldEventType.MochiVolleyContest) DestroyVolleyBall();
        }

        private void OnWorldEventStarted(WorldEventStartedEvent evt)
        {
            if (evt.EventType == WorldEventType.MochiVolleyContest)
            {
                Vector3 plaza = Vector3.zero;
                var plazaB = _workforce != null ? _workforce.FindNearestBuilding(Vector3.zero, "B_TownPlaza", null, false) : null;
                if (TownBuildingRegistry.IsAlive(plazaB)) plaza = plazaB.EntranceWorldPosition + new Vector3(0f, 0f, -2.5f);
                SpawnVolleyBall(plaza);
            }
        }

        private void OnTuanziGrabbed(TuanziGrabbedEvent evt)
        {
            if (evt.TuanziObject == null) return;
            var ai = evt.TuanziObject.GetComponent<TuanziAIController>();
            if (ai == null) return;

            // Remove from any mochi stack cleanly
            RemoveFromStacks(ai);

            // Detect Wind Mid-Air Rescue!
            if (ai.IsWindTumbling || ai.WasWindAirborne)
            {
                ai.MarkWindRescued();
                _windRescueCombo++;
                ai.Needs.mood = 100f;
                ai.Needs.stamina = Mathf.Min(100f, ai.Needs.stamina + 35f);
                ai.ShowWorldQuip($"空中救援成功! 连击×{_windRescueCombo}!", BubbleIcon.Sparkle, BubbleTone.Happy);
                ai.VisualFacade?.ExpressionController?.SetExpression(TuanziExpressionController.TuanziExpression.Happy);
                EventBus.Publish(new TownSpecialPlayVfxEvent("Confetti", ai.transform.position, 14));
                EventBus.Publish(new WindMidAirRescueEvent(ai.gameObject, ai.DisplayName, _windRescueCombo, ai.transform.position));
            }
        }

        private void OnTuanziLanded(TuanziLandedEvent evt)
        {
            if (evt.TuanziObject == null) return;
            var ai = evt.TuanziObject.GetComponent<TuanziAIController>();
            if (ai == null || ai.IsTemporaryVisitor) return;

            // Gentle drop near a grounded Tuanzi or tower triggers Mochi Stacking!
            if (evt.ImpactSpeed <= 11f && _workforce != null)
            {
                var workers = _workforce.Workers;
                for (int i = 0; i < workers.Count; i++)
                {
                    var other = workers[i];
                    if (other == null || ReferenceEquals(other, ai) || other.IsTemporaryVisitor) continue;
                    if (other.CurrentState == TuanziAIState.GrabbedInterrupted || other.IsSoakingInOnsen || other.IsInsideBuildingInterior) continue;

                    float dx = ai.transform.position.x - other.transform.position.x;
                    float dz = ai.transform.position.z - other.transform.position.z;
                    if (dx * dx + dz * dz <= 0.92f * 0.92f)
                    {
                        TryStackOnTop(ai, other);
                        break;
                    }
                }
            }
        }

        /// <summary>Public deterministic stacking API (used by gameplay drops and automated audits).</summary>
        public bool TryStackOnTop(TuanziAIController top, TuanziAIController baseTarget)
        {
            if (top == null || baseTarget == null || ReferenceEquals(top, baseTarget)) return false;

            RemoveFromStacks(top);
            var tower = FindTowerContaining(baseTarget);
            if (tower == null)
            {
                tower = new MochiStackTower { BasePos = new Vector3(baseTarget.transform.position.x, 0f, baseTarget.transform.position.z) };
                tower.Members.Add(baseTarget);
                _towers.Add(tower);
            }

            if (tower.Members.Count >= 5 || tower.Members.Contains(top)) return false;
            tower.Members.Add(top);
            PositionTowerMembers(tower);

            int height = tower.Members.Count;
            if (height > _bestStackHeight) _bestStackHeight = height;

            top.ShowWorldQuip(height >= 3 ? $"哇! 叠起{height}层麻薯塔啦!" : "软乎乎叠叠乐~", BubbleIcon.Sparkle, BubbleTone.Happy);
            baseTarget.VisualFacade?.ExpressionController?.SetDeform(38f, 0f);
            top.VisualFacade?.ExpressionController?.SetExpression(TuanziExpressionController.TuanziExpression.Happy);
            if (height >= 3)
            {
                EventBus.Publish(new TownSpecialPlayVfxEvent("Confetti", tower.BasePos + Vector3.up * (height * 0.85f), 16));
            }
            else
            {
                EventBus.Publish(new TownSpecialPlayVfxEvent("Heart", tower.BasePos + Vector3.up * 1.2f, 6));
            }

            EventBus.Publish(new MochiStackUpdatedEvent(height, _bestStackHeight, top.DisplayName, tower.BasePos));
            return true;
        }

        public void ClearAllStacks()
        {
            for (int i = 0; i < _towers.Count; i++)
            {
                var members = _towers[i].Members;
                for (int m = 0; m < members.Count; m++)
                {
                    if (members[m] == null) continue;
                    var p = members[m].transform.position;
                    p.y = 0f;
                    members[m].transform.position = p;
                    members[m].transform.rotation = Quaternion.Euler(0f, members[m].transform.eulerAngles.y, 0f);
                    if (members[m].Agent != null && members[m].Agent.enabled && members[m].Agent.isOnNavMesh)
                    {
                        members[m].Agent.Warp(p);
                        members[m].Agent.isStopped = false;
                    }
                }
            }
            _towers.Clear();
        }

        public void SpawnVolleyBall(Vector3 plazaSpot)
        {
            DestroyVolleyBall();
            if (_ballMat == null)
            {
                var sh = Shader.Find("Universal Render Pipeline/Unlit");
                _ballMat = new Material(sh) { hideFlags = HideFlags.DontSave };
                _ballMat.SetColor("_BaseColor", new Color(1.00f, 0.72f, 0.78f, 1f));
            }

            _volleyBallGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            _volleyBallGo.name = "_MochiVolleyBall";
            _volleyBallGo.transform.localScale = Vector3.one * 0.62f;
            var r = _volleyBallGo.GetComponent<Renderer>();
            if (r != null) r.sharedMaterial = _ballMat;
            var col = _volleyBallGo.GetComponent<Collider>();
            if (col != null) col.isTrigger = true;

            _volleyHomePos = new Vector3(plazaSpot.x, 0f, plazaSpot.z);
            _ballPos = new Vector3(plazaSpot.x, 2.2f, plazaSpot.z);
            _ballVel = new Vector3(0.4f, 4.5f, 0.3f);
            _volleyBallGo.transform.position = _ballPos;
            _volleyActive = true;
            _volleyCombo = 0;
            _volleyDecayTimer = 8f;
            _volleyIdleTimer = MaxVolleyIdleSeconds;
        }

        public void BounceVolleyBall(Vector3 towardPos)
        {
            if (!_volleyActive || _volleyBallGo == null) return;
            Vector3 dir = towardPos - _ballPos;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.04f) dir = dir.normalized * Mathf.Min(3.6f, Mathf.Sqrt(dir.sqrMagnitude) * 1.1f);
            _ballVel = new Vector3(dir.x, 5.4f, dir.z);
            _volleyCombo++;
            if (_volleyCombo > _bestVolleyCombo) _bestVolleyCombo = _volleyCombo;
            _volleyDecayTimer = 6.5f;
            _volleyIdleTimer = MaxVolleyIdleSeconds;

            EventBus.Publish(new TownSpecialPlayVfxEvent(_volleyCombo % 5 == 0 ? "Confetti" : "Note", _ballPos, _volleyCombo % 5 == 0 ? 12 : 5));
            EventBus.Publish(new VolleyComboEvent(_volleyCombo, _bestVolleyCombo, _ballPos));
        }

        public void DestroyVolleyBall()
        {
            _volleyActive = false;
            if (_volleyBallGo != null)
            {
                if (Application.isPlaying) Destroy(_volleyBallGo);
                else DestroyImmediate(_volleyBallGo);
                _volleyBallGo = null;
            }
        }

        private void Update()
        {
            if (!Application.isPlaying) return;
            Step(Time.deltaTime);
        }

        public void Step(float dt)
        {
            if (dt <= 0f) return;

            for (int i = _towers.Count - 1; i >= 0; i--)
            {
                var tower = _towers[i];
                tower.ElapsedSeconds += dt;
                bool needsDisband = tower.ElapsedSeconds >= MaxTowerDurationSeconds;
                for (int m = tower.Members.Count - 1; m >= 0; m--)
                {
                    var mem = tower.Members[m];
                    if (mem == null) { tower.Members.RemoveAt(m); continue; }
                    if (mem.Satiety < 22f || mem.Stamina < 18f) needsDisband = true;
                }
                if (needsDisband || tower.Members.Count <= 1)
                {
                    ReleaseTowerMembers(tower);
                    _towers.RemoveAt(i);
                    continue;
                }
                tower.WobblePhase += dt * 3.1f;
                PositionTowerMembers(tower);
            }

            if (_volleyActive && _volleyBallGo != null)
            {
                // Allow clicking directly on the candy volleyball to bounce it playfully!
                if (Application.isPlaying && Input.GetMouseButtonDown(0) && Camera.main != null)
                {
                    Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
                    Vector3 toBall = _ballPos - ray.origin;
                    float proj = Vector3.Dot(toBall, ray.direction);
                    if (proj > 0f && (toBall - ray.direction * proj).sqrMagnitude <= 0.72f * 0.72f)
                    {
                        BounceVolleyBall(_volleyHomePos + new Vector3(Random.Range(-2.4f, 2.4f), 0f, Random.Range(-2.4f, 2.4f)));
                    }
                }

                _ballVel.y -= 9.8f * dt;
                _ballPos += _ballVel * dt;
                // Soft tether to plaza courtyard so the ball never flies off the map
                Vector2 offsetXZ = new Vector2(_ballPos.x - _volleyHomePos.x, _ballPos.z - _volleyHomePos.z);
                if (offsetXZ.magnitude > 9.5f)
                {
                    Vector2 back = -offsetXZ.normalized;
                    _ballPos.x = _volleyHomePos.x - back.x * 9.4f;
                    _ballPos.z = _volleyHomePos.z - back.y * 9.4f;
                    _ballVel.x = back.x * Mathf.Max(1.6f, Mathf.Abs(_ballVel.x) * 0.7f);
                    _ballVel.z = back.y * Mathf.Max(1.6f, Mathf.Abs(_ballVel.z) * 0.7f);
                }
                if (_ballPos.y <= 0.31f)
                {
                    _ballPos.y = 0.31f;
                    _ballVel.y = Mathf.Max(3.6f, Mathf.Abs(_ballVel.y) * 0.72f);
                    _ballVel.x *= 0.92f;
                    _ballVel.z *= 0.92f;
                    // Auto bounce playfully toward nearest Tuanzi if close
                    if (_workforce != null)
                    {
                        for (int i = 0; i < _workforce.Workers.Count; i++)
                        {
                            var w = _workforce.Workers[i];
                            if (w != null && !w.IsTemporaryVisitor && Vector3.Distance(w.transform.position, _ballPos) < 2.2f)
                            {
                                BounceVolleyBall(w.transform.position + Random.insideUnitSphere * 1.6f);
                                w.ShowWorldQuip($"弹弹乐×{_volleyCombo}!", BubbleIcon.Sparkle, BubbleTone.Happy);
                                break;
                            }
                        }
                    }
                }
                _volleyBallGo.transform.position = _ballPos;
                _volleyBallGo.transform.Rotate(Vector3.right + Vector3.up, 160f * dt);

                _volleyDecayTimer -= dt;
                if (_volleyDecayTimer <= 0f) _volleyCombo = 0;
                _volleyIdleTimer -= dt;
                if (_volleyIdleTimer <= 0f) DestroyVolleyBall();
            }
        }

        private MochiStackTower FindTowerContaining(TuanziAIController t)
        {
            for (int i = 0; i < _towers.Count; i++)
                if (_towers[i].Members.Contains(t)) return _towers[i];
            return null;
        }

        private static void ReleaseTowerMembers(MochiStackTower tower, int skipScatterIdx = -1)
        {
            var members = tower.Members;
            for (int m = 0; m < members.Count; m++)
            {
                var mem = members[m];
                if (mem == null) continue;
                var p = mem.transform.position;
                p.y = 0f;
                if (m != skipScatterIdx && m > 0)
                {
                    float ang = m * 2.1f;
                    p.x += Mathf.Cos(ang) * 0.48f;
                    p.z += Mathf.Sin(ang) * 0.48f;
                }
                mem.transform.position = p;
                mem.transform.rotation = Quaternion.Euler(0f, mem.transform.eulerAngles.y, 0f);
                if (mem.Agent != null && mem.Agent.enabled && mem.Agent.isOnNavMesh)
                {
                    mem.Agent.Warp(p);
                    mem.Agent.isStopped = false;
                }
            }
        }

        private void RemoveFromStacks(TuanziAIController t)
        {
            for (int i = _towers.Count - 1; i >= 0; i--)
            {
                int idx = _towers[i].Members.IndexOf(t);
                if (idx < 0) continue;
                ReleaseTowerMembers(_towers[i], idx);
                _towers.RemoveAt(i);
            }
        }

        private static void PositionTowerMembers(MochiStackTower tower)
        {
            // Keep comfortable vertical spacing so hats/sprouts never clip into the Tuanzi above
            float curY = 0f;
            for (int i = 0; i < tower.Members.Count; i++)
            {
                var m = tower.Members[i];
                if (m == null) continue;
                if (m.Agent != null && m.Agent.enabled && m.Agent.isOnNavMesh) m.Agent.isStopped = true;
                float swayX = Mathf.Sin(tower.WobblePhase + i * 0.65f) * (i * 0.032f);
                float swayZ = Mathf.Cos(tower.WobblePhase * 0.8f + i * 0.5f) * (i * 0.022f);
                m.transform.position = new Vector3(tower.BasePos.x + swayX, curY, tower.BasePos.z + swayZ);
                float tilt = Mathf.Sin(tower.WobblePhase + i * 0.6f) * (i * 2.0f);
                m.transform.rotation = Quaternion.Euler(tilt, m.transform.eulerAngles.y, -tilt * 0.6f);
                bool hasHat = m.Wardrobe != null && m.Wardrobe.HasEquippedAccessoryOnSocket("Head");
                curY += hasHat ? 1.06f : 0.90f;
            }
        }
    }
}
