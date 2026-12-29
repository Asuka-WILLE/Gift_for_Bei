using System.Collections.Generic;
using TuanTuanTown.Core;
using TuanTuanTown.TuanziVisual;
using UnityEngine;

namespace TuanTuanTown.TuanziAI
{
    public enum TuanziSocialKind
    {
        MilkTeaBuddy = 0,
        PlazaBallPlay = 1,
        ShareBread = 2,
        CheerCoworker = 3,
        PlayfulBickerAndMakeup = 4, MirrorHop, EchoSong, Wish, JumpMatch
    }

    /// <summary>
    /// Orchestrates adorable zero-clipping two-Tuanzi autonomous social micro-interactions:
    /// MilkTeaBuddy, PlazaBallPlay (with bouncing pastel candy ball!), ShareBread,
    /// CheerCoworker, and PlayfulBickerAndMakeup (Workaholic vs SlackerPro then makeup hug/hearts!).
    /// Strictly keeps Round-5 chubby short-arm proportions (body hop, lean, yaw face-off, squash-stretch ONLY).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TuanziSocialController : MonoBehaviour
    {
        private sealed class ActiveSocial
        {
            public TuanziSocialKind Kind;
            public TuanziAIController ActorA;
            public TuanziAIController ActorB;
            public float Elapsed;
            public float Duration;
            public bool Step2Done;
            public bool Step3Done;
            public Vector3 MidPoint;
            public GameObject PropBall;
        }

        private TownWorkforceCoordinator _workforce;
        private readonly List<ActiveSocial> _active = new List<ActiveSocial>(4);
        private float _scanTimer = 8f;
        private int _nextKindCursor;
        private Material _ballMat;

        public int TotalInteractionsTriggered { get; private set; }
        public int ActiveInteractionCount => _active.Count;

        public void Initialize(TownWorkforceCoordinator workforce)
        {
            _workforce = workforce;
            TuanziDepthVfx.EnsureInstance();
        }

        private void OnDestroy()
        {
            for (int i = 0; i < _active.Count; i++) CleanupSocial(_active[i]);
            _active.Clear();
            if (_ballMat != null)
            {
                if (Application.isPlaying) Destroy(_ballMat);
                else DestroyImmediate(_ballMat);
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

            for (int i = _active.Count - 1; i >= 0; i--)
            {
                var s = _active[i];
                if (s.ActorA == null || s.ActorB == null || s.ActorA.OnOuting || s.ActorB.OnOuting ||
                    s.ActorA.CurrentState == TuanziAIState.SeekRest || s.ActorB.CurrentState == TuanziAIState.SeekRest ||
                    s.ActorA.CurrentState == TuanziAIState.SeekFood || s.ActorB.CurrentState == TuanziAIState.SeekFood ||
                    s.ActorA.IsActivelyWorking || s.ActorB.IsActivelyWorking ||
                    s.ActorA.CurrentState == TuanziAIState.GrabbedInterrupted ||
                    s.ActorB.CurrentState == TuanziAIState.GrabbedInterrupted)
                {
                    CleanupSocial(s);
                    _active.RemoveAt(i);
                    continue;
                }

                s.Elapsed += dt;
                StepSocialAnimation(s, dt);

                if (!s.Step2Done && s.Elapsed >= 1.7f)
                {
                    s.Step2Done = true;
                    string reply = GetLineB(s.Kind);
                    s.ActorB.ShowWorldQuip(reply, s.Kind == TuanziSocialKind.PlayfulBickerAndMakeup ? BubbleIcon.Pout : BubbleIcon.Sparkle,
                        s.Kind == TuanziSocialKind.PlayfulBickerAndMakeup ? BubbleTone.Pout : BubbleTone.Happy);
                    s.ActorB.VisualFacade?.ExpressionController?.SetExpression(
                        s.Kind == TuanziSocialKind.PlayfulBickerAndMakeup
                            ? TuanziExpressionController.TuanziExpression.Pout
                            : TuanziExpressionController.TuanziExpression.Happy);
                    EventBus.Publish(new TownSpecialPlayVfxEvent(
                        s.Kind == TuanziSocialKind.MilkTeaBuddy || s.Kind == TuanziSocialKind.EchoSong ? "Note" : "Heart", s.MidPoint + Vector3.up * 0.9f, 5));
                }

                if (s.Kind == TuanziSocialKind.PlayfulBickerAndMakeup && !s.Step3Done && s.Elapsed >= 3.3f)
                {
                    s.Step3Done = true;
                    s.ActorA.VisualFacade?.ExpressionController?.SetExpression(TuanziExpressionController.TuanziExpression.Happy);
                    s.ActorB.VisualFacade?.ExpressionController?.SetExpression(TuanziExpressionController.TuanziExpression.Happy);
                    s.ActorA.ShowWorldQuip("好啦好啦~ 贴贴和好嘛!", BubbleIcon.Sparkle, BubbleTone.Happy);
                    s.ActorA.Needs.mood = Mathf.Min(100f, s.ActorA.Needs.mood + 16f);
                    s.ActorB.Needs.mood = Mathf.Min(100f, s.ActorB.Needs.mood + 16f);
                    EventBus.Publish(new TownSpecialPlayVfxEvent("Heart", s.MidPoint + Vector3.up * 0.8f, 10));
                }

                if (s.Elapsed >= s.Duration)
                {
                    FinishSocial(s);
                    CleanupSocial(s);
                    _active.RemoveAt(i);
                }
            }

            _scanTimer -= dt;
            if (_scanTimer <= 0f)
            {
                _scanTimer = 8f;
                TryStartAutonomousInteraction();
            }
        }

        private int _pairOffset;
        public bool TryStartAutonomousInteraction()
        {
            if (_workforce == null || _active.Count >= 2) return false;
            var workers = _workforce.Workers;
            if (workers == null || workers.Count < 2) return false;

            for (int i = 0; i < workers.Count; i++)
            {
                var a = workers[(i + _pairOffset) % workers.Count];
                if (!IsSocialCandidate(a)) continue;
                for (int j = i + 1; j < workers.Count; j++)
                {
                    var b = workers[(j + _pairOffset) % workers.Count];
                    if (!IsSocialCandidate(b)) continue;
                    if ((a.transform.position - b.transform.position).sqrMagnitude > 30.25f) continue;

                    bool bickerPair = (a.PrimaryTrait == TuanziTraitId.Workaholic && b.PrimaryTrait == TuanziTraitId.SlackerPro) ||
                                      (b.PrimaryTrait == TuanziTraitId.Workaholic && a.PrimaryTrait == TuanziTraitId.SlackerPro);
                    _pairOffset = (_pairOffset + i + 1) % workers.Count;
                    TuanziSocialKind kind = bickerPair
                        ? TuanziSocialKind.PlayfulBickerAndMakeup
                        : (TuanziSocialKind)(_nextKindCursor++ % 9);
                    if(a.IsFreeResident && b.IsFreeResident && _nextKindCursor%3==1)
                        kind=TuanziSocialKind.PlazaBallPlay;
                    return StartInteraction(a, b, kind);
                }
            }
            return false;
        }

        public bool StartInteraction(TuanziAIController a, TuanziAIController b, TuanziSocialKind kind, bool repositionClose = false)
        {
            if (a == null || b == null || a.OnOuting || b.OnOuting || ReferenceEquals(a, b)) return false;

            if (repositionClose)
            {
                Vector3 center = (a.transform.position + b.transform.position) * 0.5f;
                center.y = 0f;
                Vector3 right = Vector3.right * 0.85f;
                PlaceClean(a, center - right);
                PlaceClean(b, center + right);
            }

            Vector3 dir = b.transform.position - a.transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.01f) dir = Vector3.right;
            dir.Normalize();

            a.JoinGame(4.9f);
            b.JoinGame(4.9f);
            // Gently face each other (zero arm stretch!)
            a.transform.rotation = Quaternion.LookRotation(dir);
            b.transform.rotation = Quaternion.LookRotation(-dir);

            Vector3 mid = (a.transform.position + b.transform.position) * 0.5f;
            mid.y = 0f;

            var s = new ActiveSocial
            {
                Kind = kind,
                ActorA = a,
                ActorB = b,
                Elapsed = 0f,
                Duration = kind == TuanziSocialKind.PlayfulBickerAndMakeup ? 4.8f : 3.6f,
                MidPoint = mid
            };

            if (kind == TuanziSocialKind.PlazaBallPlay)
            {
                s.PropBall = CreateCandyBall(mid + Vector3.up * 0.7f);
            }

            a.VisualFacade?.ExpressionController?.SetExpression(
                kind == TuanziSocialKind.PlayfulBickerAndMakeup
                    ? TuanziExpressionController.TuanziExpression.Pout
                    : TuanziExpressionController.TuanziExpression.Happy);
            a.ShowWorldQuip(GetLineA(kind), kind == TuanziSocialKind.ShareBread ? BubbleIcon.Bread : BubbleIcon.Sparkle,
                kind == TuanziSocialKind.PlayfulBickerAndMakeup ? BubbleTone.Pout : BubbleTone.Happy);

            EventBus.Publish(new TownSpecialPlayVfxEvent(
                kind == TuanziSocialKind.MilkTeaBuddy ? "Note" : "Heart", mid + Vector3.up * 1.1f, 6));

            _active.Add(s);
            TotalInteractionsTriggered++;

            string summary = FormatSummary(kind, a.DisplayName, b.DisplayName);
            EventBus.Publish(new TuanziSocialInteractionEvent(kind.ToString(), a.DisplayName, b.DisplayName, summary, mid));
            return true;
        }

        private void StepSocialAnimation(ActiveSocial s, float dt)
        {
            float hopA = Mathf.Abs(Mathf.Sin(s.Elapsed * 6.5f)) * 0.14f;
            float hopB = Mathf.Abs(Mathf.Sin(s.Elapsed * 6.5f + 1.4f)) * 0.14f;
            switch (s.Kind)
            {
                case TuanziSocialKind.MirrorHop: hopA = hopB = 1.7f * hopA; break;
                case TuanziSocialKind.EchoSong: hopA *= .5f; hopB *= .5f; break;
                case TuanziSocialKind.Wish: hopA = hopB = .04f * Mathf.Sin(s.Elapsed * Mathf.PI); break;
                case TuanziSocialKind.JumpMatch:
                    float wave = Mathf.Sin(s.Elapsed * 5.2f);
                    hopA = Mathf.Max(0, wave) * .32f;
                    hopB = Mathf.Max(0, -wave) * .32f;
                    break;
            }
            ApplySoftHop(s.ActorA, hopA);
            ApplySoftHop(s.ActorB, hopB);

            if (s.PropBall != null)
            {
                float phase = Mathf.Repeat(s.Elapsed * 1.45f, 1f);
                Vector3 p = Vector3.Lerp(s.ActorA.transform.position, s.ActorB.transform.position,
                    Mathf.PingPong(s.Elapsed * 1.45f, 1f));
                p.y = 0.55f + Mathf.Sin(phase * Mathf.PI) * 1.15f;
                s.PropBall.transform.position = p;
                s.PropBall.transform.Rotate(Vector3.right + Vector3.up, 220f * dt);
            }
        }

        private void FinishSocial(ActiveSocial s)
        {
            float moodGain = s.Kind == TuanziSocialKind.PlayfulBickerAndMakeup ? 10f : 14f;
            if (s.ActorA != null && s.ActorA.Needs != null)
            {
                s.ActorA.Needs.mood = Mathf.Min(100f, s.ActorA.Needs.mood + moodGain);
                ApplySoftHop(s.ActorA, 0f);
            }
            if (s.ActorB != null && s.ActorB.Needs != null)
            {
                s.ActorB.Needs.mood = Mathf.Min(100f, s.ActorB.Needs.mood + moodGain);
                ApplySoftHop(s.ActorB, 0f);
            }
        }

        private static void ApplySoftHop(TuanziAIController t, float yOffset)
        {
            if (t == null || t.OnOuting || t.IsInsideOrTransitioningInterior || t.CurrentState == TuanziAIState.GrabbedInterrupted) return;
            var p = t.transform.position;
            p.y = yOffset;
            t.transform.position = p;
        }

        private static void PlaceClean(TuanziAIController t, Vector3 pos)
        {
            if (t == null) return;
            pos.y = 0f;
            t.transform.position = pos;
            if (t.Agent != null && t.Agent.enabled && t.Agent.isOnNavMesh)
            {
                t.Agent.Warp(pos);
                t.Agent.ResetPath();
            }
        }

        private bool IsSocialCandidate(TuanziAIController t)
        {
            if (t == null || t.IsTemporaryVisitor || !t.gameObject.activeInHierarchy || t.OnOuting || t.IsCelebrationCheering ||
                (t.CurrentState!=TuanziAIState.Idle && t.CurrentState!=TuanziAIState.Wander)) return false;
            if (t.CurrentState == TuanziAIState.GrabbedInterrupted || t.IsSoakingInOnsen || t.IsWindTumbling || t.IsInsideBuildingInterior) return false;
            for (int i = 0; i < _active.Count; i++)
                if (_active[i].ActorA == t || _active[i].ActorB == t) return false;
            return true;
        }

        private GameObject CreateCandyBall(Vector3 pos)
        {
            EnsureBallMat();
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "_SocialCandyBall";
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * 0.44f;
            var col = go.GetComponent<Collider>();
            if (col != null) { if (Application.isPlaying) Destroy(col); else DestroyImmediate(col); }
            var r = go.GetComponent<Renderer>();
            if (r != null) r.sharedMaterial = _ballMat;
            return go;
        }

        private void EnsureBallMat()
        {
            if (_ballMat != null) return;
            var sh = Shader.Find("Universal Render Pipeline/Unlit");
            _ballMat = new Material(sh) { hideFlags = HideFlags.DontSave };
            _ballMat.SetColor("_BaseColor", new Color(1f, 0.72f, 0.80f, 1f));
        }

        private static void CleanupSocial(ActiveSocial s)
        {
            if (s == null) return;
            if (s.ActorA != null) ApplySoftHop(s.ActorA, 0f);
            if (s.ActorB != null) ApplySoftHop(s.ActorB, 0f);
            if (s.PropBall != null)
            {
                if (Application.isPlaying) Destroy(s.PropBall);
                else DestroyImmediate(s.PropBall);
                s.PropBall = null;
            }
        }

        private static string GetLineA(TuanziSocialKind kind)
        {
            switch (kind)
            {
                case TuanziSocialKind.MirrorHop: return "学我跳，三二一！";
                case TuanziSocialKind.EchoSong: return "咕噜咕噜，啦啦啦～";
                case TuanziSocialKind.Wish: return "一起许个小愿望？";
                case TuanziSocialKind.JumpMatch: return "看谁跳得高！";
                case TuanziSocialKind.MilkTeaBuddy: return "这杯三分糖超好喝~";
                case TuanziSocialKind.PlazaBallPlay: return "嘿! 接住糖果球!";
                case TuanziSocialKind.ShareBread: return "分你一半酥皮面包~";
                case TuanziSocialKind.CheerCoworker: return "冲鸭工友! 你最棒!";
                case TuanziSocialKind.PlayfulBickerAndMakeup: return "别睡啦! 快起来干活!";
                default: return "一起玩呀~";
            }
        }

        private static string GetLineB(TuanziSocialKind kind)
        {
            switch (kind)
            {
                case TuanziSocialKind.MirrorHop: return "嘿！一模一样！";
                case TuanziSocialKind.EchoSong: return "咕噜啦，接上啦！";
                case TuanziSocialKind.Wish: return "希望明天也遇见你！";
                case TuanziSocialKind.JumpMatch: return "这回轮到我啦！";
                case TuanziSocialKind.MilkTeaBuddy: return "下次加双份波波嘛!";
                case TuanziSocialKind.PlazaBallPlay: return "弹弹弹! 我接住啦!";
                case TuanziSocialKind.ShareBread: return "呜哇你是天使团子!";
                case TuanziSocialKind.CheerCoworker: return "干劲满满加倍努力!";
                case TuanziSocialKind.PlayfulBickerAndMakeup: return "哼…再趴五分钟嘛!";
                default: return "好耶~";
            }
        }

        private static string FormatSummary(TuanziSocialKind kind, string nameA, string nameB)
        {
            switch (kind)
            {
                case TuanziSocialKind.MirrorHop: return $"{nameA}和{nameB}玩起了镜子跳，连落地都同拍！";
                case TuanziSocialKind.EchoSong: return $"{nameA}和{nameB}一唱一和，合编了一首团子歌。";
                case TuanziSocialKind.Wish: return $"{nameA}和{nameB}悄悄交换了心愿。";
                case TuanziSocialKind.JumpMatch: return $"{nameA}和{nameB}比起了跳高，裁判宣布并列第一！";
                case TuanziSocialKind.MilkTeaBuddy: return $"{nameA}和{nameB}并排喝奶茶聊八卦，开心到直冒泡~";
                case TuanziSocialKind.PlazaBallPlay: return $"{nameA}和{nameB}在广场拍糖果球弹跳，笑成两只汤圆！";
                case TuanziSocialKind.ShareBread: return $"{nameA}偷偷分了半块热面包给{nameB}，治愈值爆表！";
                case TuanziSocialKind.CheerCoworker: return $"{nameA}跑来围观{nameB}干活并鼓掌加油，全场沸腾！";
                case TuanziSocialKind.PlayfulBickerAndMakeup: return $"{nameA}催{nameB}别摸鱼吵了两句，转眼又贴贴和好啦！";
                default: return $"{nameA}和{nameB}开心贴贴~";
            }
        }
    }
}
