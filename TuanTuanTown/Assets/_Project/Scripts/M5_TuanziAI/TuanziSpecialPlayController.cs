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
        }

        private TownWorkforceCoordinator _workforce;
        private readonly List<MochiStackTower> _towers = new List<MochiStackTower>(4);
        private bool _eventsBound;

        // Plaza Volley Ball state
        private GameObject _volleyBallGo;
        private Vector3 _ballPos;
        private Vector3 _ballVel;
        private Material _ballMat;
        private bool _volleyActive;
        private int _volleyCombo;
        private int _bestVolleyCombo;
        private int _windRescueCombo;
        private int _bestStackHeight = 1;
        private float _volleyDecayTimer;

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
            EventBus.Subscribe<GameWillRestoreEvent>(OnGameWillRestore);
        }

        private void UnbindEvents()
        {
            if (!_eventsBound) return;
            _eventsBound = false;
            EventBus.Unsubscribe<TuanziGrabbedEvent>(OnTuanziGrabbed);
            EventBus.Unsubscribe<TuanziLandedEvent>(OnTuanziLanded);
            EventBus.Unsubscribe<WorldEventStartedEvent>(OnWorldEventStarted);
            EventBus.Unsubscribe<GameWillRestoreEvent>(OnGameWillRestore);
        }

        private void OnGameWillRestore(GameWillRestoreEvent _)
        {
            ClearAllStacks();
            DestroyVolleyBall();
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
                        members[m].Agent.Warp(p);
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
                _ballMat.SetColor("_BaseColor", new Color(0.98f, 0.78f, 0.42f, 1f));
            }

            _volleyBallGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            _volleyBallGo.name = "_MochiVolleyBall";
            _volleyBallGo.transform.localScale = Vector3.one * 0.62f;
            var r = _volleyBallGo.GetComponent<Renderer>();
            if (r != null) r.sharedMaterial = _ballMat;
            var col = _volleyBallGo.GetComponent<Collider>();
            if (col != null) col.isTrigger = true;

            _ballPos = new Vector3(plazaSpot.x, 2.2f, plazaSpot.z);
            _ballVel = new Vector3(0.4f, 4.5f, 0.3f);
            _volleyBallGo.transform.position = _ballPos;
            _volleyActive = true;
            _volleyCombo = 0;
            _volleyDecayTimer = 8f;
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
                for (int m = tower.Members.Count - 1; m >= 0; m--)
                {
                    if (tower.Members[m] == null) tower.Members.RemoveAt(m);
                }
                if (tower.Members.Count <= 1)
                {
                    if (tower.Members.Count == 1 && tower.Members[0] != null)
                    {
                        var p = tower.Members[0].transform.position;
                        p.y = 0f;
                        tower.Members[0].transform.position = p;
                    }
                    _towers.RemoveAt(i);
                    continue;
                }
                tower.WobblePhase += dt * 3.1f;
                PositionTowerMembers(tower);
            }

            if (_volleyActive && _volleyBallGo != null)
            {
                _ballVel.y -= 9.8f * dt;
                _ballPos += _ballVel * dt;
                if (_ballPos.y <= 0.31f)
                {
                    _ballPos.y = 0.31f;
                    _ballVel.y = Mathf.Max(3.6f, Mathf.Abs(_ballVel.y) * 0.72f);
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
            }
        }

        private MochiStackTower FindTowerContaining(TuanziAIController t)
        {
            for (int i = 0; i < _towers.Count; i++)
                if (_towers[i].Members.Contains(t)) return _towers[i];
            return null;
        }

        private void RemoveFromStacks(TuanziAIController t)
        {
            for (int i = _towers.Count - 1; i >= 0; i--)
            {
                var members = _towers[i].Members;
                int idx = members.IndexOf(t);
                if (idx < 0) continue;
                // Unstack everyone cleanly from this tower
                for (int m = 0; m < members.Count; m++)
                {
                    if (members[m] == null) continue;
                    var p = members[m].transform.position;
                    p.y = 0f;
                    p.x += (m == idx ? 0f : (m % 2 == 0 ? 0.45f : -0.45f));
                    members[m].transform.position = p;
                    members[m].transform.rotation = Quaternion.Euler(0f, members[m].transform.eulerAngles.y, 0f);
                }
                _towers.RemoveAt(i);
            }
        }

        private static void PositionTowerMembers(MochiStackTower tower)
        {
            const float layerHeight = 0.84f;
            for (int i = 0; i < tower.Members.Count; i++)
            {
                var m = tower.Members[i];
                if (m == null) continue;
                if (m.Agent != null && m.Agent.enabled && m.Agent.isOnNavMesh) m.Agent.isStopped = true;
                float swayX = Mathf.Sin(tower.WobblePhase + i * 0.65f) * (i * 0.035f);
                float swayZ = Mathf.Cos(tower.WobblePhase * 0.8f + i * 0.5f) * (i * 0.025f);
                m.transform.position = new Vector3(tower.BasePos.x + swayX, i * layerHeight, tower.BasePos.z + swayZ);
                float tilt = Mathf.Sin(tower.WobblePhase + i * 0.6f) * (i * 2.2f);
                m.transform.rotation = Quaternion.Euler(tilt, m.transform.eulerAngles.y, -tilt * 0.6f);
            }
        }
    }
}
