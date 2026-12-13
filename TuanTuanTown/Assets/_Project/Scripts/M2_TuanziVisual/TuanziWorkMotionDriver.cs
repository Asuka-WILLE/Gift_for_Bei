using System;
using UnityEngine;

namespace TuanTuanTown.TuanziVisual
{
    /// <summary>
    /// Eight distinct, readable 3D work animation styles tailored to Tuanzi workplaces &amp; professions.
    /// Layered smoothly on the Tuanzi skeleton in LateUpdate so base Animator state compatibility stays 100%.
    /// </summary>
    public enum TuanziWorkMotionStyle
    {
        HammerStrike = 0,     // 伐木 / 采石 / 建材加工：大力抡锤劈砍 + 落地 Q 弹
        KneadBake = 1,        // 面包房 / 大食堂：双臂交替揉面翻炒 + 身体轻摇
        HoeHarvest = 2,       // 麦田 / 草莓园 / 牧场：弯腰锄地采摘 + 丰收挺身小跳
        ShakeBrew = 3,        // 奶茶店 / 咖啡馆：高举摇摇杯蹦迪式摇晃 + 扭腰歪头
        CraftPolish = 4,      // 杂货坊 / 精致工艺厂：左手稳托、右手精细描涂雕琢 + 左右端详
        ClerkWave = 5,        // 小卖部 / 镇长广场：高举右手热情挥手招揽 + 欢快点头
        ResearchObserve = 6,  // 团子研究院：高举烧瓶端详思考 + 灵光一现双臂雀跃
        CheerPlay = 7         // 温泉 / 游乐厅 / 摩天轮：双臂交替高举欢呼 + 开心蹦跳
    }

    /// <summary>
    /// Procedural skeletal work-motion layer attached automatically by <see cref="TuanziVisualFacade"/>.
    /// Dynamically detects each arm's character-space side (+X / -X) and converts character-space rotations
    /// (+Z forward, +Y up) into exact bone local rotations so every style lifts and reaches cleanly.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(120)]
    public sealed class TuanziWorkMotionDriver : MonoBehaviour
    {
        private struct BoneSlot
        {
            public Transform Transform;
            public Vector3 RestLocalPos;
            public Quaternion RestLocalRot;
            public Vector3 RestLocalScale;
            public bool Valid => Transform != null;
        }

        private const float BlendInRate = 6.0f;
        private const float BlendOutRate = 7.5f;
        private const float FlourishDuration = 0.92f;

        private BoneSlot _pelvis;
        private BoneSlot _spine;
        private BoneSlot _head;
        private BoneSlot _armUpperL;
        private BoneSlot _armLowerL;
        private BoneSlot _armUpperR;
        private BoneSlot _armLowerR;
        private BoneSlot _legUpperL;
        private BoneSlot _legUpperR;
        private BoneSlot _sproutBase;
        private BoneSlot _leafL;
        private BoneSlot _leafR;

        private float _sideSignL = 1f;
        private float _sideSignR = -1f;
        private bool _bonesBound;
        private bool _isWorking;
        private TuanziWorkMotionStyle _style = TuanziWorkMotionStyle.HammerStrike;
        private float _blendWeight;
        private float _phase;
        private float _speedMultiplier = 1f;
        private float _flourishCooldown = 6.5f;
        private float _flourishRemaining;
        private int _flourishVariant;

        public bool IsWorkingMotionActive => _isWorking;
        public TuanziWorkMotionStyle CurrentStyle => _style;
        public float BlendWeight => _blendWeight;

        private void Awake()
        {
            EnsureBonesBound();
            int seed = Mathf.Abs(GetInstanceID());
            _phase = (seed % 997) * 0.017f;
            _flourishCooldown = 5.5f + (seed % 41) * 0.09f;
            _flourishVariant = seed % 2;
        }

        /// <summary>Caches rest-pose bone transforms from the Tuanzi armature.</summary>
        public void EnsureBonesBound()
        {
            if (_bonesBound) return;

            Transform[] all = GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < all.Length; i++)
            {
                Transform t = all[i];
                switch (t.name)
                {
                    case "Pelvis":       _pelvis = CaptureBone(t); break;
                    case "Spine":        _spine = CaptureBone(t); break;
                    case "Head":         _head = CaptureBone(t); break;
                    case "Arm_Upper.L":  _armUpperL = CaptureBone(t); break;
                    case "Arm_Lower.L":  _armLowerL = CaptureBone(t); break;
                    case "Arm_Upper.R":  _armUpperR = CaptureBone(t); break;
                    case "Arm_Lower.R":  _armLowerR = CaptureBone(t); break;
                    case "Leg_Upper.L":  _legUpperL = CaptureBone(t); break;
                    case "Leg_Upper.R":  _legUpperR = CaptureBone(t); break;
                    case "Sprout_Base":  _sproutBase = CaptureBone(t); break;
                    case "Leaf_L":       _leafL = CaptureBone(t); break;
                    case "Leaf_R":       _leafR = CaptureBone(t); break;
                }
            }

            // Detect true character-space X side of each arm (+1 = character +X, -1 = character -X).
            if (_spine.Valid && _armUpperL.Valid)
            {
                float dotL = Vector3.Dot(_armUpperL.Transform.position - _spine.Transform.position, transform.right);
                _sideSignL = dotL >= 0f ? 1f : -1f;
            }
            if (_spine.Valid && _armUpperR.Valid)
            {
                float dotR = Vector3.Dot(_armUpperR.Transform.position - _spine.Transform.position, transform.right);
                _sideSignR = dotR >= 0f ? 1f : -1f;
            }

            _bonesBound = _pelvis.Valid && _spine.Valid && _head.Valid;
        }

        /// <summary>Activates or deactivates procedural work motion with smooth blend transitions.</summary>
        public void SetWorkMotion(bool active, TuanziWorkMotionStyle style, float speedMultiplier = 1f)
        {
            EnsureBonesBound();
            if (active && (!_isWorking || _style != style))
            {
                _style = style;
            }
            _isWorking = active;
            _speedMultiplier = Mathf.Clamp(speedMultiplier, 0.5f, 2.5f);
            if (!active)
            {
                _flourishRemaining = 0f;
            }
        }

        /// <summary>Immediately clears work motion weight (e.g. on grab interrupt) so Animator takes full control.</summary>
        public void StopImmediate()
        {
            _isWorking = false;
            _blendWeight = 0f;
            _flourishRemaining = 0f;
        }

        /// <summary>Deterministically applies a specific work pose at <paramref name="phaseSeconds"/> (used for previews &amp; tests).</summary>
        public void SampleWorkPoseImmediate(TuanziWorkMotionStyle style, float phaseSeconds)
        {
            EnsureBonesBound();
            if (!_bonesBound) return;
            _style = style;
            _isWorking = true;
            _blendWeight = 1f;
            _phase = phaseSeconds;
            _flourishRemaining = 0f;
            ApplyCurrentWorkPose(1f);
        }

        private void LateUpdate()
        {
            if (!_bonesBound) EnsureBonesBound();
            if (!_bonesBound) return;

            float dt = Application.isPlaying ? Mathf.Min(Time.deltaTime, 0.05f) : 0f;
            float target = _isWorking ? 1f : 0f;
            float rate = _isWorking ? BlendInRate : BlendOutRate;
            if (dt > 0f)
            {
                _blendWeight = Mathf.MoveTowards(_blendWeight, target, dt * rate);
            }

            if (_blendWeight <= 0.001f) return;

            if (dt > 0f)
            {
                _phase += dt * _speedMultiplier;
                if (_isWorking)
                {
                    if (_flourishRemaining > 0f)
                    {
                        _flourishRemaining = Mathf.Max(0f, _flourishRemaining - dt);
                    }
                    else
                    {
                        _flourishCooldown -= dt;
                        if (_flourishCooldown <= 0f)
                        {
                            _flourishRemaining = FlourishDuration;
                            _flourishCooldown = 6.5f + Mathf.Abs(Mathf.Sin(_phase * 1.37f)) * 3.5f;
                            _flourishVariant = (_flourishVariant + 1) % 2;
                        }
                    }
                }
            }

            ApplyCurrentWorkPose(_blendWeight);
        }

        private void ApplyCurrentWorkPose(float weight)
        {
            float t = _phase;

            if (_flourishRemaining > 0f)
            {
                float u = 1f - (_flourishRemaining / FlourishDuration);
                float env = Mathf.Sin(u * Mathf.PI);
                ApplyMiniFlourish(u, env * weight);
                return;
            }

            switch (_style)
            {
                case TuanziWorkMotionStyle.HammerStrike:
                    ApplyHammerStrike(t, weight);
                    break;
                case TuanziWorkMotionStyle.KneadBake:
                    ApplyKneadBake(t, weight);
                    break;
                case TuanziWorkMotionStyle.HoeHarvest:
                    ApplyHoeHarvest(t, weight);
                    break;
                case TuanziWorkMotionStyle.ShakeBrew:
                    ApplyShakeBrew(t, weight);
                    break;
                case TuanziWorkMotionStyle.CraftPolish:
                    ApplyCraftPolish(t, weight);
                    break;
                case TuanziWorkMotionStyle.ClerkWave:
                    ApplyClerkWave(t, weight);
                    break;
                case TuanziWorkMotionStyle.ResearchObserve:
                    ApplyResearchObserve(t, weight);
                    break;
                case TuanziWorkMotionStyle.CheerPlay:
                    ApplyCheerPlay(t, weight);
                    break;
            }
        }

        // 1. HammerStrike: Asymmetric right-handed windup & snappy forward strike + squash impact!
        private void ApplyHammerStrike(float t, float w)
        {
            float cycle = (t * 1.15f) % 1f;
            float raise = cycle < 0.48f ? Mathf.SmoothStep(0f, 1f, cycle / 0.48f)
                : (cycle < 0.66f ? 1f - Mathf.SmoothStep(0f, 1f, (cycle - 0.48f) / 0.18f) : 0f);
            float impact = cycle < 0.48f ? 0f
                : (cycle < 0.66f ? Mathf.SmoothStep(0f, 1f, (cycle - 0.48f) / 0.18f)
                : Mathf.SmoothStep(1f, 0f, (cycle - 0.66f) / 0.34f));

            float dy = 0.028f * raise - 0.032f * impact;
            float sq = 1f - 0.10f * impact + 0.06f * raise;
            float yaw = 18f * raise - 20f * impact;
            float pitch = -10f * raise + 14f * impact;

            ApplyBone(_pelvis, w, new Vector3(0f, dy, 0f), new Vector3(pitch * 0.5f, yaw * 0.5f, 0f), SquashScale(sq));
            ApplyBone(_spine, w, Vector3.zero, new Vector3(pitch * 0.5f, yaw * 0.6f, 0f), Vector3.one);
            ApplyBone(_head, w, Vector3.zero, new Vector3(-6f * raise + 4f * impact, -yaw * 0.3f, -6f * raise + 5f * impact), Vector3.one);

            // Right hand winds high-outward then swings sharply forward-down; left braces forward!
            ApplyArm(_armUpperR, _armLowerR, _sideSignR, w, liftUpDeg: 18f + 42f * raise - 22f * impact, swingForwardDeg: 28f + 44f * impact, elbowBendDeg: 16f);
            ApplyArm(_armUpperL, _armLowerL, _sideSignL, w, liftUpDeg: 14f + 16f * raise, swingForwardDeg: 34f + 12f * impact, elbowBendDeg: 12f);

            ApplyBone(_legUpperL, w, Vector3.zero, new Vector3(-pitch * 0.35f, 0f, 6f), Vector3.one);
            ApplyBone(_legUpperR, w, Vector3.zero, new Vector3(-pitch * 0.35f, 0f, -6f), Vector3.one);
            ApplySprout(w, -20f * raise + 28f * impact, 12f * impact, 14f * impact);
        }

        // 2. KneadBake: Rhythmic alternating left/right kneading & tossing with cozy side-to-side sway!
        private void ApplyKneadBake(float t, float w)
        {
            float a = t * 5.2f;
            float s = Mathf.Sin(a);
            float c = Mathf.Cos(a);
            float s2 = Mathf.Sin(a * 2f);

            float dy = -0.010f + 0.014f * Mathf.Abs(c);
            float sq = 0.95f + 0.05f * Mathf.Abs(c);

            ApplyBone(_pelvis, w, new Vector3(0.018f * s, dy, 0f), new Vector3(5f, 14f * s, -8f * s), SquashScale(sq));
            ApplyBone(_spine, w, Vector3.zero, new Vector3(6f + 4f * s2, 12f * s, 6f * s), Vector3.one);
            ApplyBone(_head, w, Vector3.zero, new Vector3(3f + 4f * s2, -8f * s, 10f * s), Vector3.one);

            // Both arms reach cleanly forward in front of tummy, pumping in opposite phase!
            float pushL = Mathf.Clamp01(0.5f + 0.5f * s);
            float pushR = 1f - pushL;
            ApplyArm(_armUpperL, _armLowerL, _sideSignL, w, liftUpDeg: 14f + 30f * (1f - pushL), swingForwardDeg: 44f + 26f * pushL, elbowBendDeg: 16f);
            ApplyArm(_armUpperR, _armLowerR, _sideSignR, w, liftUpDeg: 14f + 30f * (1f - pushR), swingForwardDeg: 44f + 26f * pushR, elbowBendDeg: 16f);

            ApplyBone(_legUpperL, w, Vector3.zero, new Vector3(-6f, 0f, 5f), Vector3.one);
            ApplyBone(_legUpperR, w, Vector3.zero, new Vector3(-6f, 0f, -5f), Vector3.one);
            ApplySprout(w, 8f + 12f * s2, 0f, 16f * s);
        }

        // 3. HoeHarvest: Rhythmic forward farm-scoop -> cheerful upright harvest lift & hop!
        private void ApplyHoeHarvest(float t, float w)
        {
            float a = t * 3.1f;
            float s = Mathf.Sin(a);
            float down = Mathf.Clamp01((s + 0.35f) / 1.35f);
            float lift = Mathf.Clamp01((-s - 0.1f) / 0.9f);

            float dy = -0.024f * down + 0.036f * lift;
            float sq = 1f - 0.07f * down + 0.07f * lift;

            // Keep head counter-pitched so adorable face remains readable even on the down-scoop!
            ApplyBone(_pelvis, w, new Vector3(0f, dy, 0.015f * down), new Vector3(14f * down - 6f * lift, 8f * Mathf.Sin(a * 0.5f), 0f), SquashScale(sq));
            ApplyBone(_spine, w, Vector3.zero, new Vector3(16f * down - 8f * lift, 0f, 0f), Vector3.one);
            ApplyBone(_head, w, Vector3.zero, new Vector3(-12f * down - 6f * lift, 0f, 8f * Mathf.Sin(a * 0.5f)), Vector3.one);

            ApplyArm(_armUpperL, _armLowerL, _sideSignL, w, liftUpDeg: -8f * down + 48f * lift, swingForwardDeg: 58f * down + 42f * lift, elbowBendDeg: 14f);
            ApplyArm(_armUpperR, _armLowerR, _sideSignR, w, liftUpDeg: -8f * down + 48f * lift, swingForwardDeg: 58f * down + 42f * lift, elbowBendDeg: 14f);

            ApplyBone(_legUpperL, w, Vector3.zero, new Vector3(-14f * down + 10f * lift, 0f, 6f), Vector3.one);
            ApplyBone(_legUpperR, w, Vector3.zero, new Vector3(-14f * down + 10f * lift, 0f, -6f), Vector3.one);
            ApplySprout(w, 22f * down - 18f * lift, 0f, 14f * Mathf.Sin(a * 0.5f));
        }

        // 4. ShakeBrew: High-energy milk-tea / coffee shaker dance with playful hip wiggle!
        private void ApplyShakeBrew(float t, float w)
        {
            float shake = Mathf.Sin(t * 17.5f);
            float groove = Mathf.Sin(t * 4.4f);
            float grooveCos = Mathf.Cos(t * 4.4f);

            float dy = 0.022f * Mathf.Abs(groove) + 0.012f * shake;
            float sq = 1f + 0.06f * shake;

            ApplyBone(_pelvis, w, new Vector3(0.020f * groove, dy, 0f), new Vector3(-4f, 18f * groove, -12f * groove), SquashScale(sq));
            ApplyBone(_spine, w, Vector3.zero, new Vector3(-4f + 5f * shake, -8f * groove, 10f * groove), Vector3.one);
            ApplyBone(_head, w, Vector3.zero, new Vector3(-4f + 5f * shake, 8f * groove, 16f * groove), Vector3.one);

            // Both arms held forward in front of tummy/cheeks shaking rapidly in opposite phase!
            ApplyArm(_armUpperL, _armLowerL, _sideSignL, w, liftUpDeg: 32f + 18f * shake, swingForwardDeg: 52f, elbowBendDeg: 20f);
            ApplyArm(_armUpperR, _armLowerR, _sideSignR, w, liftUpDeg: 32f - 18f * shake, swingForwardDeg: 52f, elbowBendDeg: 20f);

            ApplyBone(_legUpperL, w, Vector3.zero, new Vector3(10f * grooveCos, 0f, 6f), Vector3.one);
            ApplyBone(_legUpperR, w, Vector3.zero, new Vector3(-10f * grooveCos, 0f, -6f), Vector3.one);
            ApplySprout(w, 14f * shake, 10f * groove, 20f * groove);
        }

        // 5. CraftPolish: Left arm holds workpiece forward, right arm makes delicate crafting strokes, head tilts curiously!
        private void ApplyCraftPolish(float t, float w)
        {
            float stroke = Mathf.Sin(t * 6.8f);
            float strokeC = Mathf.Cos(t * 6.8f);
            float inspect = Mathf.Sin(t * 1.9f);

            float dy = -0.008f + 0.008f * Mathf.Abs(inspect);
            ApplyBone(_pelvis, w, new Vector3(0f, dy, 0f), new Vector3(4f, 12f * inspect, 0f), Vector3.one);
            ApplyBone(_spine, w, Vector3.zero, new Vector3(6f, -8f + 8f * inspect, 6f * inspect), Vector3.one);
            ApplyBone(_head, w, Vector3.zero, new Vector3(4f + 4f * strokeC, 10f * inspect, 18f * inspect), Vector3.one);

            ApplyArm(_armUpperL, _armLowerL, _sideSignL, w, liftUpDeg: 24f, swingForwardDeg: 56f, elbowBendDeg: 18f);
            ApplyArm(_armUpperR, _armLowerR, _sideSignR, w, liftUpDeg: 28f + 18f * strokeC, swingForwardDeg: 48f + 22f * stroke, elbowBendDeg: 16f);

            ApplySprout(w, 10f + 5f * strokeC, 0f, 18f * inspect);
        }

        // 6. ClerkWave: Cheerful wide-out waving right arm welcoming customers + bouncy greeting!
        private void ApplyClerkWave(float t, float w)
        {
            float wave = Mathf.Sin(t * 8.4f);
            float bounce = Mathf.Abs(Mathf.Sin(t * 4.2f));
            float sway = Mathf.Sin(t * 2.1f);

            float dy = 0.030f * bounce;
            float sq = 0.94f + 0.10f * bounce;

            ApplyBone(_pelvis, w, new Vector3(0.014f * sway, dy, 0f), new Vector3(-4f * bounce, 14f * sway, -8f * sway), SquashScale(sq));
            ApplyBone(_spine, w, Vector3.zero, new Vector3(-4f * bounce, 8f * sway, 6f * sway), Vector3.one);
            ApplyBone(_head, w, Vector3.zero, new Vector3(-5f * bounce, -6f * sway, 14f * sway), Vector3.one);

            // Right arm raised out-and-forward (44°..58° clears cheek completely!) waving cheerfully!
            ApplyArm(_armUpperR, _armLowerR, _sideSignR, w, liftUpDeg: 46f + 14f * wave, swingForwardDeg: 38f + 18f * wave, elbowBendDeg: 10f);
            ApplyArm(_armUpperL, _armLowerL, _sideSignL, w, liftUpDeg: 16f + 12f * bounce, swingForwardDeg: 18f, elbowBendDeg: 10f);

            ApplyBone(_legUpperL, w, Vector3.zero, new Vector3(12f * bounce, 0f, 5f), Vector3.one);
            ApplyBone(_legUpperR, w, Vector3.zero, new Vector3(12f * bounce, 0f, -5f), Vector3.one);
            ApplySprout(w, -10f * bounce, 0f, 20f * wave);
        }

        // 7. ResearchObserve: Thoughtful beaker inspection -> periodic "Eureka!" joyful double-arm jump!
        private void ApplyResearchObserve(float t, float w)
        {
            float cycle = (t * 0.42f) % 1f;
            bool eureka = cycle > 0.70f;
            float eurekaT = eureka ? Mathf.Sin(((cycle - 0.70f) / 0.30f) * Mathf.PI) : 0f;
            float nod = Mathf.Sin(t * 4.8f);
            float ponder = Mathf.Sin(t * 2.0f);

            float dy = 0.048f * eurekaT;
            float sq = 1f + 0.10f * eurekaT;

            ApplyBone(_pelvis, w, new Vector3(0f, dy, 0f), new Vector3(-6f * eurekaT, 12f * ponder * (1f - eurekaT), 0f), SquashScale(sq));
            ApplyBone(_spine, w, Vector3.zero, new Vector3(4f * (1f - eurekaT) - 7f * eurekaT, 0f, 6f * ponder), Vector3.one);
            ApplyBone(_head, w, Vector3.zero, new Vector3((6f + 8f * nod) * (1f - eurekaT) - 10f * eurekaT, 12f * ponder, 16f * ponder * (1f - eurekaT)), Vector3.one);

            // Inspect beaker forward -> on eureka, BOTH arms pop wide out-and-up to 56°!
            ApplyArm(_armUpperR, _armLowerR, _sideSignR, w, liftUpDeg: 38f + 18f * eurekaT + 6f * nod, swingForwardDeg: 52f * (1f - eurekaT) + 26f * eurekaT, elbowBendDeg: 14f * (1f - eurekaT));
            ApplyArm(_armUpperL, _armLowerL, _sideSignL, w, liftUpDeg: 14f + 42f * eurekaT, swingForwardDeg: 22f * (1f - eurekaT) + 26f * eurekaT, elbowBendDeg: 10f * (1f - eurekaT));

            ApplySprout(w, 14f * nod * (1f - eurekaT) - 22f * eurekaT, 0f, 18f * ponder);
        }

        // 8. CheerPlay: Super joyful alternating wide arm-pumps + bouncy hop dance!
        private void ApplyCheerPlay(float t, float w)
        {
            float a = t * 5.6f;
            float s = Mathf.Sin(a);
            float hop = Mathf.Abs(s);

            float dy = 0.046f * hop;
            float sq = 0.93f + 0.13f * hop;

            ApplyBone(_pelvis, w, new Vector3(0.022f * s, dy, 0f), new Vector3(-6f * hop, 18f * s, -12f * s), SquashScale(sq));
            ApplyBone(_spine, w, Vector3.zero, new Vector3(-5f * hop, 10f * s, 9f * s), Vector3.one);
            ApplyBone(_head, w, Vector3.zero, new Vector3(-8f * hop, -6f * s, 16f * s), Vector3.one);

            float pumpL = Mathf.Clamp01(0.5f + 0.5f * s);
            float pumpR = 1f - pumpL;
            ApplyArm(_armUpperL, _armLowerL, _sideSignL, w, liftUpDeg: 22f + 38f * pumpL, swingForwardDeg: 30f + 16f * pumpL, elbowBendDeg: 8f);
            ApplyArm(_armUpperR, _armLowerR, _sideSignR, w, liftUpDeg: 22f + 38f * pumpR, swingForwardDeg: 30f + 16f * pumpR, elbowBendDeg: 8f);

            ApplyBone(_legUpperL, w, Vector3.zero, new Vector3(18f * pumpL - 8f * pumpR, 0f, 6f), Vector3.one);
            ApplyBone(_legUpperR, w, Vector3.zero, new Vector3(18f * pumpR - 8f * pumpL, 0f, -6f), Vector3.one);
            ApplySprout(w, -16f * hop, 12f * s, 22f * s);
        }

        // Cute periodic mini-flourish during long work sessions (happy stretch-hop / proud nod)
        private void ApplyMiniFlourish(float u, float w)
        {
            float env = Mathf.Sin(u * Mathf.PI);
            if (_flourishVariant == 0)
            {
                ApplyBone(_pelvis, w, new Vector3(0f, 0.046f * env, 0f), new Vector3(-6f * env, 0f, 0f), SquashScale(1f + 0.11f * env));
                ApplyBone(_spine, w, Vector3.zero, new Vector3(-8f * env, 0f, 0f), Vector3.one);
                ApplyBone(_head, w, Vector3.zero, new Vector3(-10f * env, 0f, 12f * Mathf.Sin(u * Mathf.PI * 2f)), Vector3.one);
                ApplyArm(_armUpperL, _armLowerL, _sideSignL, w, liftUpDeg: 56f * env, swingForwardDeg: 24f, elbowBendDeg: 6f);
                ApplyArm(_armUpperR, _armLowerR, _sideSignR, w, liftUpDeg: 56f * env, swingForwardDeg: 24f, elbowBendDeg: 6f);
                ApplySprout(w, -20f * env, 0f, 22f * Mathf.Sin(u * Mathf.PI * 2f));
            }
            else
            {
                float look = Mathf.Sin(u * Mathf.PI * 2f);
                float nod = Mathf.Sin(u * Mathf.PI * 3f);
                ApplyBone(_pelvis, w, new Vector3(0f, 0.014f * env, 0f), new Vector3(0f, 14f * look, 0f), Vector3.one);
                ApplyBone(_spine, w, Vector3.zero, new Vector3(3f * nod, 10f * look, 0f), Vector3.one);
                ApplyBone(_head, w, Vector3.zero, new Vector3(10f * nod, 22f * look, 12f * look), Vector3.one);
                ApplyArm(_armUpperL, _armLowerL, _sideSignL, w, liftUpDeg: 24f, swingForwardDeg: 28f, elbowBendDeg: 14f);
                ApplyArm(_armUpperR, _armLowerR, _sideSignR, w, liftUpDeg: 24f, swingForwardDeg: 28f, elbowBendDeg: 14f);
                ApplySprout(w, 12f * nod, 14f * look, 18f * look);
            }
        }

        /// <summary>
        /// Rotates an arm cleanly in character space using its detected <paramref name="sideSign"/>:
        /// positive <paramref name="liftUpDeg"/> ALWAYS lifts upward toward +Y;
        /// positive <paramref name="swingForwardDeg"/> ALWAYS reaches forward toward +Z (in front of face/tummy).
        /// </summary>
        private void ApplyArm(BoneSlot upper, BoneSlot lower, float sideSign, float w, float liftUpDeg, float swingForwardDeg, float elbowBendDeg)
        {
            // First lift around +Z (roll), then swing forward around +Y (yaw): Quaternion.Euler(0, yaw, roll) applies Z then Y!
            float yawY = -sideSign * swingForwardDeg;
            float rollZ = sideSign * liftUpDeg;
            ApplyBone(upper, w, Vector3.zero, new Vector3(0f, yawY, rollZ), Vector3.one);
            if (lower.Valid)
            {
                ApplyBone(lower, w, Vector3.zero, new Vector3(0f, -sideSign * elbowBendDeg, sideSign * (elbowBendDeg * 0.35f)), Vector3.one);
            }
        }

        private void ApplySprout(float w, float pitch, float yaw, float roll)
        {
            ApplyBone(_sproutBase, w, Vector3.zero, new Vector3(pitch, yaw, roll), Vector3.one);
            ApplyBone(_leafL, w, Vector3.zero, new Vector3(pitch * 0.35f, 0f, roll * 0.6f + 8f), Vector3.one);
            ApplyBone(_leafR, w, Vector3.zero, new Vector3(pitch * 0.35f, 0f, roll * 0.6f - 8f), Vector3.one);
        }

        private void ApplyBone(BoneSlot slot, float weight, Vector3 charPosOffset, Vector3 charEulerDeg, Vector3 scaleMul)
        {
            if (!slot.Valid || slot.Transform.parent == null) return;

            Transform bone = slot.Transform;
            Transform parent = bone.parent;

            Quaternion charDelta = Quaternion.Euler(charEulerDeg);
            Quaternion parentToChar = Quaternion.Inverse(parent.rotation) * transform.rotation;
            Quaternion boneSpaceDelta = parentToChar * charDelta * Quaternion.Inverse(parentToChar);
            Quaternion targetLocalRot = boneSpaceDelta * slot.RestLocalRot;
            bone.localRotation = Quaternion.Slerp(bone.localRotation, targetLocalRot, weight);

            if (charPosOffset.sqrMagnitude > 1e-8f)
            {
                Vector3 localOffset = parent.InverseTransformVector(transform.TransformDirection(charPosOffset));
                Vector3 targetLocalPos = slot.RestLocalPos + localOffset;
                bone.localPosition = Vector3.Lerp(bone.localPosition, targetLocalPos, weight);
            }

            if (scaleMul != Vector3.one)
            {
                Vector3 targetScale = Vector3.Scale(slot.RestLocalScale, scaleMul);
                bone.localScale = Vector3.Lerp(bone.localScale, targetScale, weight);
            }
        }

        private static Vector3 SquashScale(float yScale)
        {
            float clampedY = Mathf.Clamp(yScale, 0.86f, 1.14f);
            float xz = 1f / Mathf.Sqrt(clampedY);
            return new Vector3(xz, clampedY, xz);
        }

        private static BoneSlot CaptureBone(Transform t)
        {
            return new BoneSlot
            {
                Transform = t,
                RestLocalPos = t.localPosition,
                RestLocalRot = t.localRotation,
                RestLocalScale = t.localScale
            };
        }
    }
}
