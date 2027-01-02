using System;
using TuanTuanTown.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace TuanTuanTown.TuanziVisual
{
    /// <summary>
    /// Twenty distinct, readable 3D work &amp; indoor rest animation styles tailored to Tuanzi workplaces,
    /// interior Pack4 workstations, and professions. Layered smoothly on the Tuanzi skeleton in
    /// LateUpdate so base Animator state compatibility stays 100% intact.
    /// Numeric values 0..12 are preserved for serialization &amp; regression test compatibility.
    /// </summary>
    public enum TuanziWorkMotionStyle
    {
        HammerStrike = 0,     // 伐木锯木/劈木：高举劈砍 -> 往复双臂锯木 -> 扛木摇摆
        KneadBake = 1,        // 面包案台：双臂交替揉面 -> 擀面杖前推压平 -> 抖面粉欢呼
        HoeHarvest = 2,       // 麦田农民收割：深弯腰挥镰横扫 -> 抱拢捆束麦穗 -> 高举擦汗
        ShakeBrew = 3,        // 奶茶店摇摇杯：高举双臂蹦迪摇晃 -> 顺滑推杯 -> 开心小跳
        CraftPolish = 4,      // 工艺坊：精准三连敲打 -> 细腻画圈打磨 -> 歪头端详成品
        ClerkWave = 5,        // 柜台/镇长广场：热情挥手招揽 -> 摇铃/递货 -> 欢迎小跳
        ResearchObserve = 6,  // 研究院书桌：伏案速记 -> 举瓶摇晃端详 -> 灵光一现双臂雀跃
        CheerPlay = 7,        // 温泉/庆典：双臂交替高举欢呼 + 开心蹦跳
        QuarryMine = 8,       // 采石场矿脉：大开大合蓄力挥镐 -> 利落敲击回弹 -> 弯腰端详晶石
        TelescopePeer = 9,    // 研究院望远镜：前倾仰头观星+调焦 -> 转身兴奋速记 -> 发现小跳
        CozySleepBed = 10,    // 住宅床铺：蜷卧软床顶面（y>=0零穿模）+ 轻柔呼吸伸缩 Q 弹
        CottageLounge = 11,   // 住宅茶桌：悠闲轻摇 + 端杯品茶点头
        WarehouseCarry = 12,  // 仓库整理：深蹲搬箱转身堆垛 -> 托板逐列清点 -> 核对点头舒肩
        OvenBake = 13,        // 面包炉烘焙：长铲推炉 -> 弯腰温暖探炉 -> 端出金黄大面包高举
        CafePour = 14,        // 咖啡拉花手冲：左手稳托杯 + 右手高举画圈拉花 -> 轻嗅香气 -> 递杯
        OrchardPick = 15,     // 果园摘果：踮脚高举左右摘果 -> 弯腰轻放入篮 -> 满意点头
        RanchTend = 16,       // 牧场挤奶喂草：俯身双臂交替挤奶 -> 起身轻拍安抚 -> 扬草投喂
        ShopShelfSort = 17,   // 杂货铺理货：蹲箱取货踮脚摆上层 -> 双手横向理齐+扫视 -> 拍手开心
        WokCook = 18,         // 大食堂颠锅炒菜：单手高频率颠锅 + 另手撒料 -> 舀汤品尝 -> 满意点头
        EatSnack = 20,
        ArcadeOperate = 19    // 抓娃娃机微操：前倾双手游标微调 -> 猛拍落爪大按钮 -> 踮脚紧盯期待
    }

    /// <summary>
    /// Six unmistakable procedural walking gait styles so every Tuanzi has its own lively walk posture &amp; rhythm.
    /// </summary>
    public enum TuanziWalkGaitStyle
    {
        BouncyHop = 0,     // 弹跳小跑
        WaddleDuck = 1,    // 摇摆企鹅步
        BriskHustle = 2,   // 急匆匆快步
        LeisureStroll = 3, // 悠闲散步
        MarchProud = 4,    // 昂首正步
        TiptoeSneak = 5    // 踮脚小碎步
    }

    /// <summary>
    /// Procedural skeletal work-motion &amp; individualized locomotion-gait layer attached automatically by
    /// <see cref="TuanziVisualFacade"/>. Dynamically detects each arm's character-space side (+X / -X),
    /// drives 20 multi-phase profession choreographies, 6 distinct walk gaits (+ tired waddle blend),
    /// secondary held-prop follow-through, synchronized Q-bounce BlendShapes, tight anti-clipping pelvis
    /// clamping (x ∈ [-0.045, +0.045], y >= 0, z ∈ [-0.045, +0.055]), and zero-GC pooled micro-bursts.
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

        private const float BlendInRate = 6.5f;
        private const float BlendOutRate = 8.0f;
        private const float GaitBlendInRate = 7.5f;
        private const float GaitBlendOutRate = 9.0f;
        private const float FlourishDuration = 0.92f;
        private const float BurstMinCooldown = 0.85f;
        private const float MaxPelvisLateralOffset = 0.045f;
        private const float MinPelvisForwardOffset = -0.045f;
        private const float MaxPelvisForwardOffset = 0.055f;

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
        private BoneSlot _socketHandR;
        private BoneSlot _socketHandL;

        private TuanziExpressionController _expressionController;
        private float _sideSignL = 1f;
        private float _sideSignR = -1f;
        private bool _bonesBound;

        // Work / station motion state
        private bool _isWorking;
        private TuanziWorkMotionStyle _style = TuanziWorkMotionStyle.HammerStrike;
        private WorkStationKind _stationKind = WorkStationKind.GenericIndoor;
        private bool _hasStationKind;
        private bool _hasPropAnchor;
        private Vector3 _propAnchorWorldPos;
        private float _blendWeight;
        public bool Seated { get; set; }
        public float MealSeconds { get; set; }
        private float _phase;
        private float _speedMultiplier = 1f;
        private float _flourishCooldown = 7.5f;
        private float _flourishRemaining;
        private int _flourishVariant;

        // Individualized locomotion gait state
        private TuanziWalkGaitStyle _walkGaitStyle = TuanziWalkGaitStyle.BouncyHop;
        private bool _locomotionMoving;
        private bool _locomotionTired;
        private float _locomotionActualSpeed;
        private float _locomotionReferenceSpeed = 2.35f;
        private float _locomotionBlendWeight;
        private float _locomotionTiredWeight;
        private float _locomotionPhase;

        // Beat particle burst gating (zero-GC)
        private int _lastBeatCycle = -1;
        private float _burstCooldown;

        // BlendShape Q-bounce drive tracking
        private bool _appliedWorkDeform;

        // Additive work-pose offset & indoor doorway step-hop accent
        private Vector3 _additivePosOffset;
        private Vector3 _additiveEulerOffset;
        private bool _hasAdditiveOffset;
        private bool _indoorWalkStepActive;
        private float _indoorWalkStepPhase;
        private float _indoorWalkStepWeight;
        private bool _doorOpenActive;
        private float _doorOpenProgress;
        private float _doorOpenWeight;
        private bool _hasDoorHandleWorldPos;
        private Vector3 _doorHandleWorldPos;
        private bool _doorPushPreferLeft;
        private bool _hasDoorPushArmPreference;
        private bool _isDoorPullOutward;
        private bool _doorArmLocked;
        private bool _doorArmLockedLeft;
        private float _sleepRollEase;
        private float _firstPersonMotionComfortScale = 1f;
        private float _idlePhase;

        public bool IsWorkingMotionActive => _isWorking;
        public TuanziWorkMotionStyle CurrentStyle => _style;
        public WorkStationKind CurrentStationKind => _stationKind;
        public TuanziWalkGaitStyle WalkGaitStyle => _walkGaitStyle;
        public float BlendWeight => _blendWeight;
        public float LocomotionBlendWeight => _locomotionBlendWeight;
        public float CurrentWorkPhase => _phase;
        public float CurrentLocomotionPhase => _locomotionPhase;
        public float IdlePhase => _idlePhase;
        public bool IsLocomotionMoving => _locomotionMoving;
        public bool IsLocomotionTired => _locomotionTired;
        public float LocomotionSpeedRatio => Mathf.Clamp(_locomotionActualSpeed / Mathf.Max(0.5f, _locomotionReferenceSpeed), 0.55f, 1.85f);
        public bool IsDoorOpening => _doorOpenActive;
        public float DoorOpenProgress => _doorOpenProgress;
        public bool HasDoorHandleWorldPos => _hasDoorHandleWorldPos;
        public Vector3 DoorHandleWorldPos => _doorHandleWorldPos;
        public bool DoorPushPreferLeft => _doorArmLocked ? _doorArmLockedLeft : _doorPushPreferLeft;
        public bool HasDoorPushArmPreference => _hasDoorPushArmPreference || _doorArmLocked;
        public bool IsDoorPullOutward => _isDoorPullOutward;
        public const float DoorTelekineticMaxDistance = 0.85f;
        public const float DoorTelekineticMaxVerticalDelta = 0.72f;

        public bool IsThirdPersonDoorTelekineticReady
        {
            get
            {
                if (!_doorOpenActive || !_hasDoorHandleWorldPos || _doorOpenWeight < 0.45f || _doorOpenProgress < 0.25f)
                    return false;

                Vector3 flatToHandle = Vector3.ProjectOnPlane(_doorHandleWorldPos - transform.position, Vector3.up);
                if (flatToHandle.sqrMagnitude < 1e-6f ||
                    Vector3.Dot(transform.forward, flatToHandle.normalized) < 0.45f)
                    return false;

                BoneSlot paw = DoorPushPreferLeft ? _socketHandL : _socketHandR;
                if (!paw.Valid) return false;

                Vector3 pawPos = paw.Transform.position;
                if (Mathf.Abs(_doorHandleWorldPos.y - pawPos.y) > DoorTelekineticMaxVerticalDelta)
                    return false;

                return Vector3.Distance(pawPos, _doorHandleWorldPos) <= DoorTelekineticMaxDistance;
            }
        }

        public float ThirdPersonDoorHandToHandleDistance
        {
            get
            {
                if (!_doorOpenActive || !_hasDoorHandleWorldPos)
                    return float.PositiveInfinity;

                BoneSlot paw = DoorPushPreferLeft ? _socketHandL : _socketHandR;
                if (!paw.Valid) return float.PositiveInfinity;
                return Vector3.Distance(paw.Transform.position, _doorHandleWorldPos);
            }
        }
        public bool HasPropAnchorWorldPos => _hasPropAnchor;
        public Vector3 PropAnchorWorldPos => _propAnchorWorldPos;
        public float FirstPersonMotionComfortScale
        {
            get => _firstPersonMotionComfortScale;
            set => _firstPersonMotionComfortScale = Mathf.Clamp(value, 0f, 1.5f);
        }
        public bool IsIndoorWalkStepping => _indoorWalkStepActive;
        public float IndoorWalkStepPhase => _indoorWalkStepPhase;

        // Exposed bone pivots for external inspection/compositing
        public Transform PelvisPivot => _pelvis.Transform;
        public Transform SpinePivot => _spine.Transform;
        public Transform HeadPivot => _head.Transform;
        public Transform ArmUpperLPivot => _armUpperL.Transform;
        public Transform ArmUpperRPivot => _armUpperR.Transform;
        public Transform HandRPropPivot => _socketHandR.Transform;
        public Transform HandLPropPivot => _socketHandL.Transform;

        private void Awake()
        {
            EnsureBonesBound();
            int seed = Mathf.Abs(GetInstanceID());
            _phase = (seed % 997) * 0.017f;
            _idlePhase = _phase;
            _locomotionPhase = (seed % 360) * 0.01745f;
            _walkGaitStyle = (TuanziWalkGaitStyle)(seed % 6);
            _flourishCooldown = 6.5f + (seed % 41) * 0.09f;
            _flourishVariant = seed % 2;
        }

        private void OnDisable()
        {
            ClearAppliedWorkDeform();
        }

        /// <summary>Caches rest-pose bone and prop-socket transforms from the Tuanzi armature.</summary>
        public void EnsureBonesBound()
        {
            if (_bonesBound) return;

            if (_expressionController == null)
            {
                _expressionController = GetComponent<TuanziExpressionController>();
            }

            Transform[] all = GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < all.Length; i++)
            {
                Transform t = all[i];
                switch (t.name)
                {
                    case "Pelvis":        _pelvis = CaptureBone(t); break;
                    case "Spine":         _spine = CaptureBone(t); break;
                    case "Head":          _head = CaptureBone(t); break;
                    case "Arm_Upper.L":   _armUpperL = CaptureBone(t); break;
                    case "Arm_Lower.L":   _armLowerL = CaptureBone(t); break;
                    case "Arm_Upper.R":   _armUpperR = CaptureBone(t); break;
                    case "Arm_Lower.R":   _armLowerR = CaptureBone(t); break;
                    case "Leg_Upper.L":   _legUpperL = CaptureBone(t); break;
                    case "Leg_Upper.R":   _legUpperR = CaptureBone(t); break;
                    case "Sprout_Base":   _sproutBase = CaptureBone(t); break;
                    case "Leaf_L":        _leafL = CaptureBone(t); break;
                    case "Leaf_R":        _leafR = CaptureBone(t); break;
                    case "Socket_Hand_R": _socketHandR = CaptureBone(t); break;
                    case "Socket_Hand_L": _socketHandL = CaptureBone(t); break;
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

        /// <summary>Maps an interior <see cref="WorkStationKind"/> to its richest signature work motion style.</summary>
        public static TuanziWorkMotionStyle ResolveStyleForWorkStation(
            WorkStationKind stationKind,
            TuanziWorkMotionStyle fallbackStyle = TuanziWorkMotionStyle.HammerStrike)
        {
            switch (stationKind)
            {
                case WorkStationKind.BakeryOven:
                    return TuanziWorkMotionStyle.OvenBake;
                case WorkStationKind.BakeryCounter:
                    return TuanziWorkMotionStyle.KneadBake;
                case WorkStationKind.CafeEspresso:
                    return TuanziWorkMotionStyle.CafePour;
                case WorkStationKind.LumberSawbuck:
                    return TuanziWorkMotionStyle.HammerStrike;
                case WorkStationKind.QuarryOreVein:
                    return TuanziWorkMotionStyle.QuarryMine;
                case WorkStationKind.FarmFurrow:
                    return TuanziWorkMotionStyle.HoeHarvest;
                case WorkStationKind.OrchardTree:
                    return TuanziWorkMotionStyle.OrchardPick;
                case WorkStationKind.RanchPen:
                    return TuanziWorkMotionStyle.RanchTend;
                case WorkStationKind.CraftBench:
                    return TuanziWorkMotionStyle.CraftPolish;
                case WorkStationKind.ResearchTelescope:
                    return TuanziWorkMotionStyle.TelescopePeer;
                case WorkStationKind.ResearchDesk:
                    return TuanziWorkMotionStyle.ResearchObserve;
                case WorkStationKind.ShopCounter:
                case WorkStationKind.PlazaBell:
                    return TuanziWorkMotionStyle.ClerkWave;
                case WorkStationKind.WarehouseCrates:
                    return TuanziWorkMotionStyle.WarehouseCarry;
                case WorkStationKind.OnsenTub:
                    return TuanziWorkMotionStyle.CheerPlay;
                case WorkStationKind.CottageBed:
                    return TuanziWorkMotionStyle.CozySleepBed;
                case WorkStationKind.CottageTable:
                    return TuanziWorkMotionStyle.CottageLounge;
                case WorkStationKind.ShopShelfSort:
                    return TuanziWorkMotionStyle.ShopShelfSort;
                case WorkStationKind.CanteenWok:
                    return TuanziWorkMotionStyle.WokCook;
                case WorkStationKind.MilkTeaShaker:
                    return TuanziWorkMotionStyle.ShakeBrew;
                case WorkStationKind.ArcadeCabinet:
                    return TuanziWorkMotionStyle.ArcadeOperate;
                case WorkStationKind.GenericIndoor:
                default:
                    return fallbackStyle;
            }
        }

        /// <summary>Configures this Tuanzi's individualized walking gait style and optional starting phase offset.</summary>
        public void SetWalkGaitStyle(TuanziWalkGaitStyle gait, float phaseOffset = -1f)
        {
            _walkGaitStyle = gait;
            if (phaseOffset >= 0f)
            {
                _locomotionPhase = phaseOffset;
            }
        }

        /// <summary>Updates the individualized procedural locomotion gait layer for walking Tuanzis (zero GC).</summary>
        public void SetLocomotionMotion(bool isMoving, float actualSpeed, float referenceSpeed, bool isTired)
        {
            EnsureBonesBound();
            _locomotionMoving = isMoving && actualSpeed > 0.04f;
            _locomotionActualSpeed = Mathf.Max(0f, actualSpeed);
            _locomotionReferenceSpeed = Mathf.Max(0.5f, referenceSpeed);
            _locomotionTired = isTired;
        }

        /// <summary>Activates or deactivates procedural work motion with smooth blend transitions.</summary>
        public void SetWorkMotion(bool active, TuanziWorkMotionStyle style, float speedMultiplier = 1f)
        {
            EnsureBonesBound();
            if (active && (!_isWorking || _style != style))
            {
                _style = style;
                _lastBeatCycle = -1;
            }
            _isWorking = active;
            _hasStationKind = false;
            _hasPropAnchor = false;
            _speedMultiplier = Mathf.Clamp(speedMultiplier, 0.5f, 2.5f);
            if (!active)
            {
                _flourishRemaining = 0f;
                ClearAppliedWorkDeform();
            }
        }

        /// <summary>
        /// Activates or deactivates station-aware procedural work/rest motion using a reserved
        /// <see cref="WorkStationKind"/> and optional world-space prop anchor for burst placement.
        /// </summary>
        public void SetWorkStationMotion(
            bool active,
            WorkStationKind stationKind,
            TuanziWorkMotionStyle fallbackStyle,
            float speedMultiplier = 1f,
            Vector3? propAnchorWorldPos = null)
        {
            EnsureBonesBound();
            TuanziWorkMotionStyle resolved = ResolveStyleForWorkStation(stationKind, fallbackStyle);
            if (active && (!_isWorking || _style != resolved || !_hasStationKind || _stationKind != stationKind))
            {
                _style = resolved;
                _stationKind = stationKind;
                _lastBeatCycle = -1;
            }
            _isWorking = active;
            _hasStationKind = active;
            _hasPropAnchor = active && propAnchorWorldPos.HasValue;
            if (propAnchorWorldPos.HasValue)
            {
                _propAnchorWorldPos = propAnchorWorldPos.Value;
            }
            _speedMultiplier = Mathf.Clamp(speedMultiplier, 0.5f, 2.5f);
            if (!active)
            {
                _flourishRemaining = 0f;
                ClearAppliedWorkDeform();
            }
        }

        /// <summary>Applies an additive character-space pelvis/upper-body offset layered on top of current pose.</summary>
        public void SetAdditiveWorkPoseOffset(Vector3 charPosOffset, Vector3 charEulerDeg)
        {
            _additivePosOffset = ClampPelvisCharOffset(charPosOffset);
            _additiveEulerOffset = charEulerDeg;
            _hasAdditiveOffset = _additivePosOffset.sqrMagnitude > 1e-8f || charEulerDeg.sqrMagnitude > 1e-6f;
        }

        /// <summary>Clears any additive character-space pose offset.</summary>
        public void ClearAdditiveWorkPoseOffset()
        {
            _additivePosOffset = Vector3.zero;
            _additiveEulerOffset = Vector3.zero;
            _hasAdditiveOffset = false;
        }

        /// <summary>Drives a charming lightweight step-hop &amp; sprout bob while walking through a doorway.</summary>
        public void SetIndoorWalkStep(bool active, float phaseSeconds)
        {
            _indoorWalkStepActive = active;
            if (active)
            {
                _indoorWalkStepPhase = phaseSeconds;
            }
        }

        /// <summary>
        /// Drives a locked-arm door push/pull gesture while opening an exterior door, optionally reaching toward its world handle.
        /// Locks the pushing/pulling arm side at interaction start so mid-swing handle motion or camera head-turns never flip arms (P0-06).
        /// </summary>
        public void SetDoorOpenMotion(
            bool active,
            float progress01,
            Vector3? doorHandleWorldPos = null,
            bool? preferLeftArm = null,
            bool isPullOutward = false)
        {
            bool startingInteraction = active && !_doorOpenActive;
            _doorOpenActive = active;
            if (!Application.isPlaying)
            {
                _doorOpenWeight = active ? 1f : 0f;
            }
            if (active)
            {
                _doorOpenProgress = Mathf.Clamp01(progress01);
                _isDoorPullOutward = isPullOutward;
                if (doorHandleWorldPos.HasValue)
                {
                    _doorHandleWorldPos = doorHandleWorldPos.Value;
                    _hasDoorHandleWorldPos = true;
                }
                else
                {
                    _hasDoorHandleWorldPos = false;
                }

                if (startingInteraction || !_doorArmLocked)
                {
                    if (preferLeftArm.HasValue)
                    {
                        _doorArmLockedLeft = preferLeftArm.Value;
                        _doorPushPreferLeft = preferLeftArm.Value;
                        _hasDoorPushArmPreference = true;
                        _doorArmLocked = true;
                    }
                    else if (doorHandleWorldPos.HasValue)
                    {
                        Vector3 bodyLocal = transform.InverseTransformPoint(doorHandleWorldPos.Value);
                        bool leftSide = bodyLocal.x < 0f;
                        _doorArmLockedLeft = leftSide;
                        _doorPushPreferLeft = leftSide;
                        _hasDoorPushArmPreference = true;
                        _doorArmLocked = true;
                    }
                    else
                    {
                        _doorArmLockedLeft = false;
                        _doorPushPreferLeft = false;
                        _hasDoorPushArmPreference = false;
                        _doorArmLocked = true;
                    }
                }

            }
            else
            {
                _hasDoorHandleWorldPos = false;
                // Preserve locked arm side & pull/push context during PlayMode exit blend (_doorOpenWeight > 0) so release never flips arms (P1-C).
                if (_doorOpenWeight <= 0.001f)
                {
                    ClearDoorArmLockContext();
                }
            }
        }

        private void ClearDoorArmLockContext()
        {
            _doorArmLocked = false;
            _doorArmLockedLeft = false;
            _hasDoorPushArmPreference = false;
            _doorPushPreferLeft = false;
            _isDoorPullOutward = false;
        }

        /// <summary>Immediately clears work &amp; gait motion weights (e.g. on grab interrupt) so Animator takes full control.</summary>
        public void StopImmediate()
        {
            _isWorking = false;
            _hasStationKind = false;
            _hasPropAnchor = false;
            _blendWeight = 0f;
            _sleepRollEase = 0f;
            _flourishRemaining = 0f;
            _locomotionMoving = false;
            _locomotionBlendWeight = 0f;
            _locomotionTiredWeight = 0f;
            _indoorWalkStepActive = false;
            _indoorWalkStepWeight = 0f;
            _doorOpenActive = false;
            _doorOpenProgress = 0f;
            _doorOpenWeight = 0f;
            _hasDoorHandleWorldPos = false;
            ClearDoorArmLockContext();
            ClearAdditiveWorkPoseOffset();
            RestorePropSocketsImmediate();
            ClearAppliedWorkDeform();
        }

        /// <summary>Deterministically applies a specific work pose at <paramref name="phaseSeconds"/> (used for previews &amp; tests).</summary>
        public void SampleWorkPoseImmediate(TuanziWorkMotionStyle style, float phaseSeconds)
        {
            EnsureBonesBound();
            if (!_bonesBound) return;
            _style = style;
            _isWorking = true;
            _hasStationKind = false;
            _blendWeight = 1f;
            _sleepRollEase = style == TuanziWorkMotionStyle.CozySleepBed ? 1f : 0f;
            _locomotionMoving = false;
            _locomotionBlendWeight = 0f;
            _indoorWalkStepActive = false;
            _indoorWalkStepWeight = 0f;
            _doorOpenActive = false;
            _doorOpenWeight = 0f;
            _hasDoorHandleWorldPos = false;
            ClearDoorArmLockContext();
            _phase = phaseSeconds;
            _flourishRemaining = 0f;
            ApplyCurrentWorkPose(1f, allowParticles: false);
        }

        /// <summary>Deterministically applies a station-specific pose at <paramref name="phaseSeconds"/> (used for previews &amp; tests).</summary>
        public void SampleStationPoseImmediate(WorkStationKind stationKind, float phaseSeconds, TuanziWorkMotionStyle fallbackStyle = TuanziWorkMotionStyle.HammerStrike)
        {
            EnsureBonesBound();
            if (!_bonesBound) return;
            _stationKind = stationKind;
            _hasStationKind = true;
            _style = ResolveStyleForWorkStation(stationKind, fallbackStyle);
            _isWorking = true;
            _blendWeight = 1f;
            _sleepRollEase = _style == TuanziWorkMotionStyle.CozySleepBed ? 1f : 0f;
            _locomotionMoving = false;
            _locomotionBlendWeight = 0f;
            _indoorWalkStepActive = false;
            _indoorWalkStepWeight = 0f;
            _doorOpenActive = false;
            _doorOpenWeight = 0f;
            _hasDoorHandleWorldPos = false;
            ClearDoorArmLockContext();
            _phase = phaseSeconds;
            _flourishRemaining = 0f;
            ApplyCurrentWorkPose(1f, allowParticles: false);
        }

        /// <summary>Deterministically applies a walking gait pose at <paramref name="phaseSeconds"/> (used for previews &amp; tests).</summary>
        public void SampleWalkGaitImmediate(TuanziWalkGaitStyle gait, float phaseSeconds, bool isTired = false)
        {
            EnsureBonesBound();
            if (!_bonesBound) return;
            _walkGaitStyle = gait;
            _isWorking = false;
            _blendWeight = 0f;
            _locomotionMoving = true;
            _locomotionTired = isTired;
            _locomotionBlendWeight = 1f;
            _locomotionTiredWeight = isTired ? 1f : 0f;
            _locomotionPhase = phaseSeconds;
            ApplyLocomotionGaitPose(phaseSeconds, 1f, _locomotionTiredWeight, isIndoorDoorway: false);
        }

        /// <summary>Advances procedural work/rest &amp; gait poses manually during EditMode automated verification loops.</summary>
        public void StepManualInEditMode(float dt)
        {
            if (Application.isPlaying || dt <= 0f) return;
            if (!_bonesBound) EnsureBonesBound();
            if (!_bonesBound) return;

            float clampedDt = Mathf.Min(dt, 0.05f);
            AdvanceBlendWeightsAndPhases(clampedDt, allowFlourishTimers: false);
            ApplyLayeredProceduralPose(allowParticles: false);
        }

        private void LateUpdate()
        {
            if (!_bonesBound) EnsureBonesBound();
            if (!_bonesBound) return;

            float dt = Application.isPlaying ? Mathf.Min(Time.deltaTime, 0.05f) : 0f;
            if (_burstCooldown > 0f && dt > 0f)
            {
                _burstCooldown = Mathf.Max(0f, _burstCooldown - dt);
            }

            if (dt > 0f)
            {
                AdvanceBlendWeightsAndPhases(dt, allowFlourishTimers: true);
            }

            ApplyLayeredProceduralPose(allowParticles: Application.isPlaying && _isWorking && _blendWeight > 0.65f);
        }

        public void StepEditModePhase(float dt)
        {
            if (!Application.isPlaying && dt > 0f)
            {
                AdvanceBlendWeightsAndPhases(dt, allowFlourishTimers: false);
            }
        }

        private void AdvanceBlendWeightsAndPhases(float dt, bool allowFlourishTimers)
        {
            float workTarget = _isWorking ? 1f : 0f;
            _blendWeight = Mathf.MoveTowards(_blendWeight, workTarget, dt * (_isWorking ? BlendInRate : BlendOutRate));

            float walkTarget = _indoorWalkStepActive ? 1f : 0f;
            _indoorWalkStepWeight = Mathf.MoveTowards(_indoorWalkStepWeight, walkTarget, dt * 10f);

            float doorTarget = _doorOpenActive ? 1f : 0f;
            _doorOpenWeight = Mathf.MoveTowards(_doorOpenWeight, doorTarget, dt * 12f);
            if (!_doorOpenActive && _doorOpenWeight <= 0.001f &&
                (_doorArmLocked || _hasDoorPushArmPreference || _doorPushPreferLeft || _isDoorPullOutward))
            {
                ClearDoorArmLockContext();
            }

            bool isSleeping = _isWorking && _style == TuanziWorkMotionStyle.CozySleepBed;
            _sleepRollEase = Mathf.MoveTowards(_sleepRollEase, isSleeping ? 1f : 0f, dt * (isSleeping ? 0.72f : 2.4f));

            bool wantGait = _locomotionMoving && !_isWorking;
            float gaitTarget = wantGait ? 1f : 0f;
            _locomotionBlendWeight = Mathf.MoveTowards(_locomotionBlendWeight, gaitTarget, dt * (wantGait ? GaitBlendInRate : GaitBlendOutRate));
            _locomotionTiredWeight = Mathf.MoveTowards(_locomotionTiredWeight, (_locomotionTired && wantGait) ? 1f : 0f, dt * 5f);

            if (_blendWeight > 0.001f)
            {
                _phase += dt * _speedMultiplier;
                if (allowFlourishTimers)
                {
                    bool allowFlourish = _isWorking &&
                                         _style != TuanziWorkMotionStyle.CozySleepBed &&
                                         _style != TuanziWorkMotionStyle.EatSnack &&
                                         _style != TuanziWorkMotionStyle.CottageLounge;
                    if (allowFlourish)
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
                                _flourishCooldown = 7.8f + Mathf.Abs(Mathf.Sin(_phase * 1.37f)) * 3.8f;
                                _flourishVariant = (_flourishVariant + 1) % 2;
                            }
                        }
                    }
                }
            }

            _idlePhase += dt;

            if (_locomotionBlendWeight > 0.001f)
            {
                float speedRatio = Mathf.Clamp(_locomotionActualSpeed / _locomotionReferenceSpeed, 0.55f, 1.85f);
                _locomotionPhase += dt * speedRatio;
            }
        }

        /// <summary>Returns the exact locomotion oscillation angle (radians) matching the third-person gait cadence (P1-01).</summary>
        public float GetWalkCycleAngle()
        {
            if (_indoorWalkStepActive) return _indoorWalkStepPhase * 11.5f;
            if (_locomotionTiredWeight > 0.5f) return _locomotionPhase * 5.2f;
            switch (_walkGaitStyle)
            {
                case TuanziWalkGaitStyle.BouncyHop: return _locomotionPhase * 8.4f;
                case TuanziWalkGaitStyle.WaddleDuck: return _locomotionPhase * 6.8f;
                case TuanziWalkGaitStyle.BriskHustle: return _locomotionPhase * 10.8f;
                case TuanziWalkGaitStyle.LeisureStroll: return _locomotionPhase * 5.6f;
                case TuanziWalkGaitStyle.MarchProud: return _locomotionPhase * 7.8f;
                case TuanziWalkGaitStyle.TiptoeSneak: return _locomotionPhase * 9.8f;
                default: return _locomotionPhase * 8.4f;
            }
        }

        private void ApplyLayeredProceduralPose(bool allowParticles)
        {
            if (_blendWeight > 0.001f)
            {
                ApplyCurrentWorkPose(_blendWeight, allowParticles);
            }
            else if (_locomotionBlendWeight > 0.001f)
            {
                float gaitScale = _indoorWalkStepActive ? 0.55f : 1.0f;
                ApplyLocomotionGaitPose(_locomotionPhase, _locomotionBlendWeight * gaitScale, _locomotionTiredWeight, _indoorWalkStepActive);
            }
            else if (_appliedWorkDeform)
            {
                ClearAppliedWorkDeform();
            }

            if (_indoorWalkStepWeight > 0.001f)
            {
                ApplyIndoorWalkStepAccent(_indoorWalkStepPhase, _indoorWalkStepWeight);
            }

            if (_doorOpenWeight > 0.001f)
            {
                ApplyDoorOpenPose(_doorOpenProgress, _doorOpenWeight);
            }

            if (_hasAdditiveOffset)
            {
                ApplyBoneAdditive(_pelvis, _additivePosOffset, _additiveEulerOffset);
            }
        }

        private void ApplyDoorOpenPose(float progress01, float w)
        {
            float p = Mathf.Clamp01(progress01);
            float push = Mathf.Sin(p * Mathf.PI);
            float hold = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(p * 1.4f));
            bool useLeft = DoorPushPreferLeft;
            float sideMirror = useLeft ? -1f : 1f; // +1 right arm, -1 left arm
            float pullSign = _isDoorPullOutward ? -1f : 1f;

            // Modest cute forward pelvis lean during door gesture (never stretches arms).
            float reachLean = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.03f, 0.22f, p)) *
                              (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.84f, 0.99f, p)));
            if (_hasDoorHandleWorldPos && reachLean > 0.001f)
            {
                Vector3 flatHandle = _doorHandleWorldPos - transform.position;
                flatHandle.y = 0f;
                if (flatHandle.sqrMagnitude > 1e-4f &&
                    Vector3.Dot(transform.forward, flatHandle.normalized) > 0.35f)
                {
                    ApplyBone(_pelvis, w, new Vector3(0f, 0f, 0.035f * reachLean), new Vector3(4.5f * reachLean, 0f, 0f), Vector3.one);
                }
            }

            float spinePitch = _isDoorPullOutward ? (-4.5f * push + 2.5f * hold) : (6.5f * hold);
            float spineYaw = -9f * push * sideMirror;
            ApplyBone(_spine, w, Vector3.zero, new Vector3(spinePitch, spineYaw, 0f), Vector3.one);
            ApplyBone(_head, w, Vector3.zero, new Vector3(-spinePitch * 0.55f, 5f * push * sideMirror, 0f), Vector3.one);

            float opLift = _isDoorPullOutward ? (24f + 16f * hold) : (26f + 18f * hold);
            float opSwing = _isDoorPullOutward ? (58f - 18f * push) : (62f + 18f * push);
            float opElbow = _isDoorPullOutward ? (16f + 22f * push) : (20f - 12f * push);

            if (useLeft)
            {
                ApplyArm(_armUpperL, _armLowerL, _sideSignL, w,
                    liftUpDeg: opLift,
                    swingForwardDeg: opSwing,
                    elbowBendDeg: opElbow);
                ApplyArm(_armUpperR, _armLowerR, _sideSignR, w,
                    liftUpDeg: 6f,
                    swingForwardDeg: 14f,
                    elbowBendDeg: 18f);
            }
            else
            {
                ApplyArm(_armUpperR, _armLowerR, _sideSignR, w,
                    liftUpDeg: opLift,
                    swingForwardDeg: opSwing,
                    elbowBendDeg: opElbow);
                ApplyArm(_armUpperL, _armLowerL, _sideSignL, w,
                    liftUpDeg: 6f,
                    swingForwardDeg: 14f,
                    elbowBendDeg: 18f);
            }

            ApplySprout(w, 8f * push * pullSign, 0f, -6f * push * sideMirror);
            ApplyDoorPawReach(useLeft, p, w);
        }

        private void ApplyDoorPawReach(bool useLeft, float progress, float blend)
        {
            if (!_hasDoorHandleWorldPos) return;

            BoneSlot upper = useLeft ? _armUpperL : _armUpperR;
            BoneSlot lower = useLeft ? _armLowerL : _armLowerR;
            if (!upper.Valid || upper.Transform.parent == null) return;

            // Keep all arm bones strictly at RestLocalScale — zero axial stretching!
            upper.Transform.localScale = upper.RestLocalScale;
            if (lower.Valid) lower.Transform.localScale = lower.RestLocalScale;

            Vector3 flatToHandle = Vector3.ProjectOnPlane(_doorHandleWorldPos - transform.position, Vector3.up);
            if (flatToHandle.sqrMagnitude < 1e-6f ||
                Vector3.Dot(transform.forward, flatToHandle.normalized) < 0.45f) return;

            Vector3 shoulder = upper.Transform.position;
            Vector3 toHandle = _doorHandleWorldPos - shoulder;
            if (toHandle.sqrMagnitude < 1e-6f) return;

            float approach = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.05f, 0.24f, progress));
            float release = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.80f, 0.99f, progress));
            float weight = approach * release * blend;
            if (weight < 0.001f) return;

            // Gentle, bounded rotation-only gesture toward the handle elevation/yaw for cute telekinetic control.
            Vector3 localDir = transform.InverseTransformDirection(toHandle.normalized);
            float sideSign = useLeft ? _sideSignL : _sideSignR;
            float targetPitchLift = Mathf.Clamp(Mathf.Asin(Mathf.Clamp(localDir.y, -0.85f, 0.85f)) * Mathf.Rad2Deg, -18f, 38f);
            float targetYawBias = Mathf.Clamp(Mathf.Atan2(localDir.x, Mathf.Max(0.15f, localDir.z)) * Mathf.Rad2Deg * -sideSign, -20f, 22f);
            ApplyBone(upper, weight * 0.45f, Vector3.zero, new Vector3(0f, targetYawBias, sideSign * targetPitchLift), Vector3.one);
        }

        /// <summary>
        /// Computes gentle, nausea-free first-person camera position bob and rotational tilt
        /// synchronized 1:1 with the Tuanzi's active work style hand beat, door push/pull, walking gait, or idle breathing (P2-04).
        /// </summary>
        public void ComputeFirstPersonCameraMotion(out Vector3 localPosOffset, out Vector3 localEulerOffset)
        {
            localPosOffset = Vector3.zero;
            localEulerOffset = Vector3.zero;
            float comfort = Mathf.Clamp(_firstPersonMotionComfortScale, 0f, 1.5f);
            if (comfort <= 0.0001f) return;

            if (_doorOpenWeight > 0.01f)
            {
                float push = Mathf.Sin(Mathf.Clamp01(_doorOpenProgress) * Mathf.PI);
                float sideMirror = DoorPushPreferLeft ? -1f : 1f;
                float zDir = _isDoorPullOutward ? -0.016f : 0.022f;
                float pitchAmp = _isDoorPullOutward ? -2.2f : -4.2f;
                localPosOffset = new Vector3(0.007f * push * sideMirror, 0.005f * push, zDir * push) * (_doorOpenWeight * comfort);
                localEulerOffset = new Vector3(pitchAmp * push, -1.0f * push * sideMirror, 0.7f * push * sideMirror) * (_doorOpenWeight * comfort);
                return;
            }

            if (_blendWeight > 0.05f)
            {
                float w = _blendWeight * comfort;
                float t = _phase;
                Vector3 pos = Vector3.zero;
                Vector3 rot = Vector3.zero;

                switch (_style)
                {
                    case TuanziWorkMotionStyle.HammerStrike:
                    {
                        float beat = Mathf.Sin(t * 4.2f);
                        float strike = Mathf.Max(0f, -beat);
                        float raise = Mathf.Max(0f, beat);
                        pos = new Vector3(0f, -0.016f * strike + 0.012f * raise, 0.010f * strike);
                        rot = new Vector3(2.6f * strike - 1.5f * raise, 0f, 1.1f * beat);
                        break;
                    }
                    case TuanziWorkMotionStyle.QuarryMine:
                    {
                        float beat = Mathf.Sin(t * 4.0f);
                        float strike = Mathf.Max(0f, -beat);
                        float raise = Mathf.Max(0f, beat);
                        pos = new Vector3(0f, -0.017f * strike + 0.012f * raise, 0.011f * strike);
                        rot = new Vector3(2.8f * strike - 1.6f * raise, 0f, 1.1f * beat);
                        break;
                    }
                    case TuanziWorkMotionStyle.KneadBake:
                    {
                        float a = t * 5.6f;
                        float roll = Mathf.Sin(a);
                        pos = new Vector3(0.007f * roll, -0.009f * Mathf.Abs(roll), 0.012f * roll);
                        rot = new Vector3(1.8f * Mathf.Abs(roll), 0f, -1.0f * roll);
                        break;
                    }
                    case TuanziWorkMotionStyle.OvenBake:
                    {
                        float push = Mathf.Sin(t * 2.1f);
                        float lift = Mathf.Max(0f, Mathf.Cos(t * 2.1f));
                        pos = new Vector3(0f, 0.008f * lift, 0.018f * Mathf.Max(0f, push));
                        rot = new Vector3(1.8f * Mathf.Max(0f, push) - 0.8f * lift, 0f, 0.6f * Mathf.Cos(t * 2.1f));
                        break;
                    }
                    case TuanziWorkMotionStyle.CafePour:
                    {
                        float pour = 0.5f + 0.5f * Mathf.Sin(t * 2.4f);
                        float swirl = Mathf.Sin(t * 4.8f);
                        pos = new Vector3(0.006f * swirl, 0.007f * pour, 0.008f * pour);
                        rot = new Vector3(1.2f * pour, 0.7f * swirl, 0.8f * swirl);
                        break;
                    }
                    case TuanziWorkMotionStyle.ShakeBrew:
                    {
                        float hop = Mathf.Abs(Mathf.Sin(t * 5.75f));
                        float sway = Mathf.Cos(t * 5.75f);
                        pos = new Vector3(0.008f * sway, 0.014f * hop, 0.006f * hop);
                        rot = new Vector3(-1.4f * hop, 0.6f * sway, -1.1f * sway);
                        break;
                    }
                    case TuanziWorkMotionStyle.WokCook:
                    {
                        float toss = Mathf.Sin(t * 7.2f);
                        float stir = Mathf.Cos(t * 5.2f);
                        pos = new Vector3(0.007f * stir, 0.011f * Mathf.Max(0f, toss), 0.008f * toss);
                        rot = new Vector3(1.3f * toss, 0.7f * stir, 1.0f * stir);
                        break;
                    }
                    case TuanziWorkMotionStyle.HoeHarvest:
                    {
                        float sweep = Mathf.Sin(t * 3.8f);
                        pos = new Vector3(0.009f * sweep, -0.009f * Mathf.Abs(sweep), 0.008f * Mathf.Cos(t * 3.8f));
                        rot = new Vector3(1.6f * Mathf.Abs(sweep), -1.1f * sweep, 0.9f * sweep);
                        break;
                    }
                    case TuanziWorkMotionStyle.OrchardPick:
                    {
                        float reach = 0.5f + 0.5f * Mathf.Sin(t * 3.2f);
                        pos = new Vector3(0.004f * Mathf.Sin(t * 3.2f), 0.012f * reach, 0.008f * reach);
                        rot = new Vector3(-1.8f * reach, 0f, 0.7f * Mathf.Sin(t * 3.2f));
                        break;
                    }
                    case TuanziWorkMotionStyle.RanchTend:
                    {
                        float alt = Mathf.Sin(t * 4.8f);
                        pos = new Vector3(0.007f * alt, 0.008f * Mathf.Abs(alt), 0.005f * Mathf.Cos(t * 4.8f));
                        rot = new Vector3(1.1f * Mathf.Abs(alt), 0f, 1.0f * alt);
                        break;
                    }
                    case TuanziWorkMotionStyle.CraftPolish:
                    {
                        float tap = 0.5f - 0.5f * Mathf.Cos(t * 5.2f);
                        float strike = 1f - tap;
                        pos = new Vector3(0f, -0.008f * strike + 0.006f * tap, 0.006f * strike);
                        rot = new Vector3(1.6f * strike - 0.7f * tap, 0f, 0.6f * Mathf.Sin(t * 2.6f));
                        break;
                    }
                    case TuanziWorkMotionStyle.ResearchObserve:
                    {
                        float note = Mathf.Sin(t * 3.5f);
                        pos = new Vector3(0.004f * note, 0.005f * Mathf.Abs(note), 0.005f * Mathf.Max(0f, note));
                        rot = new Vector3(1.0f * Mathf.Abs(note), 0.5f * note, 0.5f * note);
                        break;
                    }
                    case TuanziWorkMotionStyle.TelescopePeer:
                    {
                        float tune = Mathf.Sin(t * 2.5f);
                        pos = new Vector3(0.003f * tune, 0.006f * Mathf.Max(0f, tune), 0.007f * Mathf.Abs(tune));
                        rot = new Vector3(-1.4f * (0.5f + 0.5f * tune), 0.5f * tune, 0.5f * tune);
                        break;
                    }
                    case TuanziWorkMotionStyle.ClerkWave:
                    {
                        float wave = Mathf.Sin(t * 5.6f);
                        pos = new Vector3(0.006f * wave, 0.010f * Mathf.Abs(wave), 0f);
                        rot = new Vector3(-1.0f * Mathf.Abs(wave), 0.6f * wave, 0.9f * wave);
                        break;
                    }
                    case TuanziWorkMotionStyle.ShopShelfSort:
                    {
                        float reach = 0.5f + 0.5f * Mathf.Sin(t * 2.8f);
                        pos = new Vector3(0f, 0.010f * reach, 0.010f * reach);
                        rot = new Vector3(-1.2f * reach, 0f, 0.6f * Mathf.Sin(t * 2.8f));
                        break;
                    }
                    case TuanziWorkMotionStyle.WarehouseCarry:
                    {
                        float sway = Mathf.Sin(t * 2.6f);
                        float bob = Mathf.Abs(sway);
                        pos = new Vector3(0.008f * sway, 0.010f * bob, 0f);
                        rot = new Vector3(0.8f * bob, 0f, -1.2f * sway);
                        break;
                    }
                    case TuanziWorkMotionStyle.ArcadeOperate:
                    {
                        float slap = Mathf.Max(0f, Mathf.Sin(t * 3.5f));
                        float wiggle = Mathf.Sin(t * 8.0f);
                        pos = new Vector3(0.004f * wiggle, 0.007f * slap, 0.006f * slap);
                        rot = new Vector3(1.2f * slap, 0f, 0.5f * wiggle);
                        break;
                    }
                    case TuanziWorkMotionStyle.CozySleepBed:
                    {
                        float breathe = Mathf.Sin(t * 1.6f);
                        float sleepEase = Mathf.SmoothStep(0f, 1f, _sleepRollEase);
                        pos = new Vector3(0f, 0.005f * breathe, 0f);
                        rot = new Vector3((-8.2f + 0.7f * breathe) * sleepEase, 0f, (5.8f + 0.5f * breathe) * sleepEase);
                        break;
                    }
                    case TuanziWorkMotionStyle.CottageLounge:
                    {
                        float sip = 0.5f + 0.5f * Mathf.Sin(t * 1.8f);
                        pos = new Vector3(0f, 0.007f * sip, 0.008f * sip);
                        rot = new Vector3(-2.0f * sip, 0f, 0.9f * Mathf.Sin(t * 1.8f));
                        break;
                    }
                    case TuanziWorkMotionStyle.CheerPlay:
                    default:
                    {
                        float hop = Mathf.Abs(Mathf.Sin(t * 4.8f));
                        pos = new Vector3(0f, 0.020f * hop, 0f);
                        rot = new Vector3(-1.8f * hop, 0f, 1.3f * Mathf.Sin(t * 2.4f));
                        break;
                    }
                }

                localPosOffset = pos * w;
                localEulerOffset = rot * w;
                return;
            }

            if (_locomotionBlendWeight > 0.05f || _indoorWalkStepWeight > 0.05f)
            {
                float w = Mathf.Max(_locomotionBlendWeight, _indoorWalkStepWeight) * comfort;
                float p = GetWalkCycleAngle();
                float ampY = 0.020f;
                float ampX = 0.010f;
                float rollDeg = 1.4f;
                float pitchDeg = 1.2f;

                switch (_walkGaitStyle)
                {
                    case TuanziWalkGaitStyle.BouncyHop:
                        ampY = 0.032f; ampX = 0.009f; rollDeg = 1.5f; pitchDeg = 1.8f;
                        break;
                    case TuanziWalkGaitStyle.WaddleDuck:
                        ampY = 0.018f; ampX = 0.014f; rollDeg = 2.2f; pitchDeg = 1.0f;
                        break;
                    case TuanziWalkGaitStyle.BriskHustle:
                        ampY = 0.022f; ampX = 0.010f; rollDeg = 1.3f; pitchDeg = 2.0f;
                        break;
                    case TuanziWalkGaitStyle.LeisureStroll:
                        ampY = 0.015f; ampX = 0.008f; rollDeg = 1.0f; pitchDeg = 0.8f;
                        break;
                    case TuanziWalkGaitStyle.MarchProud:
                        ampY = 0.025f; ampX = 0.009f; rollDeg = 1.2f; pitchDeg = -1.2f;
                        break;
                    case TuanziWalkGaitStyle.TiptoeSneak:
                        ampY = 0.016f; ampX = 0.007f; rollDeg = 1.1f; pitchDeg = 1.6f;
                        break;
                }

                if (_locomotionTired)
                {
                    ampY *= 0.65f;
                    rollDeg *= 1.2f;
                }

                float stepBob = Mathf.Abs(Mathf.Sin(p));
                float sway = Mathf.Sin(p);
                localPosOffset = new Vector3(ampX * sway, ampY * stepBob, 0f) * w;
                localEulerOffset = new Vector3(pitchDeg * (stepBob - 0.5f), 0f, -rollDeg * sway) * w;
                return;
            }

            // Calm idle breathing (unified 2.0 rad/s with FP viewmodel paws, P1-02)
            float idleTime = _idlePhase;
            float idleBreathe = Mathf.Sin(idleTime * 2.0f);
            localPosOffset = new Vector3(0f, 0.006f * idleBreathe, 0f) * comfort;
            localEulerOffset = new Vector3(0.45f * idleBreathe, 0f, 0.35f * Mathf.Sin(idleTime * 1.15f)) * comfort;
        }

        private void ApplyCurrentWorkPose(float weight, bool allowParticles)
        {
            float t = _phase;

            if (_flourishRemaining > 0f)
            {
                float u = 1f - (_flourishRemaining / FlourishDuration);
                float env = Mathf.Sin(u * Mathf.PI);
                ApplyMiniFlourish(u, env * weight);
                ApplyPropWristOffset(weight, Vector3.zero, Vector3.zero);
                return;
            }

            switch (_style)
            {
                case TuanziWorkMotionStyle.HammerStrike:
                    ApplyHammerStrike(t, weight, allowParticles);
                    break;
                case TuanziWorkMotionStyle.KneadBake:
                    ApplyKneadBake(t, weight, allowParticles);
                    break;
                case TuanziWorkMotionStyle.HoeHarvest:
                    ApplyHoeHarvest(t, weight, allowParticles);
                    break;
                case TuanziWorkMotionStyle.ShakeBrew:
                    ApplyShakeBrew(t, weight, allowParticles);
                    break;
                case TuanziWorkMotionStyle.CraftPolish:
                    ApplyCraftPolish(t, weight, allowParticles);
                    break;
                case TuanziWorkMotionStyle.ClerkWave:
                    ApplyClerkWave(t, weight, allowParticles);
                    break;
                case TuanziWorkMotionStyle.ResearchObserve:
                    ApplyResearchObserve(t, weight, allowParticles);
                    float experiment=Mathf.Repeat(t,2.6f)/2.6f;
                    if(experiment<.66f)
                        AimResearchProp(false,weight,experiment<.38f?.18f+.12f*Mathf.Sin(37*t):.69f+.21f*Mathf.Sin(13*t));
                    break;
                case TuanziWorkMotionStyle.CheerPlay:
                    ApplyCheerPlay(t, weight, allowParticles);
                    break;
                case TuanziWorkMotionStyle.QuarryMine:
                    ApplyQuarryMine(t, weight, allowParticles);
                    break;
                case TuanziWorkMotionStyle.TelescopePeer:
                    ApplyTelescopePeer(t, weight, allowParticles);
                    float observation=Mathf.Repeat(t,3.6f)/3.6f;
                    if(observation>=.52f && observation<.82f) AimResearchProp(true,weight,.46f);
                    break;
                case TuanziWorkMotionStyle.EatSnack:
                    ApplySnack(MealSeconds, weight);
                    break;
                case TuanziWorkMotionStyle.CozySleepBed:
                    ApplyCozySleepBed(t, weight, allowParticles);
                    break;
                case TuanziWorkMotionStyle.CottageLounge:
                    ApplyCottageLounge(t, weight);
                    break;
                case TuanziWorkMotionStyle.WarehouseCarry:
                    ApplyWarehouseCarry(t, weight, allowParticles);
                    break;
                case TuanziWorkMotionStyle.OvenBake:
                    ApplyOvenBake(t, weight, allowParticles);
                    break;
                case TuanziWorkMotionStyle.CafePour:
                    ApplyCafePour(t, weight, allowParticles);
                    break;
                case TuanziWorkMotionStyle.OrchardPick:
                    ApplyOrchardPick(t, weight, allowParticles);
                    break;
                case TuanziWorkMotionStyle.RanchTend:
                    ApplyRanchTend(t, weight, allowParticles);
                    break;
                case TuanziWorkMotionStyle.ShopShelfSort:
                    ApplyShopShelfSort(t, weight, allowParticles);
                    break;
                case TuanziWorkMotionStyle.WokCook:
                    ApplyWokCook(t, weight, allowParticles);
                    break;
                case TuanziWorkMotionStyle.ArcadeOperate:
                    ApplyArcadeOperate(t, weight, allowParticles);
                    break;
            }
            if (Seated)
            {
                float kick = 10f * Mathf.Sin(t * 3.8f);
                ApplyBone(_legUpperL,weight,Vector3.zero,new Vector3(-72f + kick,0,6),Vector3.one);
                ApplyBone(_legUpperR,weight,Vector3.zero,new Vector3(-72f - kick,0,-6),Vector3.one);
            }
        }

        // =====================================================================
        // PART 1: 20 DISTINCT PROFESSION / WORKSTATION CHOREOGRAPHIES
        // =====================================================================

        // 0. HammerStrike (LumberSawbuck — 伐木锯木/劈木):
        //    Overhead axe chop -> rhythmic push-pull two-hand timber sawing -> proud log-carry sway!
        //    At t = 0.38s (UiPolish probe): right at peak overhead axe wind-up!
        private void ApplyHammerStrike(float t, float w, bool allowParticles)
        {
            const float period = 3.20f;
            int cycleIdx = Mathf.FloorToInt(t / period);
            float norm = (t % period) / period;

            if (norm < 0.34f)
            {
                // Phase A (0..1.088s; t=0.38s => u=0.35 high windup): Clear overhead axe chop & recoil!
                float u = norm / 0.34f;
                float raise = u < 0.48f ? Mathf.SmoothStep(0f, 1f, u / 0.48f)
                    : (u < 0.66f ? 1f - Mathf.SmoothStep(0f, 1f, (u - 0.48f) / 0.18f) : 0f);
                float impact = u < 0.48f ? 0f
                    : (u < 0.66f ? Mathf.SmoothStep(0f, 1f, (u - 0.48f) / 0.18f)
                    : Mathf.SmoothStep(1f, 0f, (u - 0.66f) / 0.34f));
                float recoil = u >= 0.66f ? Mathf.Sin(((u - 0.66f) / 0.34f) * Mathf.PI) : 0f;

                float dy = 0.030f * raise + 0.012f * recoil;
                float sq = 1f - 0.11f * impact + 0.07f * raise + 0.03f * recoil;
                float yaw = 22f * raise - 24f * impact;
                float pitch = -12f * raise + 18f * impact - 4f * recoil;

                ApplyBone(_pelvis, w, new Vector3(0f, dy, 0.014f * impact), new Vector3(pitch * 0.5f, yaw * 0.5f, 0f), SquashScale(sq));
                ApplyBone(_spine, w, Vector3.zero, new Vector3(pitch * 0.55f, yaw * 0.6f, 0f), Vector3.one);
                ApplyBone(_head, w, Vector3.zero, new Vector3(-8f * raise + 5f * impact, -yaw * 0.3f, -7f * raise + 6f * impact), Vector3.one);

                ApplyArm(_armUpperR, _armLowerR, _sideSignR, w,
                    liftUpDeg: 20f + 46f * raise - 26f * impact + 8f * recoil,
                    swingForwardDeg: 24f + 50f * impact,
                    elbowBendDeg: 18f - 6f * impact);
                ApplyArm(_armUpperL, _armLowerL, _sideSignL, w,
                    liftUpDeg: 16f + 22f * raise - 8f * impact,
                    swingForwardDeg: 36f + 16f * impact,
                    elbowBendDeg: 14f);

                ApplyBone(_legUpperL, w, Vector3.zero, new Vector3(-pitch * 0.35f, 0f, 7f), Vector3.one);
                ApplyBone(_legUpperR, w, Vector3.zero, new Vector3(-pitch * 0.35f, 0f, -7f), Vector3.one);
                ApplySprout(w, -24f * raise + 32f * impact, 12f * impact, 14f * impact);
                ApplyPropWristOffset(w, Vector3.zero, new Vector3(-24f * raise + 36f * impact, 0f, 8f * raise));
                ApplyWorkDeform(w, impact * 28f, raise * 16f);

                if (allowParticles && u >= 0.58f && u <= 0.68f)
                {
                    TryEmitBeatBurst(cycleIdx * 4 + 0, new Color(0.95f, 0.76f, 0.44f, 1f), 3, 0.65f);
                }
            }
            else if (norm < 0.74f)
            {
                // Phase B: Rhythmic push-pull two-hand timber sawing!
                float u = (norm - 0.34f) / 0.40f;
                float saw = Mathf.Sin(u * Mathf.PI * 6f);
                float push01 = 0.5f + 0.5f * saw;

                ApplyBone(_pelvis, w, new Vector3(0.010f * saw, 0.008f * Mathf.Abs(saw), 0.022f * saw), new Vector3(11f + 6f * saw, 18f * saw, -5f * saw), SquashScale(0.96f + 0.05f * Mathf.Abs(saw)));
                ApplyBone(_spine, w, Vector3.zero, new Vector3(12f + 5f * saw, 14f * saw, 4f * saw), Vector3.one);
                ApplyBone(_head, w, Vector3.zero, new Vector3(-6f, -10f * saw, 8f * saw), Vector3.one);

                ApplyArm(_armUpperR, _armLowerR, _sideSignR, w, liftUpDeg: 16f + 10f * (1f - push01), swingForwardDeg: 32f + 42f * push01, elbowBendDeg: 24f - 14f * push01);
                ApplyArm(_armUpperL, _armLowerL, _sideSignL, w, liftUpDeg: 16f + 10f * push01, swingForwardDeg: 32f + 42f * (1f - push01), elbowBendDeg: 10f + 14f * push01);
                ApplyBone(_legUpperL, w, Vector3.zero, new Vector3(-8f + 6f * saw, 0f, 6f), Vector3.one);
                ApplyBone(_legUpperR, w, Vector3.zero, new Vector3(-8f - 6f * saw, 0f, -6f), Vector3.one);
                ApplySprout(w, 12f + 10f * saw, 8f * saw, 12f * saw);
                ApplyPropWristOffset(w, Vector3.zero, new Vector3(18f * saw, 0f, 0f));
                ApplyWorkDeform(w, 10f * push01, 6f * (1f - push01));

                if (allowParticles && u >= 0.45f && u <= 0.60f)
                {
                    TryEmitBeatBurst(cycleIdx * 4 + 1, new Color(0.98f, 0.85f, 0.55f, 1f), 2, 0.55f);
                }
            }
            else
            {
                // Phase C: Proud timber-carry hoist & bouncy log sway!
                float u = (norm - 0.74f) / 0.26f;
                float env = Mathf.Sin(u * Mathf.PI);
                float sway = Mathf.Sin(u * Mathf.PI * 2f);
                float bounce = Mathf.Abs(sway);

                ApplyBone(_pelvis, w, new Vector3(0.022f * sway, 0.024f * bounce, 0f), new Vector3(-5f * env, 12f * sway, -9f * sway), SquashScale(0.96f + 0.08f * bounce));
                ApplyBone(_spine, w, Vector3.zero, new Vector3(-6f * env, 8f * sway, 7f * sway), Vector3.one);
                ApplyBone(_head, w, Vector3.zero, new Vector3(-4f * env, -6f * sway, 12f * sway), Vector3.one);

                ApplyArm(_armUpperL, _armLowerL, _sideSignL, w, liftUpDeg: 30f + 10f * env, swingForwardDeg: 52f, elbowBendDeg: 22f);
                ApplyArm(_armUpperR, _armLowerR, _sideSignR, w, liftUpDeg: 30f + 10f * env, swingForwardDeg: 52f, elbowBendDeg: 22f);
                ApplyBone(_legUpperL, w, Vector3.zero, new Vector3(12f * sway, 0f, 5f), Vector3.one);
                ApplyBone(_legUpperR, w, Vector3.zero, new Vector3(-12f * sway, 0f, -5f), Vector3.one);
                ApplySprout(w, -10f * bounce, 8f * sway, 18f * sway);
                ApplyPropWristOffset(w, Vector3.zero, new Vector3(-10f * env, 0f, 10f * sway));
                ApplyWorkDeform(w, (1f - bounce) * 10f, bounce * 12f);
            }
        }

        // 1. KneadBake (BakeryCounter — 揉面擀面):
        //    Rhythmic two-hand dough kneading -> forward two-hand rolling-pin press -> flour shake & bounce!
        //    At t = 0.30s (UiPolish probe): right inside energetic alternating kneading!
        private void ApplyKneadBake(float t, float w, bool allowParticles)
        {
            const float period = 3.00f;
            int cycleIdx = Mathf.FloorToInt(t / period);
            float norm = (t % period) / period;

            if (norm < 0.52f)
            {
                // Phase A: Rhythmic two-hand dough kneading bounce
                float a = t * 5.6f;
                float s = Mathf.Sin(a);
                float c = Mathf.Cos(a);
                float s2 = Mathf.Sin(a * 2f);
                float press = Mathf.Clamp01(0.5f + 0.5f * Mathf.Abs(s));

                float dy = 0.018f * Mathf.Abs(c);
                float sq = 0.93f + 0.08f * Mathf.Abs(c);

                ApplyBone(_pelvis, w, new Vector3(0.018f * s, dy, 0.010f * press), new Vector3(6f, 15f * s, -9f * s), SquashScale(sq));
                ApplyBone(_spine, w, Vector3.zero, new Vector3(8f + 5f * s2, 12f * s, 6f * s), Vector3.one);
                ApplyBone(_head, w, Vector3.zero, new Vector3(3f + 4f * s2, -8f * s, 11f * s), Vector3.one);

                float pushL = Mathf.Clamp01(0.5f + 0.5f * s);
                float pushR = 1f - pushL;
                ApplyArm(_armUpperL, _armLowerL, _sideSignL, w, liftUpDeg: 12f + 32f * (1f - pushL), swingForwardDeg: 46f + 28f * pushL, elbowBendDeg: 18f);
                ApplyArm(_armUpperR, _armLowerR, _sideSignR, w, liftUpDeg: 12f + 32f * (1f - pushR), swingForwardDeg: 46f + 28f * pushR, elbowBendDeg: 18f);

                ApplyBone(_legUpperL, w, Vector3.zero, new Vector3(-6f, 0f, 5f), Vector3.one);
                ApplyBone(_legUpperR, w, Vector3.zero, new Vector3(-6f, 0f, -5f), Vector3.one);
                ApplySprout(w, 10f + 12f * s2, 0f, 18f * s);
                ApplyPropWristOffset(w, Vector3.zero, new Vector3(14f * pushR - 8f * pushL, 0f, 12f * s));
                ApplyWorkDeform(w, (1f - Mathf.Abs(c)) * 18f, Mathf.Abs(c) * 10f);
            }
            else if (norm < 0.82f)
            {
                // Phase B: Forward two-hand rolling-pin press!
                float u = (norm - 0.52f) / 0.30f;
                float roll = 0.5f - 0.5f * Mathf.Cos(u * Mathf.PI * 4f);

                ApplyBone(_pelvis, w, new Vector3(0f, 0.006f * (1f - roll), 0.032f * roll), new Vector3(8f + 12f * roll, 0f, 0f), SquashScale(1f - 0.06f * roll));
                ApplyBone(_spine, w, Vector3.zero, new Vector3(10f + 10f * roll, 0f, 0f), Vector3.one);
                ApplyBone(_head, w, Vector3.zero, new Vector3(-4f - 6f * roll, 0f, 6f * Mathf.Sin(u * Mathf.PI * 2f)), Vector3.one);

                ApplyArm(_armUpperL, _armLowerL, _sideSignL, w, liftUpDeg: 18f - 8f * roll, swingForwardDeg: 42f + 34f * roll, elbowBendDeg: 22f - 14f * roll);
                ApplyArm(_armUpperR, _armLowerR, _sideSignR, w, liftUpDeg: 18f - 8f * roll, swingForwardDeg: 42f + 34f * roll, elbowBendDeg: 22f - 14f * roll);
                ApplySprout(w, 14f * roll, 0f, 8f * Mathf.Sin(u * Mathf.PI * 2f));
                ApplyPropWristOffset(w, Vector3.zero, new Vector3(18f * roll, 0f, 0f));
                ApplyWorkDeform(w, 14f * roll, 4f * (1f - roll));
            }
            else
            {
                // Phase C: Flour-dust shake & proud bounce!
                float u = (norm - 0.82f) / 0.18f;
                float hop = Mathf.Sin(u * Mathf.PI);
                float shake = Mathf.Sin(u * Mathf.PI * 6f);

                ApplyBone(_pelvis, w, new Vector3(0.010f * shake, 0.036f * hop, 0f), new Vector3(-6f * hop, 6f * shake, -5f * shake), SquashScale(1f + 0.10f * hop));
                ApplyBone(_spine, w, Vector3.zero, new Vector3(-6f * hop, 0f, 5f * shake), Vector3.one);
                ApplyBone(_head, w, Vector3.zero, new Vector3(-8f * hop, 0f, 10f * shake), Vector3.one);

                ApplyArm(_armUpperL, _armLowerL, _sideSignL, w, liftUpDeg: 28f + 24f * hop, swingForwardDeg: 42f, elbowBendDeg: 14f);
                ApplyArm(_armUpperR, _armLowerR, _sideSignR, w, liftUpDeg: 28f + 24f * hop, swingForwardDeg: 42f, elbowBendDeg: 14f);
                ApplySprout(w, -16f * hop, 0f, 18f * shake);
                ApplyPropWristOffset(w, Vector3.zero, new Vector3(-10f * hop, 0f, 16f * shake));
                ApplyWorkDeform(w, 0f, hop * 18f);

                if (allowParticles && u >= 0.30f && u <= 0.65f)
                {
                    TryEmitBeatBurst(cycleIdx * 4 + 0, new Color(1.00f, 0.97f, 0.88f, 1f), 3, 0.72f);
                }
            }
        }

        // 2. HoeHarvest (FarmFurrow — 农民挥镰收割):
        //    Wide deep horizontal sickle-reaping sweeps -> bend to scoop & bundle golden wheat -> lift bundle & wipe brow!
        //    At t = 0.48s (UiPolish probe): right in deep reaping sickle-sweep bend!
        private void ApplyHoeHarvest(float t, float w, bool allowParticles)
        {
            const float period = 3.40f;
            int cycleIdx = Mathf.FloorToInt(t / period);
            float norm = (t % period) / period;

            if (norm < 0.44f)
            {
                // Phase A (0..1.496s; t=0.48s => u=0.32 deep bend & sickle sweep!): Wide horizontal sickle-reaping sweeps!
                float u = norm / 0.44f;
                float sweep = Mathf.Sin(u * Mathf.PI * 3f);
                float bend = Mathf.SmoothStep(0f, 1f, Mathf.Min(1f, u * 4f)) * Mathf.SmoothStep(0f, 1f, Mathf.Min(1f, (1f - u) * 4f));

                ApplyBone(_pelvis, w, new Vector3(0.028f * sweep, 0.008f * Mathf.Abs(sweep), 0.024f * bend), new Vector3(18f * bend, 32f * sweep, -8f * sweep), SquashScale(0.95f + 0.05f * Mathf.Abs(sweep)));
                ApplyBone(_spine, w, Vector3.zero, new Vector3(20f * bend, 24f * sweep, 6f * sweep), Vector3.one);
                ApplyBone(_head, w, Vector3.zero, new Vector3(-16f * bend, -18f * sweep, 10f * sweep), Vector3.one);

                // Right arm sweeps wide-low across the wheat; left arm reaches to steady wheat stalks!
                ApplyArm(_armUpperR, _armLowerR, _sideSignR, w, liftUpDeg: -10f * bend + 14f * Mathf.Abs(sweep), swingForwardDeg: 58f * bend + 24f * sweep, elbowBendDeg: 14f);
                ApplyArm(_armUpperL, _armLowerL, _sideSignL, w, liftUpDeg: -6f * bend + 12f, swingForwardDeg: 54f * bend - 14f * sweep, elbowBendDeg: 18f);
                ApplyBone(_legUpperL, w, Vector3.zero, new Vector3(-14f * bend, 0f, 7f), Vector3.one);
                ApplyBone(_legUpperR, w, Vector3.zero, new Vector3(-14f * bend, 0f, -7f), Vector3.one);
                ApplySprout(w, 24f * bend, 18f * sweep, 16f * sweep);
                ApplyPropWristOffset(w, Vector3.zero, new Vector3(20f * bend, 28f * sweep, -16f * sweep));
                ApplyWorkDeform(w, bend * 18f, 0f);

                if (allowParticles && u >= 0.45f && u <= 0.58f)
                {
                    TryEmitBeatBurst(cycleIdx * 4 + 0, new Color(0.98f, 0.86f, 0.34f, 1f), 3, 0.50f);
                }
            }
            else if (norm < 0.74f)
            {
                // Phase B: Bend to scoop & hug golden wheat sheaves in both arms!
                float u = (norm - 0.44f) / 0.30f;
                float scoop = Mathf.Sin(u * Mathf.PI);
                float hug = Mathf.SmoothStep(0f, 1f, u);

                ApplyBone(_pelvis, w, new Vector3(0f, 0.016f * hug, 0.016f * scoop), new Vector3(14f * scoop - 4f * hug, 0f, 0f), SquashScale(1f - 0.07f * scoop + 0.05f * hug));
                ApplyBone(_spine, w, Vector3.zero, new Vector3(14f * scoop - 5f * hug, 0f, 0f), Vector3.one);
                ApplyBone(_head, w, Vector3.zero, new Vector3(-8f * scoop, 0f, 8f * Mathf.Sin(u * Mathf.PI * 2f)), Vector3.one);

                ApplyArm(_armUpperL, _armLowerL, _sideSignL, w, liftUpDeg: 10f + 26f * hug, swingForwardDeg: 62f, elbowBendDeg: 28f);
                ApplyArm(_armUpperR, _armLowerR, _sideSignR, w, liftUpDeg: 10f + 26f * hug, swingForwardDeg: 62f, elbowBendDeg: 28f);
                ApplySprout(w, 12f * scoop - 10f * hug, 0f, 12f * scoop);
                ApplyPropWristOffset(w, Vector3.zero, new Vector3(-10f * hug, 0f, 0f));
                ApplyWorkDeform(w, 12f * scoop, 10f * hug);
            }
            else
            {
                // Phase C: Lift wheat bundle proudly & wipe brow with happy hop!
                float u = (norm - 0.74f) / 0.26f;
                float env = Mathf.Sin(u * Mathf.PI);
                float wipe = Mathf.Sin(u * Mathf.PI * 2f);

                ApplyBone(_pelvis, w, new Vector3(0f, 0.044f * env, 0f), new Vector3(-8f * env, 8f * wipe, 0f), SquashScale(1f + 0.10f * env));
                ApplyBone(_spine, w, Vector3.zero, new Vector3(-8f * env, 6f * wipe, 0f), Vector3.one);
                ApplyBone(_head, w, Vector3.zero, new Vector3(-10f * env, -6f * wipe, 12f * wipe), Vector3.one);

                ApplyArm(_armUpperL, _armLowerL, _sideSignL, w, liftUpDeg: 32f + 20f * env, swingForwardDeg: 48f, elbowBendDeg: 22f);
                ApplyArm(_armUpperR, _armLowerR, _sideSignR, w, liftUpDeg: 46f + 16f * env, swingForwardDeg: 42f + 12f * wipe, elbowBendDeg: 26f);
                ApplyBone(_legUpperL, w, Vector3.zero, new Vector3(12f * env, 0f, 5f), Vector3.one);
                ApplyBone(_legUpperR, w, Vector3.zero, new Vector3(12f * env, 0f, -5f), Vector3.one);
                ApplySprout(w, -20f * env, 0f, 18f * wipe);
                ApplyPropWristOffset(w, Vector3.zero, new Vector3(-14f * env, 0f, 12f * wipe));
                ApplyWorkDeform(w, 0f, env * 20f);

                if (allowParticles && u >= 0.35f && u <= 0.62f)
                {
                    TryEmitBeatBurst(cycleIdx * 4 + 1, new Color(1.00f, 0.90f, 0.42f, 1f), 2, 0.80f);
                }
            }
        }

        // 3. ShakeBrew (MilkTeaShaker — 奶茶摇摇杯):
        //    High double-hand bouncy shaker dance -> smooth serve slide -> cheerful hop!
        //    At t = 0.09s (UiPolish probe): right at peak rapid shaker dance!
        private void ApplyShakeBrew(float t, float w, bool allowParticles)
        {
            const float period = 2.80f;
            int cycleIdx = Mathf.FloorToInt(t / period);
            float norm = (t % period) / period;

            if (norm < 0.55f)
            {
                float shake = Mathf.Sin(t * 17.5f);
                float groove = Mathf.Sin(t * 4.4f);
                float grooveCos = Mathf.Cos(t * 4.4f);

                float dy = 0.022f * Mathf.Abs(groove) + 0.010f * Mathf.Max(0f, shake);
                float sq = 1f + 0.06f * shake;

                ApplyBone(_pelvis, w, new Vector3(0.020f * groove, dy, 0f), new Vector3(-4f, 18f * groove, -12f * groove), SquashScale(sq));
                ApplyBone(_spine, w, Vector3.zero, new Vector3(-4f + 5f * shake, -8f * groove, 10f * groove), Vector3.one);
                ApplyBone(_head, w, Vector3.zero, new Vector3(-4f + 5f * shake, 8f * groove, 16f * groove), Vector3.one);

                ApplyArm(_armUpperL, _armLowerL, _sideSignL, w, liftUpDeg: 34f + 20f * shake, swingForwardDeg: 52f, elbowBendDeg: 20f);
                ApplyArm(_armUpperR, _armLowerR, _sideSignR, w, liftUpDeg: 34f - 20f * shake, swingForwardDeg: 52f, elbowBendDeg: 20f);
                ApplyBone(_legUpperL, w, Vector3.zero, new Vector3(10f * grooveCos, 0f, 6f), Vector3.one);
                ApplyBone(_legUpperR, w, Vector3.zero, new Vector3(-10f * grooveCos, 0f, -6f), Vector3.one);
                ApplySprout(w, 14f * shake, 10f * groove, 20f * groove);
                ApplyPropWristOffset(w, Vector3.zero, new Vector3(24f * shake, 0f, 18f * shake));
                ApplyWorkDeform(w, Mathf.Clamp01(-shake) * 14f, Mathf.Clamp01(shake) * 16f);
            }
            else if (norm < 0.80f)
            {
                float u = (norm - 0.55f) / 0.25f;
                float slide = Mathf.Sin(u * Mathf.PI);

                ApplyBone(_pelvis, w, new Vector3(0f, 0f, 0.024f * slide), new Vector3(9f * slide, -12f * slide, 0f), SquashScale(1f - 0.04f * slide));
                ApplyBone(_spine, w, Vector3.zero, new Vector3(10f * slide, -8f * slide, 0f), Vector3.one);
                ApplyBone(_head, w, Vector3.zero, new Vector3(-6f * slide, 6f * slide, 10f * slide), Vector3.one);

                ApplyArm(_armUpperR, _armLowerR, _sideSignR, w, liftUpDeg: 22f + 12f * slide, swingForwardDeg: 50f + 26f * slide, elbowBendDeg: 10f);
                ApplyArm(_armUpperL, _armLowerL, _sideSignL, w, liftUpDeg: 18f, swingForwardDeg: 30f, elbowBendDeg: 18f);
                ApplySprout(w, 10f * slide, -8f * slide, 12f * slide);
                ApplyPropWristOffset(w, new Vector3(0f, 0f, 0.03f * slide), new Vector3(12f * slide, 0f, 0f));
                ApplyWorkDeform(w, 8f * slide, 0f);
            }
            else
            {
                float u = (norm - 0.80f) / 0.20f;
                float hop = Mathf.Sin(u * Mathf.PI);
                float sway = Mathf.Sin(u * Mathf.PI * 2f);

                ApplyBone(_pelvis, w, new Vector3(0.012f * sway, 0.048f * hop, 0f), new Vector3(-7f * hop, 10f * sway, -8f * sway), SquashScale(1f + 0.12f * hop));
                ApplyBone(_spine, w, Vector3.zero, new Vector3(-6f * hop, 6f * sway, 8f * sway), Vector3.one);
                ApplyBone(_head, w, Vector3.zero, new Vector3(-10f * hop, -6f * sway, 16f * sway), Vector3.one);

                ApplyArm(_armUpperL, _armLowerL, _sideSignL, w, liftUpDeg: 22f + 36f * hop, swingForwardDeg: 34f, elbowBendDeg: 10f);
                ApplyArm(_armUpperR, _armLowerR, _sideSignR, w, liftUpDeg: 22f + 36f * hop, swingForwardDeg: 34f, elbowBendDeg: 10f);
                ApplyBone(_legUpperL, w, Vector3.zero, new Vector3(15f * hop, 0f, 6f), Vector3.one);
                ApplyBone(_legUpperR, w, Vector3.zero, new Vector3(15f * hop, 0f, -6f), Vector3.one);
                ApplySprout(w, -20f * hop, 0f, 22f * sway);
                ApplyPropWristOffset(w, Vector3.zero, new Vector3(-12f * hop, 0f, 12f * sway));
                ApplyWorkDeform(w, 0f, hop * 22f);

                if (allowParticles && u >= 0.30f && u <= 0.60f)
                {
                    TryEmitBeatBurst(cycleIdx * 4 + 0, new Color(1.00f, 0.78f, 0.88f, 1f), 3, 0.80f);
                }
            }
        }

        // 4. CraftPolish (CraftBench — 工艺坊敲打与打磨):
        //    Focused 3-tap precision hammering -> circular polishing buff -> tilt head inspecting finished craft!
        //    At t = 0.32s (UiPolish probe): right in crisp precision hammer tap!
        private void ApplyCraftPolish(float t, float w, bool allowParticles)
        {
            const float period = 3.40f;
            int cycleIdx = Mathf.FloorToInt(t / period);
            float norm = (t % period) / period;

            if (norm < 0.48f)
            {
                // Phase A (0..1.632s; t=0.32s => tap 0 peak lift/strike): 3 crisp precision hammer taps!
                float tapPhase = (norm / 0.48f) * 3f;
                int tapIdx = Mathf.FloorToInt(tapPhase);
                float u = tapPhase - tapIdx;
                float lift = u < 0.48f ? Mathf.SmoothStep(0f, 1f, u / 0.48f)
                    : (u < 0.68f ? 1f - Mathf.SmoothStep(0f, 1f, (u - 0.48f) / 0.20f) : 0f);
                float tap = u < 0.48f ? 0f
                    : (u < 0.68f ? Mathf.SmoothStep(0f, 1f, (u - 0.48f) / 0.20f)
                    : Mathf.SmoothStep(1f, 0f, (u - 0.68f) / 0.32f));

                ApplyBone(_pelvis, w, new Vector3(0f, 0.010f * lift, 0.008f * tap), new Vector3(6f + 6f * tap, -6f + 10f * lift, 0f), SquashScale(1f - 0.07f * tap + 0.04f * lift));
                ApplyBone(_spine, w, Vector3.zero, new Vector3(8f + 6f * tap, -8f + 8f * lift, 0f), Vector3.one);
                ApplyBone(_head, w, Vector3.zero, new Vector3(6f + 5f * tap, 4f * lift, 6f * lift), Vector3.one);

                ApplyArm(_armUpperL, _armLowerL, _sideSignL, w, liftUpDeg: 24f, swingForwardDeg: 58f, elbowBendDeg: 20f);
                ApplyArm(_armUpperR, _armLowerR, _sideSignR, w, liftUpDeg: 24f + 30f * lift - 14f * tap, swingForwardDeg: 46f + 26f * tap, elbowBendDeg: 18f);
                ApplySprout(w, 8f + 14f * tap - 10f * lift, 0f, 8f * lift);
                ApplyPropWristOffset(w, Vector3.zero, new Vector3(-18f * lift + 28f * tap, 0f, 0f));
                ApplyWorkDeform(w, tap * 16f, lift * 8f);

                if (allowParticles && tapIdx == 2 && u >= 0.56f && u <= 0.72f)
                {
                    TryEmitBeatBurst(cycleIdx * 4 + 0, new Color(1.00f, 0.88f, 0.42f, 1f), 3, 0.65f);
                }
            }
            else if (norm < 0.76f)
            {
                // Phase B: Fine circular polishing buff!
                float u = (norm - 0.48f) / 0.28f;
                float ang = u * Mathf.PI * 6f;
                float s = Mathf.Sin(ang);
                float c = Mathf.Cos(ang);

                ApplyBone(_pelvis, w, new Vector3(0.010f * s, 0.006f, 0.012f), new Vector3(8f, 6f * s, -4f * s), Vector3.one);
                ApplyBone(_spine, w, Vector3.zero, new Vector3(10f, 4f * s, 4f * c), Vector3.one);
                ApplyBone(_head, w, Vector3.zero, new Vector3(8f, 6f * s, 10f * c), Vector3.one);

                ApplyArm(_armUpperL, _armLowerL, _sideSignL, w, liftUpDeg: 24f, swingForwardDeg: 58f, elbowBendDeg: 22f);
                ApplyArm(_armUpperR, _armLowerR, _sideSignR, w, liftUpDeg: 26f + 12f * c, swingForwardDeg: 54f + 16f * s, elbowBendDeg: 20f);
                ApplySprout(w, 10f, 6f * s, 12f * c);
                ApplyPropWristOffset(w, Vector3.zero, new Vector3(12f * c, 12f * s, 10f * s));
                ApplyWorkDeform(w, 6f, 0f);
            }
            else
            {
                // Phase C: Pause, hold crafted piece up & tilt head curiously left/right to inspect!
                float u = (norm - 0.76f) / 0.24f;
                float env = Mathf.Sin(u * Mathf.PI);
                float tilt = Mathf.Sin(u * Mathf.PI * 2f);

                ApplyBone(_pelvis, w, new Vector3(0f, 0.014f * env, 0f), new Vector3(-4f * env, 14f * tilt, 0f), Vector3.one);
                ApplyBone(_spine, w, Vector3.zero, new Vector3(-2f * env, 10f * tilt, 6f * tilt), Vector3.one);
                ApplyBone(_head, w, Vector3.zero, new Vector3(4f * env, 12f * tilt, 24f * tilt), Vector3.one);

                ApplyArm(_armUpperL, _armLowerL, _sideSignL, w, liftUpDeg: 34f + 10f * env, swingForwardDeg: 54f, elbowBendDeg: 20f);
                ApplyArm(_armUpperR, _armLowerR, _sideSignR, w, liftUpDeg: 24f + 8f * env, swingForwardDeg: 44f, elbowBendDeg: 16f);
                ApplySprout(w, 6f * env, 10f * tilt, 22f * tilt);
                ApplyPropWristOffset(w, Vector3.zero, new Vector3(-8f * env, 10f * tilt, 12f * tilt));
                ApplyWorkDeform(w, 0f, 8f * env);
            }
        }

        // 5. ClerkWave (ShopCounter / PlazaBell — 柜台招揽/广场摇铃):
        //    Cheerful wide-out waving greeting -> bell-ring pull / counter serve -> welcome hop!
        //    At t = 0.19s (UiPolish probe): peak big welcoming right-arm wave!
        private void ApplyClerkWave(float t, float w, bool allowParticles)
        {
            const float period = 2.80f;
            int cycleIdx = Mathf.FloorToInt(t / period);
            float norm = (t % period) / period;

            if (norm < 0.58f)
            {
                float wave = Mathf.Sin(t * 8.4f);
                float bounce = Mathf.Abs(Mathf.Sin(t * 4.2f));
                float sway = Mathf.Sin(t * 2.1f);

                float dy = 0.028f * bounce;
                float sq = 0.94f + 0.10f * bounce;

                ApplyBone(_pelvis, w, new Vector3(0.014f * sway, dy, 0f), new Vector3(-4f * bounce, 14f * sway, -8f * sway), SquashScale(sq));
                ApplyBone(_spine, w, Vector3.zero, new Vector3(-4f * bounce, 8f * sway, 6f * sway), Vector3.one);
                ApplyBone(_head, w, Vector3.zero, new Vector3(-5f * bounce, -6f * sway, 14f * sway), Vector3.one);

                ApplyArm(_armUpperR, _armLowerR, _sideSignR, w, liftUpDeg: 46f + 14f * wave, swingForwardDeg: 38f + 18f * wave, elbowBendDeg: 10f);
                ApplyArm(_armUpperL, _armLowerL, _sideSignL, w, liftUpDeg: 16f + 12f * bounce, swingForwardDeg: 18f, elbowBendDeg: 10f);
                ApplyBone(_legUpperL, w, Vector3.zero, new Vector3(12f * bounce, 0f, 5f), Vector3.one);
                ApplyBone(_legUpperR, w, Vector3.zero, new Vector3(12f * bounce, 0f, -5f), Vector3.one);
                ApplySprout(w, -10f * bounce, 0f, 20f * wave);
                ApplyPropWristOffset(w, Vector3.zero, new Vector3(0f, 0f, 18f * wave));
                ApplyWorkDeform(w, (1f - bounce) * 10f, bounce * 14f);
            }
            else if (norm < 0.82f)
            {
                float u = (norm - 0.58f) / 0.24f;
                float reach = Mathf.Sin(u * Mathf.PI);

                ApplyBone(_pelvis, w, new Vector3(0f, 0f, 0.020f * reach), new Vector3(9f * reach, 0f, 0f), SquashScale(1f - 0.04f * reach));
                ApplyBone(_spine, w, Vector3.zero, new Vector3(10f * reach, 0f, 0f), Vector3.one);
                ApplyBone(_head, w, Vector3.zero, new Vector3(-6f * reach, 0f, 10f * Mathf.Sin(u * Mathf.PI * 2f)), Vector3.one);

                ApplyArm(_armUpperL, _armLowerL, _sideSignL, w, liftUpDeg: 22f + 14f * reach, swingForwardDeg: 46f + 22f * reach, elbowBendDeg: 12f);
                ApplyArm(_armUpperR, _armLowerR, _sideSignR, w, liftUpDeg: 22f + 14f * reach, swingForwardDeg: 46f + 22f * reach, elbowBendDeg: 12f);
                ApplySprout(w, 12f * reach, 0f, 12f * reach);
                ApplyPropWristOffset(w, Vector3.zero, new Vector3(14f * reach, 0f, 0f));
                ApplyWorkDeform(w, 8f * reach, 0f);
            }
            else
            {
                float u = (norm - 0.82f) / 0.18f;
                float hop = Mathf.Sin(u * Mathf.PI);

                ApplyBone(_pelvis, w, new Vector3(0f, 0.044f * hop, 0f), new Vector3(-7f * hop, 0f, 0f), SquashScale(1f + 0.11f * hop));
                ApplyBone(_spine, w, Vector3.zero, new Vector3(-6f * hop, 0f, 0f), Vector3.one);
                ApplyBone(_head, w, Vector3.zero, new Vector3(-8f * hop, 0f, 12f * Mathf.Sin(u * Mathf.PI * 2f)), Vector3.one);

                ApplyArm(_armUpperR, _armLowerR, _sideSignR, w, liftUpDeg: 28f + 32f * hop, swingForwardDeg: 34f, elbowBendDeg: 10f);
                ApplyArm(_armUpperL, _armLowerL, _sideSignL, w, liftUpDeg: 24f + 28f * hop, swingForwardDeg: 30f, elbowBendDeg: 10f);
                ApplySprout(w, -18f * hop, 0f, 18f * hop);
                ApplyPropWristOffset(w, Vector3.zero, Vector3.zero);
                ApplyWorkDeform(w, 0f, hop * 18f);

                if (allowParticles && u >= 0.30f && u <= 0.65f)
                {
                    TryEmitBeatBurst(cycleIdx * 4 + 0, new Color(1.00f, 0.90f, 0.45f, 1f), 2, 0.75f);
                }
            }
        }

        // 6. ResearchObserve (ResearchDesk — 研究院书桌科研):
        //    Rapid desk note-taking -> lifting & swirling flask to inspect -> "Eureka!" arms-up spark!
        //    At t = 2.02s (UiPolish probe): right at peak Eureka leap!
        private void ApplyResearchObserve(float t, float w, bool allowParticles)
        {
            const float period = 2.60f;
            int cycleIdx = Mathf.FloorToInt(t / period);
            float cycle = (t % period) / period;
            bool eureka = cycle > 0.66f;
            float eurekaT = eureka ? Mathf.Sin(((cycle - 0.66f) / 0.34f) * Mathf.PI) : 0f;

            if (!eureka && cycle < 0.38f)
            {
                // Phase A: Rapid desk note-taking!
                float scribble = Mathf.Sin(t * 14.0f);
                float nod = Mathf.Sin(t * 4.5f);

                ApplyBone(_pelvis, w, new Vector3(0f, 0.002f, 0.012f), new Vector3(8f, -10f, 0f), Vector3.one);
                ApplyBone(_spine, w, Vector3.zero, new Vector3(12f, -6f, 4f * scribble), Vector3.one);
                ApplyBone(_head, w, Vector3.zero, new Vector3(10f + 5f * nod, -4f, 8f * nod), Vector3.one);

                ApplyArm(_armUpperL, _armLowerL, _sideSignL, w, liftUpDeg: 20f, swingForwardDeg: 54f, elbowBendDeg: 20f);
                ApplyArm(_armUpperR, _armLowerR, _sideSignR, w, liftUpDeg: 22f + 8f * scribble, swingForwardDeg: 56f + 14f * scribble, elbowBendDeg: 22f);
                ApplySprout(w, 16f + 6f * nod, 0f, 10f * scribble);
                ApplyPropWristOffset(w, Vector3.zero, new Vector3(18f * scribble, 0f, 14f * scribble));
                ApplyWorkDeform(w, 6f, 0f);
            }
            else if (!eureka)
            {
                // Phase B: Lift & swirl flask circularly while inspecting curiously!
                float swirl = Mathf.Sin(t * 7.5f);
                float swirlC = Mathf.Cos(t * 7.5f);
                float ponder = Mathf.Sin(t * 2.6f);

                ApplyBone(_pelvis, w, new Vector3(0f, 0.008f, 0f), new Vector3(2f, 10f * ponder, 0f), Vector3.one);
                ApplyBone(_spine, w, Vector3.zero, new Vector3(4f, 6f * ponder, 6f * ponder), Vector3.one);
                ApplyBone(_head, w, Vector3.zero, new Vector3(4f + 4f * swirlC, 12f * ponder, 18f * ponder), Vector3.one);

                ApplyArm(_armUpperR, _armLowerR, _sideSignR, w, liftUpDeg: 40f + 6f * swirlC, swingForwardDeg: 52f + 8f * swirl, elbowBendDeg: 18f);
                ApplyArm(_armUpperL, _armLowerL, _sideSignL, w, liftUpDeg: 16f, swingForwardDeg: 24f, elbowBendDeg: 14f);
                ApplySprout(w, 8f, 8f * ponder, 18f * ponder);
                ApplyPropWristOffset(w, Vector3.zero, new Vector3(14f * swirlC, 0f, 16f * swirl));
                ApplyWorkDeform(w, 0f, 4f);
            }
            else
            {
                // Phase C: "Eureka!" joyful double-arm jump!
                float dy = 0.052f * eurekaT;
                float sq = 1f + 0.11f * eurekaT;

                ApplyBone(_pelvis, w, new Vector3(0f, dy, 0f), new Vector3(-7f * eurekaT, 0f, 0f), SquashScale(sq));
                ApplyBone(_spine, w, Vector3.zero, new Vector3(-8f * eurekaT, 0f, 0f), Vector3.one);
                ApplyBone(_head, w, Vector3.zero, new Vector3(-12f * eurekaT, 0f, 12f * Mathf.Sin(eurekaT * Mathf.PI)), Vector3.one);

                ApplyArm(_armUpperR, _armLowerR, _sideSignR, w, liftUpDeg: 38f + 22f * eurekaT, swingForwardDeg: 26f, elbowBendDeg: 4f);
                ApplyArm(_armUpperL, _armLowerL, _sideSignL, w, liftUpDeg: 14f + 46f * eurekaT, swingForwardDeg: 26f, elbowBendDeg: 4f);
                ApplySprout(w, -24f * eurekaT, 0f, 16f * eurekaT);
                ApplyPropWristOffset(w, Vector3.zero, new Vector3(-14f * eurekaT, 0f, 0f));
                ApplyWorkDeform(w, 0f, eurekaT * 24f);

                if (allowParticles && cycle >= 0.76f && cycle <= 0.88f)
                {
                    TryEmitBeatBurst(cycleIdx * 4 + 0, new Color(0.54f, 0.88f, 1.00f, 1f), 3, 0.90f);
                }
            }
        }

        // 7. CheerPlay (OnsenTub / festival — 欢呼蹦跳):
        private void ApplyCheerPlay(float t, float w, bool allowParticles)
        {
            float a = t * 5.6f;
            float s = Mathf.Sin(a);
            float hop = Mathf.Abs(s);

            float dy = 0.046f * hop;
            float sq = 0.93f + 0.13f * hop;

            ApplyBone(_pelvis, w, new Vector3(0.020f * s, dy, 0f), new Vector3(-6f * hop, 18f * s, -12f * s), SquashScale(sq));
            ApplyBone(_spine, w, Vector3.zero, new Vector3(-5f * hop, 10f * s, 9f * s), Vector3.one);
            ApplyBone(_head, w, Vector3.zero, new Vector3(-8f * hop, -6f * s, 16f * s), Vector3.one);

            float pumpL = Mathf.Clamp01(0.5f + 0.5f * s);
            float pumpR = 1f - pumpL;
            ApplyArm(_armUpperL, _armLowerL, _sideSignL, w, liftUpDeg: 22f + 38f * pumpL, swingForwardDeg: 30f + 16f * pumpL, elbowBendDeg: 8f);
            ApplyArm(_armUpperR, _armLowerR, _sideSignR, w, liftUpDeg: 22f + 38f * pumpR, swingForwardDeg: 30f + 16f * pumpR, elbowBendDeg: 8f);

            ApplyBone(_legUpperL, w, Vector3.zero, new Vector3(18f * pumpL - 8f * pumpR, 0f, 6f), Vector3.one);
            ApplyBone(_legUpperR, w, Vector3.zero, new Vector3(18f * pumpR - 8f * pumpL, 0f, -6f), Vector3.one);
            ApplySprout(w, -16f * hop, 12f * s, 22f * s);
            ApplyPropWristOffset(w, Vector3.zero, new Vector3(0f, 0f, 16f * s));
            ApplyWorkDeform(w, (1f - hop) * 10f, hop * 18f);

            if (allowParticles && hop > 0.92f)
            {
                int beat = Mathf.FloorToInt(t * 0.65f);
                TryEmitBeatBurst(beat, new Color(1.00f, 0.72f, 0.88f, 1f), 2, 0.85f);
            }
        }

        // 8. QuarryMine (QuarryOreVein — 采石挥镐):
        //    Dramatic wide overhead pickaxe wind-up & rock-face strike recoil -> bending to admire sparkling ore crystal!
        private void ApplyQuarryMine(float t, float w, bool allowParticles)
        {
            const float period = 2.60f;
            int cycleIdx = Mathf.FloorToInt(t / period);
            float norm = (t % period) / period;

            if (norm < 0.72f)
            {
                float u = norm / 0.72f;
                float windup = u < 0.50f ? Mathf.SmoothStep(0f, 1f, u / 0.50f)
                    : (u < 0.66f ? 1f - Mathf.SmoothStep(0f, 1f, (u - 0.50f) / 0.16f) : 0f);
                float strike = u < 0.50f ? 0f
                    : (u < 0.66f ? Mathf.SmoothStep(0f, 1f, (u - 0.50f) / 0.16f)
                    : Mathf.SmoothStep(1f, 0f, (u - 0.66f) / 0.34f));
                float recoil = u >= 0.66f ? Mathf.Sin(((u - 0.66f) / 0.34f) * Mathf.PI) : 0f;

                float dy = 0.032f * windup + 0.016f * recoil;
                float sq = 1f - 0.12f * strike + 0.08f * windup + 0.04f * recoil;
                float yaw = -26f * windup + 22f * strike;
                float pitch = -15f * windup + 20f * strike - 6f * recoil;

                ApplyBone(_pelvis, w, new Vector3(-0.014f * windup, dy, 0.018f * strike), new Vector3(pitch * 0.5f, yaw * 0.5f, -6f * windup), SquashScale(sq));
                ApplyBone(_spine, w, Vector3.zero, new Vector3(pitch * 0.6f, yaw * 0.65f, 0f), Vector3.one);
                ApplyBone(_head, w, Vector3.zero, new Vector3(-10f * windup + 6f * strike, -yaw * 0.35f, -8f * windup + 8f * strike), Vector3.one);

                ApplyArm(_armUpperR, _armLowerR, _sideSignR, w,
                    liftUpDeg: 22f + 48f * windup - 28f * strike + 10f * recoil,
                    swingForwardDeg: 18f + 56f * strike,
                    elbowBendDeg: 20f - 8f * strike);
                ApplyArm(_armUpperL, _armLowerL, _sideSignL, w,
                    liftUpDeg: 18f + 34f * windup - 16f * strike,
                    swingForwardDeg: 30f + 32f * strike,
                    elbowBendDeg: 18f);

                ApplyBone(_legUpperL, w, Vector3.zero, new Vector3(-12f * strike + 8f * windup, 0f, 8f), Vector3.one);
                ApplyBone(_legUpperR, w, Vector3.zero, new Vector3(-12f * strike + 8f * windup, 0f, -8f), Vector3.one);
                ApplySprout(w, -26f * windup + 34f * strike, -14f * windup + 12f * strike, 14f * strike);
                ApplyPropWristOffset(w, Vector3.zero, new Vector3(-28f * windup + 42f * strike, 0f, 12f * windup));
                ApplyWorkDeform(w, strike * 32f, windup * 18f);

                if (allowParticles && u >= 0.60f && u <= 0.72f)
                {
                    TryEmitBeatBurst(cycleIdx * 4 + 0, new Color(0.50f, 0.92f, 1.00f, 1f), 4, 0.70f);
                }
            }
            else
            {
                // Phase B: Bend forward admiring sparkling crystal ore!
                float u = (norm - 0.72f) / 0.28f;
                float admire = Mathf.Sin(u * Mathf.PI);
                float tilt = Mathf.Sin(u * Mathf.PI * 2f);

                ApplyBone(_pelvis, w, new Vector3(0f, 0.008f * admire, 0.016f * admire), new Vector3(12f * admire, 8f * tilt, 0f), SquashScale(1f - 0.04f * admire));
                ApplyBone(_spine, w, Vector3.zero, new Vector3(10f * admire, 6f * tilt, 4f * tilt), Vector3.one);
                ApplyBone(_head, w, Vector3.zero, new Vector3(-8f * admire, 10f * tilt, 18f * tilt), Vector3.one);

                ApplyArm(_armUpperR, _armLowerR, _sideSignR, w, liftUpDeg: 22f + 12f * admire, swingForwardDeg: 42f, elbowBendDeg: 18f);
                ApplyArm(_armUpperL, _armLowerL, _sideSignL, w, liftUpDeg: 20f + 10f * admire, swingForwardDeg: 40f, elbowBendDeg: 18f);
                ApplySprout(w, 8f * admire, 10f * tilt, 16f * tilt);
                ApplyPropWristOffset(w, Vector3.zero, Vector3.zero);
                ApplyWorkDeform(w, 0f, admire * 10f);
            }
        }

        // 9. TelescopePeer (ResearchTelescope — 望远镜观星):
        //    Lean forward squinting UP into eyepiece + turning focus knob -> turn to jot star notes -> discovery bounce!
        private void ApplyTelescopePeer(float t, float w, bool allowParticles)
        {
            const float period = 3.60f;
            int cycleIdx = Mathf.FloorToInt(t / period);
            float norm = (t % period) / period;

            if (norm < 0.52f)
            {
                float u = norm / 0.52f;
                float peer = Mathf.SmoothStep(0f, 1f, Mathf.Min(1f, u * 3.5f)) * Mathf.SmoothStep(0f, 1f, Mathf.Min(1f, (1f - u) * 3.5f));
                float knob = Mathf.Sin(u * Mathf.PI * 6f);

                ApplyBone(_pelvis, w, new Vector3(0f, 0f, 0.026f * peer), new Vector3(12f * peer, 4f * knob, 0f), SquashScale(1f - 0.03f * peer));
                ApplyBone(_spine, w, Vector3.zero, new Vector3(14f * peer, 4f * knob, 3f * knob), Vector3.one);
                ApplyBone(_head, w, Vector3.zero, new Vector3(-24f * peer + 3f * knob, 6f * knob, 10f * peer), Vector3.one);

                ApplyArm(_armUpperR, _armLowerR, _sideSignR, w, liftUpDeg: 36f * peer + 12f + 4f * knob, swingForwardDeg: 58f * peer + 18f, elbowBendDeg: 22f);
                ApplyArm(_armUpperL, _armLowerL, _sideSignL, w, liftUpDeg: 28f * peer + 10f, swingForwardDeg: 48f * peer + 16f, elbowBendDeg: 20f);
                ApplyBone(_legUpperL, w, Vector3.zero, new Vector3(-10f * peer, 0f, 5f), Vector3.one);
                ApplyBone(_legUpperR, w, Vector3.zero, new Vector3(-10f * peer, 0f, -5f), Vector3.one);
                ApplySprout(w, -18f * peer, 6f * knob, 10f * knob);
                ApplyPropWristOffset(w, Vector3.zero, new Vector3(-12f * peer, 0f, 22f * knob));
                ApplyWorkDeform(w, 6f * peer, 0f);
            }
            else if (norm < 0.82f)
            {
                float u = (norm - 0.52f) / 0.30f;
                float turn = Mathf.Sin(u * Mathf.PI);
                float scribble = Mathf.Sin(u * Mathf.PI * 10f);

                ApplyBone(_pelvis, w, new Vector3(-0.014f * turn, 0.002f, 0f), new Vector3(5f * turn, -26f * turn, 0f), Vector3.one);
                ApplyBone(_spine, w, Vector3.zero, new Vector3(9f * turn, -12f * turn, 4f * scribble), Vector3.one);
                ApplyBone(_head, w, Vector3.zero, new Vector3(10f * turn + 4f * scribble, -6f * turn, 10f * turn), Vector3.one);

                ApplyArm(_armUpperL, _armLowerL, _sideSignL, w, liftUpDeg: 24f, swingForwardDeg: 56f, elbowBendDeg: 22f);
                ApplyArm(_armUpperR, _armLowerR, _sideSignR, w, liftUpDeg: 26f + 10f * scribble, swingForwardDeg: 56f + 14f * scribble, elbowBendDeg: 20f);
                ApplySprout(w, 12f * turn + 6f * scribble, -10f * turn, 10f * scribble);
                ApplyPropWristOffset(w, Vector3.zero, new Vector3(20f * scribble, 0f, 14f * scribble));
                ApplyWorkDeform(w, 6f * turn, 0f);
            }
            else
            {
                float u = (norm - 0.82f) / 0.18f;
                float hop = Mathf.Sin(u * Mathf.PI);

                ApplyBone(_pelvis, w, new Vector3(0f, 0.050f * hop, 0f), new Vector3(-8f * hop, 0f, 0f), SquashScale(1f + 0.13f * hop));
                ApplyBone(_spine, w, Vector3.zero, new Vector3(-8f * hop, 0f, 0f), Vector3.one);
                ApplyBone(_head, w, Vector3.zero, new Vector3(-14f * hop, 0f, 14f * Mathf.Sin(u * Mathf.PI * 2f)), Vector3.one);

                ApplyArm(_armUpperL, _armLowerL, _sideSignL, w, liftUpDeg: 20f + 42f * hop, swingForwardDeg: 28f, elbowBendDeg: 8f);
                ApplyArm(_armUpperR, _armLowerR, _sideSignR, w, liftUpDeg: 20f + 42f * hop, swingForwardDeg: 28f, elbowBendDeg: 8f);
                ApplyBone(_legUpperL, w, Vector3.zero, new Vector3(16f * hop, 0f, 6f), Vector3.one);
                ApplyBone(_legUpperR, w, Vector3.zero, new Vector3(16f * hop, 0f, -6f), Vector3.one);
                ApplySprout(w, -24f * hop, 0f, 20f * hop);
                ApplyPropWristOffset(w, Vector3.zero, new Vector3(-16f * hop, 0f, 0f));
                ApplyWorkDeform(w, 0f, hop * 24f);

                if (allowParticles && u >= 0.30f && u <= 0.65f)
                {
                    TryEmitBeatBurst(cycleIdx * 4 + 0, new Color(0.68f, 0.82f, 1.00f, 1f), 3, 0.95f);
                }
            }
        }

        // 10. CozySleepBed (CottageBed — 住宅软床安睡):
        //     Naturally reclined cozy sleep resting back onto the pillow & mattress (pelvis localPos.y >= 0, zero bed/headboard clipping)!
        private void ApplyCozySleepBed(float t, float w, bool allowParticles)
        {
            float breath = Mathf.Sin(t * 2.1f);
            float breath01 = 0.5f + 0.5f * breath;
            float sway = Mathf.Sin(t * 1.05f);

            float dy = 0.008f + 0.012f * breath01;
            float sq = 0.94f + 0.08f * breath01;

            // The bed controls the full body rotation. Keep breathing local to the mattress.
            ApplyBone(_pelvis, w, new Vector3(0f, 0f, dy), Vector3.zero, SquashScale(sq));
            ApplyBone(_spine, w, Vector3.zero, new Vector3(2f * breath, 0, 0), Vector3.one);
            ApplyBone(_head, w, Vector3.zero, new Vector3(-2f * breath, 6f * sway, 3f), Vector3.one);

            ApplyArm(_armUpperL, _armLowerL, _sideSignL, w, liftUpDeg: 18f + 3f * breath, swingForwardDeg: 38f, elbowBendDeg: 38f);
            ApplyArm(_armUpperR, _armLowerR, _sideSignR, w, liftUpDeg: 18f + 3f * breath, swingForwardDeg: 38f, elbowBendDeg: 38f);
            ApplyBone(_legUpperL, w, Vector3.zero, new Vector3(-24f, 0f, 7f), Vector3.one);
            ApplyBone(_legUpperR, w, Vector3.zero, new Vector3(-24f, 0f, -7f), Vector3.one);
            ApplySprout(w, 12f + 6f * breath, 0f, 10f * sway);
            ApplyPropWristOffset(w, Vector3.zero, Vector3.zero);
            ApplyWorkDeform(w, (1f - breath01) * 16f, breath01 * 12f);

            if (allowParticles && breath > 0.94f)
            {
                int beat = Mathf.FloorToInt(t * 0.34f);
                TryEmitBeatBurst(beat, new Color(0.76f, 0.88f, 1.00f, 1f), 2, 0.85f);
            }
        }

        // 11. CottageLounge (CottageTable — 小屋茶桌小憩):
        private void ApplySnack(float t, float w)
        {
            float phase = Mathf.Repeat(t, 1.2f) / 1.2f;
            float bite = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(1f - Mathf.Abs(phase - 0.32f) * 3.2f));
            float chew = phase > 0.42f ? Mathf.Sin((phase - 0.42f) * 32f) * Mathf.Sin((phase - 0.42f) * 5.42f) : 0f;
            ApplyBone(_pelvis, w, Vector3.zero, Vector3.zero, SquashScale(1f - 0.055f * bite + 0.025f * chew));
            ApplyBone(_head, w, Vector3.zero, new Vector3(13f * bite + 5f * chew, 0f, 3f * chew), Vector3.one);
            ApplyArm(_armUpperR, _armLowerR, _sideSignR, w, 22f + 32f * bite, 42f + 24f * bite, 25f + 24f * bite);
            ApplyArm(_armUpperL, _armLowerL, _sideSignL, w, 22f + 32f * bite, 42f + 24f * bite, 25f + 24f * bite);
            ApplySprout(w, -8f * bite, 0f, 8f * chew);
        }

        private void ApplyCottageLounge(float t, float w)
        {
            float sway = Mathf.Sin(t * 1.9f);
            float sip = Mathf.Clamp01(Mathf.Sin(t * 1.25f) * 1.4f - 0.3f);

            ApplyBone(_pelvis, w, new Vector3(0.010f * sway, 0.008f * Mathf.Abs(sway), 0f), new Vector3(4f, 8f * sway, -5f * sway), SquashScale(0.98f + 0.03f * Mathf.Abs(sway)));
            ApplyBone(_spine, w, Vector3.zero, new Vector3(4f - 4f * sip, 5f * sway, 4f * sway), Vector3.one);
            ApplyBone(_head, w, Vector3.zero, new Vector3(4f - 8f * sip, -4f * sway, 10f * sway), Vector3.one);

            ApplyArm(_armUpperR, _armLowerR, _sideSignR, w, liftUpDeg: 22f + 22f * sip, swingForwardDeg: 46f + 12f * sip, elbowBendDeg: 22f);
            ApplyArm(_armUpperL, _armLowerL, _sideSignL, w, liftUpDeg: 14f, swingForwardDeg: 32f, elbowBendDeg: 16f);
            ApplySprout(w, 4f - 8f * sip, 0f, 12f * sway);
            ApplyPropWristOffset(w, Vector3.zero, new Vector3(-16f * sip, 0f, 0f));
            ApplyWorkDeform(w, 4f, 6f * sip);
        }

        // 12. WarehouseCarry (WarehouseCrates — 仓库搬箱堆垛 + 货架盘点):
        //     Phase A: deep squat grasping heavy crate -> lift & pivot smoothly to stack onto shelf with settling bounce;
        //     Phase B: hold clipboard/ledger with left arm while right hand & head count/point along shelf columns left-to-right -> check off nod & shoulder roll!
        private void ApplyWarehouseCarry(float t, float w, bool allowParticles)
        {
            const float period = 3.80f;
            int cycleIdx = Mathf.FloorToInt(t / period);
            float norm = (t % period) / period;

            if (norm < 0.22f)
            {
                // Phase A1: Deep squat grasping heavy crate with both hands!
                float u = norm / 0.22f;
                float squat = Mathf.Sin(u * Mathf.PI);

                ApplyBone(_pelvis, w, new Vector3(0f, 0f, 0.018f * squat), new Vector3(22f * squat, 0f, 0f), SquashScale(1f - 0.11f * squat));
                ApplyBone(_spine, w, Vector3.zero, new Vector3(18f * squat, 0f, 0f), Vector3.one);
                ApplyBone(_head, w, Vector3.zero, new Vector3(-14f * squat, 0f, 0f), Vector3.one);

                ApplyArm(_armUpperL, _armLowerL, _sideSignL, w, liftUpDeg: -6f * squat + 14f, swingForwardDeg: 62f, elbowBendDeg: 18f);
                ApplyArm(_armUpperR, _armLowerR, _sideSignR, w, liftUpDeg: -6f * squat + 14f, swingForwardDeg: 62f, elbowBendDeg: 18f);
                ApplyBone(_legUpperL, w, Vector3.zero, new Vector3(-14f * squat, 0f, 7f), Vector3.one);
                ApplyBone(_legUpperR, w, Vector3.zero, new Vector3(-14f * squat, 0f, -7f), Vector3.one);
                ApplySprout(w, 22f * squat, 0f, 0f);
                ApplyPropWristOffset(w, Vector3.zero, Vector3.zero);
                ApplyWorkDeform(w, squat * 22f, 0f);
            }
            else if (norm < 0.50f)
            {
                // Phase A2: Lift crate & pivot smoothly to stack onto shelf with settling bounce!
                float u = (norm - 0.22f) / 0.28f;
                float pivot = Mathf.Sin(u * Mathf.PI);
                float hoist = Mathf.Sin(u * Mathf.PI * 0.85f);
                float settle = u > 0.65f ? Mathf.Sin(((u - 0.65f) / 0.35f) * Mathf.PI) : 0f;

                ApplyBone(_pelvis, w, new Vector3(0.022f * pivot, 0.028f * hoist + 0.010f * settle, 0.016f * settle), new Vector3(-6f * hoist + 8f * settle, 36f * pivot, -6f * pivot), SquashScale(1f + 0.08f * hoist - 0.08f * settle));
                ApplyBone(_spine, w, Vector3.zero, new Vector3(-6f * hoist + 6f * settle, 18f * pivot, 4f * pivot), Vector3.one);
                ApplyBone(_head, w, Vector3.zero, new Vector3(-6f * hoist, -8f * pivot, 8f * pivot), Vector3.one);

                ApplyArm(_armUpperL, _armLowerL, _sideSignL, w, liftUpDeg: 32f + 22f * hoist, swingForwardDeg: 58f, elbowBendDeg: 20f);
                ApplyArm(_armUpperR, _armLowerR, _sideSignR, w, liftUpDeg: 32f + 22f * hoist, swingForwardDeg: 58f, elbowBendDeg: 20f);
                ApplySprout(w, -14f * hoist + 12f * settle, 14f * pivot, 12f * pivot);
                ApplyPropWristOffset(w, Vector3.zero, Vector3.zero);
                ApplyWorkDeform(w, settle * 18f, hoist * 12f);
            }
            else if (norm < 0.86f)
            {
                // Phase B: Hold clipboard/ledger in left arm while right hand & head count/point left-to-right!
                float u = (norm - 0.50f) / 0.36f;
                float scan = Mathf.Lerp(-1f, 1f, u); // left -> center -> right
                float pointPulse = Mathf.Abs(Mathf.Sin(u * Mathf.PI * 3f));

                ApplyBone(_pelvis, w, new Vector3(0.010f * scan, 0.008f * pointPulse, 0f), new Vector3(2f, 20f * scan, 0f), Vector3.one);
                ApplyBone(_spine, w, Vector3.zero, new Vector3(3f, 14f * scan, 0f), Vector3.one);
                ApplyBone(_head, w, Vector3.zero, new Vector3(-6f + 10f * pointPulse, 16f * scan, 8f * scan), Vector3.one);

                // Left arm cradles ledger; right arm points briskly across shelf columns!
                ApplyArm(_armUpperL, _armLowerL, _sideSignL, w, liftUpDeg: 24f, swingForwardDeg: 52f, elbowBendDeg: 28f);
                ApplyArm(_armUpperR, _armLowerR, _sideSignR, w, liftUpDeg: 32f + 14f * pointPulse, swingForwardDeg: 54f + 16f * pointPulse, elbowBendDeg: 8f);
                ApplySprout(w, 8f * pointPulse, 14f * scan, 10f * scan);
                ApplyPropWristOffset(w, Vector3.zero, new Vector3(16f * pointPulse, 0f, 0f));
                ApplyWorkDeform(w, 0f, 6f * pointPulse);
            }
            else
            {
                // Phase C: Check-off nod & happy shoulder roll!
                float u = (norm - 0.86f) / 0.14f;
                float hop = Mathf.Sin(u * Mathf.PI);
                float roll = Mathf.Sin(u * Mathf.PI * 2f);

                ApplyBone(_pelvis, w, new Vector3(0f, 0.032f * hop, 0f), new Vector3(-4f * hop, 0f, 8f * roll), SquashScale(1f + 0.08f * hop));
                ApplyBone(_spine, w, Vector3.zero, new Vector3(-4f * hop, 0f, -8f * roll), Vector3.one);
                ApplyBone(_head, w, Vector3.zero, new Vector3(14f * hop, 0f, 10f * roll), Vector3.one);

                ApplyArm(_armUpperL, _armLowerL, _sideSignL, w, liftUpDeg: 26f + 14f * hop, swingForwardDeg: 40f, elbowBendDeg: 22f);
                ApplyArm(_armUpperR, _armLowerR, _sideSignR, w, liftUpDeg: 38f + 16f * hop, swingForwardDeg: 42f, elbowBendDeg: 18f);
                ApplySprout(w, 16f * hop, 0f, 16f * roll);
                ApplyPropWristOffset(w, Vector3.zero, Vector3.zero);
                ApplyWorkDeform(w, 0f, hop * 14f);

                if (allowParticles && u >= 0.30f && u <= 0.65f)
                {
                    TryEmitBeatBurst(cycleIdx * 4 + 0, new Color(0.96f, 0.84f, 0.56f, 1f), 2, 0.78f);
                }
            }
        }

        // 13. OvenBake (BakeryOven — 面包炉烘焙):
        //     Slide baker's peel straight into brick oven -> bend & peek warmly at glow -> pull out & lift golden loaf!
        private void ApplyOvenBake(float t, float w, bool allowParticles)
        {
            const float period = 3.40f;
            int cycleIdx = Mathf.FloorToInt(t / period);
            float norm = (t % period) / period;

            if (norm < 0.36f)
            {
                // Phase A: Slide long baker's peel straight forward into brick oven!
                float u = norm / 0.36f;
                float slide = Mathf.Sin(u * Mathf.PI);

                ApplyBone(_pelvis, w, new Vector3(0f, 0.004f, 0.036f * slide), new Vector3(12f * slide, 0f, 0f), SquashScale(1f - 0.04f * slide));
                ApplyBone(_spine, w, Vector3.zero, new Vector3(14f * slide, 0f, 0f), Vector3.one);
                ApplyBone(_head, w, Vector3.zero, new Vector3(-8f * slide, 0f, 0f), Vector3.one);

                ApplyArm(_armUpperL, _armLowerL, _sideSignL, w, liftUpDeg: 18f + 8f * slide, swingForwardDeg: 46f + 30f * slide, elbowBendDeg: 16f - 10f * slide);
                ApplyArm(_armUpperR, _armLowerR, _sideSignR, w, liftUpDeg: 18f + 8f * slide, swingForwardDeg: 46f + 30f * slide, elbowBendDeg: 16f - 10f * slide);
                ApplySprout(w, 16f * slide, 0f, 0f);
                ApplyPropWristOffset(w, new Vector3(0f, 0f, 0.03f * slide), new Vector3(-6f * slide, 0f, 0f));
                ApplyWorkDeform(w, 8f * slide, 0f);
            }
            else if (norm < 0.66f)
            {
                // Phase B: Bend & peek warmly at baking glow inside oven!
                float u = (norm - 0.36f) / 0.30f;
                float peek = Mathf.Sin(u * Mathf.PI);
                float tilt = Mathf.Sin(u * Mathf.PI * 2f);

                ApplyBone(_pelvis, w, new Vector3(0.014f * tilt, 0.004f, 0.018f * peek), new Vector3(16f * peek, 10f * tilt, -6f * tilt), SquashScale(1f - 0.05f * peek));
                ApplyBone(_spine, w, Vector3.zero, new Vector3(14f * peek, 8f * tilt, 4f * tilt), Vector3.one);
                ApplyBone(_head, w, Vector3.zero, new Vector3(-12f * peek, 6f * tilt, 18f * tilt), Vector3.one);

                ApplyArm(_armUpperL, _armLowerL, _sideSignL, w, liftUpDeg: 12f, swingForwardDeg: 32f, elbowBendDeg: 22f);
                ApplyArm(_armUpperR, _armLowerR, _sideSignR, w, liftUpDeg: 12f, swingForwardDeg: 32f, elbowBendDeg: 22f);
                ApplySprout(w, 18f * peek, 8f * tilt, 16f * tilt);
                ApplyPropWristOffset(w, Vector3.zero, Vector3.zero);
                ApplyWorkDeform(w, 10f * peek, 0f);
            }
            else
            {
                // Phase C: Pull out & lift fresh golden loaf HIGH proudly with warm sparkle!
                float u = (norm - 0.66f) / 0.34f;
                float lift = Mathf.Sin(u * Mathf.PI);
                float wiggle = Mathf.Sin(u * Mathf.PI * 3f);

                ApplyBone(_pelvis, w, new Vector3(0f, 0.048f * lift, -0.010f * lift), new Vector3(-8f * lift, -8f * lift, 6f * wiggle), SquashScale(1f + 0.12f * lift));
                ApplyBone(_spine, w, Vector3.zero, new Vector3(-8f * lift, 0f, -4f * wiggle), Vector3.one);
                ApplyBone(_head, w, Vector3.zero, new Vector3(-12f * lift, 0f, 12f * wiggle), Vector3.one);

                ApplyArm(_armUpperL, _armLowerL, _sideSignL, w, liftUpDeg: 24f + 42f * lift, swingForwardDeg: 38f, elbowBendDeg: 10f);
                ApplyArm(_armUpperR, _armLowerR, _sideSignR, w, liftUpDeg: 24f + 42f * lift, swingForwardDeg: 38f, elbowBendDeg: 10f);
                ApplyBone(_legUpperL, w, Vector3.zero, new Vector3(14f * lift, 0f, 6f), Vector3.one);
                ApplyBone(_legUpperR, w, Vector3.zero, new Vector3(14f * lift, 0f, -6f), Vector3.one);
                ApplySprout(w, -22f * lift, 0f, 20f * wiggle);
                ApplyPropWristOffset(w, new Vector3(0f, 0.03f * lift, 0f), new Vector3(-18f * lift, 0f, 10f * wiggle));
                ApplyWorkDeform(w, 0f, lift * 22f);

                if (allowParticles && u >= 0.35f && u <= 0.62f)
                {
                    TryEmitBeatBurst(cycleIdx * 4 + 0, new Color(1.00f, 0.84f, 0.36f, 1f), 3, 0.85f);
                }
            }
        }

        // 14. CafePour (CafeEspresso — 咖啡拉花手冲):
        //     Graceful steady left-hand cup hold + high right-hand circular pour-over swirl drawing latte art
        //     -> gentle aromatic sniff -> counter serve!
        private void ApplyCafePour(float t, float w, bool allowParticles)
        {
            const float period = 3.40f;
            int cycleIdx = Mathf.FloorToInt(t / period);
            float norm = (t % period) / period;

            if (norm < 0.56f)
            {
                // Phase A: High graceful pour-over latte-art swirl!
                float u = norm / 0.56f;
                float swirlAng = u * Mathf.PI * 6f;
                float swS = Mathf.Sin(swirlAng);
                float swC = Mathf.Cos(swirlAng);

                ApplyBone(_pelvis, w, new Vector3(0.010f * swS, 0.008f, 0.012f), new Vector3(5f, -6f + 6f * swS, -4f * swS), Vector3.one);
                ApplyBone(_spine, w, Vector3.zero, new Vector3(7f, -4f + 5f * swS, 4f * swC), Vector3.one);
                ApplyBone(_head, w, Vector3.zero, new Vector3(10f, 4f * swS, 14f + 4f * swC), Vector3.one);

                // Left hand holds espresso cup rock-steady; right hand pours from high in delicate circles!
                ApplyArm(_armUpperL, _armLowerL, _sideSignL, w, liftUpDeg: 22f, swingForwardDeg: 58f, elbowBendDeg: 26f);
                ApplyArm(_armUpperR, _armLowerR, _sideSignR, w, liftUpDeg: 48f + 7f * swC, swingForwardDeg: 56f + 10f * swS, elbowBendDeg: 18f);
                ApplySprout(w, 8f, 6f * swS, 12f * swC);
                ApplyPropWristOffset(w, Vector3.zero, new Vector3(28f + 8f * swC, 0f, -18f + 8f * swS));
                ApplyWorkDeform(w, 4f, 6f);

                if (allowParticles && u >= 0.45f && u <= 0.62f)
                {
                    TryEmitBeatBurst(cycleIdx * 4 + 0, new Color(1.00f, 0.94f, 0.84f, 1f), 2, 0.72f);
                }
            }
            else if (norm < 0.78f)
            {
                // Phase B: Gentle aromatic coffee sniff!
                float u = (norm - 0.56f) / 0.22f;
                float sniff = Mathf.Sin(u * Mathf.PI);

                ApplyBone(_pelvis, w, new Vector3(0f, 0.014f * sniff, 0f), new Vector3(-6f * sniff, 0f, 6f * sniff), SquashScale(1f + 0.05f * sniff));
                ApplyBone(_spine, w, Vector3.zero, new Vector3(-5f * sniff, 0f, 4f * sniff), Vector3.one);
                ApplyBone(_head, w, Vector3.zero, new Vector3(-12f * sniff, 0f, 16f * sniff), Vector3.one);

                ApplyArm(_armUpperL, _armLowerL, _sideSignL, w, liftUpDeg: 32f + 12f * sniff, swingForwardDeg: 54f, elbowBendDeg: 28f);
                ApplyArm(_armUpperR, _armLowerR, _sideSignR, w, liftUpDeg: 24f, swingForwardDeg: 36f, elbowBendDeg: 18f);
                ApplySprout(w, -14f * sniff, 0f, 16f * sniff);
                ApplyPropWristOffset(w, Vector3.zero, new Vector3(-8f * sniff, 0f, 0f));
                ApplyWorkDeform(w, 0f, 10f * sniff);
            }
            else
            {
                // Phase C: Smooth barista serve across counter!
                float u = (norm - 0.78f) / 0.22f;
                float serve = Mathf.Sin(u * Mathf.PI);

                ApplyBone(_pelvis, w, new Vector3(0f, 0.012f * serve, 0.024f * serve), new Vector3(8f * serve, 10f * serve, 0f), SquashScale(1f + 0.04f * serve));
                ApplyBone(_spine, w, Vector3.zero, new Vector3(8f * serve, 6f * serve, 0f), Vector3.one);
                ApplyBone(_head, w, Vector3.zero, new Vector3(-4f * serve, -4f * serve, 10f * serve), Vector3.one);

                ApplyArm(_armUpperL, _armLowerL, _sideSignL, w, liftUpDeg: 22f + 10f * serve, swingForwardDeg: 54f + 22f * serve, elbowBendDeg: 12f);
                ApplyArm(_armUpperR, _armLowerR, _sideSignR, w, liftUpDeg: 26f + 14f * serve, swingForwardDeg: 42f + 14f * serve, elbowBendDeg: 12f);
                ApplySprout(w, 8f * serve, 6f * serve, 14f * serve);
                ApplyPropWristOffset(w, Vector3.zero, Vector3.zero);
                ApplyWorkDeform(w, 0f, 8f * serve);
            }
        }

        // 15. OrchardPick (OrchardTree — 果园踮脚摘果):
        //     Tiptoe reaching HIGH overhead left & right plucking fruit -> crouch placing gently into basket -> cheerful nod!
        private void ApplyOrchardPick(float t, float w, bool allowParticles)
        {
            const float period = 3.20f;
            int cycleIdx = Mathf.FloorToInt(t / period);
            float norm = (t % period) / period;

            if (norm < 0.52f)
            {
                // Phase A: Tiptoe reaching HIGH overhead left & right plucking fruit!
                float u = norm / 0.52f;
                float side = Mathf.Sin(u * Mathf.PI * 2f);
                float pluckL = Mathf.Clamp01(0.5f + 0.5f * side);
                float pluckR = 1f - pluckL;
                float tiptoe = Mathf.SmoothStep(0f, 1f, Mathf.Min(1f, u * 4f)) * Mathf.SmoothStep(0f, 1f, Mathf.Min(1f, (1f - u) * 4f));

                ApplyBone(_pelvis, w, new Vector3(0.016f * side, 0.036f * tiptoe, 0.010f * tiptoe), new Vector3(-8f * tiptoe, 12f * side, -8f * side), SquashScale(1f + 0.11f * tiptoe));
                ApplyBone(_spine, w, Vector3.zero, new Vector3(-10f * tiptoe, 8f * side, 6f * side), Vector3.one);
                // Tilt head UPWARD gazing at high fruit!
                ApplyBone(_head, w, Vector3.zero, new Vector3(-20f * tiptoe, 8f * side, 10f * side), Vector3.one);

                ApplyArm(_armUpperL, _armLowerL, _sideSignL, w, liftUpDeg: 28f + 40f * pluckL * tiptoe, swingForwardDeg: 38f + 16f * pluckL, elbowBendDeg: 8f);
                ApplyArm(_armUpperR, _armLowerR, _sideSignR, w, liftUpDeg: 28f + 40f * pluckR * tiptoe, swingForwardDeg: 38f + 16f * pluckR, elbowBendDeg: 8f);
                ApplyBone(_legUpperL, w, Vector3.zero, new Vector3(12f * tiptoe, 0f, 4f), Vector3.one);
                ApplyBone(_legUpperR, w, Vector3.zero, new Vector3(12f * tiptoe, 0f, -4f), Vector3.one);
                ApplySprout(w, -20f * tiptoe, 8f * side, 16f * side);
                ApplyPropWristOffset(w, Vector3.zero, new Vector3(-18f * pluckR, 0f, 14f * side));
                ApplyWorkDeform(w, 0f, tiptoe * 20f);
            }
            else if (norm < 0.82f)
            {
                // Phase B: Crouch gently placing harvested fruit into basket!
                float u = (norm - 0.52f) / 0.30f;
                float crouch = Mathf.Sin(u * Mathf.PI);

                ApplyBone(_pelvis, w, new Vector3(0f, 0f, 0.020f * crouch), new Vector3(20f * crouch, 0f, 0f), SquashScale(1f - 0.09f * crouch));
                ApplyBone(_spine, w, Vector3.zero, new Vector3(18f * crouch, 0f, 0f), Vector3.one);
                ApplyBone(_head, w, Vector3.zero, new Vector3(-10f * crouch, 0f, 6f * crouch), Vector3.one);

                ApplyArm(_armUpperL, _armLowerL, _sideSignL, w, liftUpDeg: -6f * crouch + 12f, swingForwardDeg: 58f, elbowBendDeg: 18f);
                ApplyArm(_armUpperR, _armLowerR, _sideSignR, w, liftUpDeg: -6f * crouch + 12f, swingForwardDeg: 58f, elbowBendDeg: 18f);
                ApplyBone(_legUpperL, w, Vector3.zero, new Vector3(-14f * crouch, 0f, 6f), Vector3.one);
                ApplyBone(_legUpperR, w, Vector3.zero, new Vector3(-14f * crouch, 0f, -6f), Vector3.one);
                ApplySprout(w, 22f * crouch, 0f, 0f);
                ApplyPropWristOffset(w, Vector3.zero, new Vector3(18f * crouch, 0f, 0f));
                ApplyWorkDeform(w, crouch * 16f, 0f);
            }
            else
            {
                // Phase C: Cheerful proud nod + berry sparkle!
                float u = (norm - 0.82f) / 0.18f;
                float hop = Mathf.Sin(u * Mathf.PI);

                ApplyBone(_pelvis, w, new Vector3(0f, 0.036f * hop, 0f), new Vector3(-5f * hop, 0f, 0f), SquashScale(1f + 0.09f * hop));
                ApplyBone(_spine, w, Vector3.zero, new Vector3(-4f * hop, 0f, 0f), Vector3.one);
                ApplyBone(_head, w, Vector3.zero, new Vector3(14f * Mathf.Sin(u * Mathf.PI * 2f), 0f, 10f * hop), Vector3.one);

                ApplyArm(_armUpperL, _armLowerL, _sideSignL, w, liftUpDeg: 24f + 22f * hop, swingForwardDeg: 34f, elbowBendDeg: 12f);
                ApplyArm(_armUpperR, _armLowerR, _sideSignR, w, liftUpDeg: 24f + 22f * hop, swingForwardDeg: 34f, elbowBendDeg: 12f);
                ApplySprout(w, -14f * hop, 0f, 16f * hop);
                ApplyPropWristOffset(w, Vector3.zero, Vector3.zero);
                ApplyWorkDeform(w, 0f, hop * 16f);

                if (allowParticles && u >= 0.30f && u <= 0.65f)
                {
                    TryEmitBeatBurst(cycleIdx * 4 + 0, new Color(1.00f, 0.48f, 0.62f, 1f), 3, 0.82f);
                }
            }
        }

        // 16. RanchTend (RanchPen — 牧场挤奶喂草):
        //     Rhythmic crouched alternating-hand milking -> stand up to pat happily -> cheerful hay toss!
        private void ApplyRanchTend(float t, float w, bool allowParticles)
        {
            const float period = 3.20f;
            int cycleIdx = Mathf.FloorToInt(t / period);
            float norm = (t % period) / period;

            if (norm < 0.54f)
            {
                // Phase A: Rhythmic crouched alternating-hand milking!
                float u = norm / 0.54f;
                float alt = Mathf.Sin(u * Mathf.PI * 8f);
                float pullL = 0.5f + 0.5f * alt;
                float pullR = 1f - pullL;

                ApplyBone(_pelvis, w, new Vector3(0.012f * alt, 0.006f * Mathf.Abs(alt), 0.016f), new Vector3(16f, 8f * alt, -7f * alt), SquashScale(0.95f + 0.04f * Mathf.Abs(alt)));
                ApplyBone(_spine, w, Vector3.zero, new Vector3(14f, 6f * alt, 5f * alt), Vector3.one);
                ApplyBone(_head, w, Vector3.zero, new Vector3(-8f, -4f * alt, 10f * alt), Vector3.one);

                ApplyArm(_armUpperL, _armLowerL, _sideSignL, w, liftUpDeg: 4f + 22f * pullL, swingForwardDeg: 58f, elbowBendDeg: 22f);
                ApplyArm(_armUpperR, _armLowerR, _sideSignR, w, liftUpDeg: 4f + 22f * pullR, swingForwardDeg: 58f, elbowBendDeg: 22f);
                ApplyBone(_legUpperL, w, Vector3.zero, new Vector3(-12f, 0f, 7f), Vector3.one);
                ApplyBone(_legUpperR, w, Vector3.zero, new Vector3(-12f, 0f, -7f), Vector3.one);
                ApplySprout(w, 14f, 6f * alt, 14f * alt);
                ApplyPropWristOffset(w, Vector3.zero, new Vector3(16f * alt, 0f, 0f));
                ApplyWorkDeform(w, 12f, 0f);
            }
            else if (norm < 0.78f)
            {
                // Phase B: Stand up & pat animals warmly!
                float u = (norm - 0.54f) / 0.24f;
                float pat = Mathf.Abs(Mathf.Sin(u * Mathf.PI * 3f));

                ApplyBone(_pelvis, w, new Vector3(0f, 0.016f * pat, 0.010f), new Vector3(4f, 10f, 0f), SquashScale(1f + 0.04f * pat));
                ApplyBone(_spine, w, Vector3.zero, new Vector3(5f, 6f, 0f), Vector3.one);
                ApplyBone(_head, w, Vector3.zero, new Vector3(-2f, 4f, 16f), Vector3.one);

                ApplyArm(_armUpperR, _armLowerR, _sideSignR, w, liftUpDeg: 26f + 16f * pat, swingForwardDeg: 54f, elbowBendDeg: 14f);
                ApplyArm(_armUpperL, _armLowerL, _sideSignL, w, liftUpDeg: 14f, swingForwardDeg: 28f, elbowBendDeg: 16f);
                ApplySprout(w, -6f * pat, 0f, 16f);
                ApplyPropWristOffset(w, Vector3.zero, new Vector3(12f * pat, 0f, 0f));
                ApplyWorkDeform(w, 0f, 8f * pat);
            }
            else
            {
                // Phase C: Cheerful two-hand hay toss!
                float u = (norm - 0.78f) / 0.22f;
                float toss = Mathf.Sin(u * Mathf.PI);

                ApplyBone(_pelvis, w, new Vector3(0f, 0.044f * toss, 0.012f * toss), new Vector3(-10f * toss, 0f, 0f), SquashScale(1f + 0.11f * toss));
                ApplyBone(_spine, w, Vector3.zero, new Vector3(-10f * toss, 0f, 0f), Vector3.one);
                ApplyBone(_head, w, Vector3.zero, new Vector3(-12f * toss, 0f, 10f * Mathf.Sin(u * Mathf.PI * 2f)), Vector3.one);

                ApplyArm(_armUpperL, _armLowerL, _sideSignL, w, liftUpDeg: 16f + 46f * toss, swingForwardDeg: 44f + 16f * toss, elbowBendDeg: 10f);
                ApplyArm(_armUpperR, _armLowerR, _sideSignR, w, liftUpDeg: 16f + 46f * toss, swingForwardDeg: 44f + 16f * toss, elbowBendDeg: 10f);
                ApplySprout(w, -22f * toss, 0f, 18f * toss);
                ApplyPropWristOffset(w, Vector3.zero, new Vector3(-20f * toss, 0f, 0f));
                ApplyWorkDeform(w, 0f, toss * 20f);

                if (allowParticles && u >= 0.35f && u <= 0.65f)
                {
                    TryEmitBeatBurst(cycleIdx * 4 + 0, new Color(0.98f, 0.90f, 0.56f, 1f), 3, 0.80f);
                }
            }
        }

        // 17. ShopShelfSort (ShopShelfSort — 杂货铺整理货物):
        //     Phase A: crouch & scoop goods from stock box -> tiptoe reach up to place neatly on upper shelf;
        //     Phase B: both hands tidying/aligning items horizontally left-to-right while head scans critically -> happy dust-off clap!
        private void ApplyShopShelfSort(float t, float w, bool allowParticles)
        {
            const float period = 3.60f;
            int cycleIdx = Mathf.FloorToInt(t / period);
            float norm = (t % period) / period;

            if (norm < 0.22f)
            {
                // Phase A1: Crouch & scoop goods from stock box!
                float u = norm / 0.22f;
                float crouch = Mathf.Sin(u * Mathf.PI);

                ApplyBone(_pelvis, w, new Vector3(0f, 0f, 0.016f * crouch), new Vector3(20f * crouch, -10f * crouch, 0f), SquashScale(1f - 0.10f * crouch));
                ApplyBone(_spine, w, Vector3.zero, new Vector3(18f * crouch, -6f * crouch, 0f), Vector3.one);
                ApplyBone(_head, w, Vector3.zero, new Vector3(-12f * crouch, 0f, 6f * crouch), Vector3.one);

                ApplyArm(_armUpperL, _armLowerL, _sideSignL, w, liftUpDeg: -6f * crouch + 14f, swingForwardDeg: 60f, elbowBendDeg: 18f);
                ApplyArm(_armUpperR, _armLowerR, _sideSignR, w, liftUpDeg: -6f * crouch + 14f, swingForwardDeg: 60f, elbowBendDeg: 18f);
                ApplyBone(_legUpperL, w, Vector3.zero, new Vector3(-14f * crouch, 0f, 6f), Vector3.one);
                ApplyBone(_legUpperR, w, Vector3.zero, new Vector3(-14f * crouch, 0f, -6f), Vector3.one);
                ApplySprout(w, 22f * crouch, 0f, 0f);
                ApplyPropWristOffset(w, Vector3.zero, Vector3.zero);
                ApplyWorkDeform(w, crouch * 18f, 0f);
            }
            else if (norm < 0.46f)
            {
                // Phase A2: Tiptoe reach HIGH up to place goods neatly on upper shelf!
                float u = (norm - 0.22f) / 0.24f;
                float reach = Mathf.Sin(u * Mathf.PI);

                ApplyBone(_pelvis, w, new Vector3(0f, 0.036f * reach, 0.018f * reach), new Vector3(-8f * reach, 0f, 0f), SquashScale(1f + 0.11f * reach));
                ApplyBone(_spine, w, Vector3.zero, new Vector3(-8f * reach, 0f, 0f), Vector3.one);
                ApplyBone(_head, w, Vector3.zero, new Vector3(-18f * reach, 0f, 6f * reach), Vector3.one);

                ApplyArm(_armUpperL, _armLowerL, _sideSignL, w, liftUpDeg: 22f + 42f * reach, swingForwardDeg: 52f + 12f * reach, elbowBendDeg: 10f);
                ApplyArm(_armUpperR, _armLowerR, _sideSignR, w, liftUpDeg: 22f + 42f * reach, swingForwardDeg: 52f + 12f * reach, elbowBendDeg: 10f);
                ApplySprout(w, -20f * reach, 0f, 8f * reach);
                ApplyPropWristOffset(w, Vector3.zero, new Vector3(-14f * reach, 0f, 0f));
                ApplyWorkDeform(w, 0f, reach * 18f);
            }
            else if (norm < 0.84f)
            {
                // Phase B: Both hands tidying/aligning items horizontally left-to-right while head scans shelf critically!
                float u = (norm - 0.46f) / 0.38f;
                float scan = Mathf.Sin(u * Mathf.PI * 2f);
                float nudge = Mathf.Sin(u * Mathf.PI * 8f);

                ApplyBone(_pelvis, w, new Vector3(0.022f * scan, 0.008f * Mathf.Abs(nudge), 0.014f), new Vector3(5f, 16f * scan, -5f * scan), Vector3.one);
                ApplyBone(_spine, w, Vector3.zero, new Vector3(6f, 12f * scan, 4f * scan), Vector3.one);
                ApplyBone(_head, w, Vector3.zero, new Vector3(2f, 14f * scan, 16f * scan), Vector3.one);

                ApplyArm(_armUpperL, _armLowerL, _sideSignL, w, liftUpDeg: 32f + 8f * nudge, swingForwardDeg: 54f + 12f * nudge, elbowBendDeg: 18f);
                ApplyArm(_armUpperR, _armLowerR, _sideSignR, w, liftUpDeg: 32f - 8f * nudge, swingForwardDeg: 54f - 12f * nudge, elbowBendDeg: 18f);
                ApplySprout(w, 6f, 12f * scan, 16f * scan);
                ApplyPropWristOffset(w, Vector3.zero, new Vector3(0f, 14f * nudge, 10f * scan));
                ApplyWorkDeform(w, 4f, 4f);
            }
            else
            {
                // Phase C: Happy dust-off clap & proud little hop!
                float u = (norm - 0.84f) / 0.16f;
                float hop = Mathf.Sin(u * Mathf.PI);
                float clap = Mathf.Abs(Mathf.Sin(u * Mathf.PI * 3f));

                ApplyBone(_pelvis, w, new Vector3(0f, 0.036f * hop, 0f), new Vector3(-6f * hop, 0f, 0f), SquashScale(1f + 0.10f * hop));
                ApplyBone(_spine, w, Vector3.zero, new Vector3(-5f * hop, 0f, 0f), Vector3.one);
                ApplyBone(_head, w, Vector3.zero, new Vector3(-8f * hop, 0f, 12f * Mathf.Sin(u * Mathf.PI * 2f)), Vector3.one);

                ApplyArm(_armUpperL, _armLowerL, _sideSignL, w, liftUpDeg: 28f + 12f * hop, swingForwardDeg: 46f + 22f * clap, elbowBendDeg: 26f);
                ApplyArm(_armUpperR, _armLowerR, _sideSignR, w, liftUpDeg: 28f + 12f * hop, swingForwardDeg: 46f + 22f * clap, elbowBendDeg: 26f);
                ApplySprout(w, -18f * hop, 0f, 18f * hop);
                ApplyPropWristOffset(w, Vector3.zero, Vector3.zero);
                ApplyWorkDeform(w, 0f, hop * 18f);

                if (allowParticles && u >= 0.30f && u <= 0.65f)
                {
                    TryEmitBeatBurst(cycleIdx * 4 + 0, new Color(0.62f, 0.96f, 0.82f, 1f), 3, 0.80f);
                }
            }
        }

        // 18. WokCook (CanteenWok — 大食堂颠锅炒菜):
        //     Energetic one-hand upward wok-tossing flicks + other hand shaking spice jar -> tasting ladle & happy nod!
        private void ApplyWokCook(float t, float w, bool allowParticles)
        {
            const float period = 3.00f;
            int cycleIdx = Mathf.FloorToInt(t / period);
            float norm = (t % period) / period;

            if (norm < 0.54f)
            {
                // Phase A: Energetic left-hand wok tosses + right-hand spice shake!
                float u = norm / 0.54f;
                float toss = Mathf.Sin(u * Mathf.PI * 6f);
                float flick = Mathf.Clamp01(toss);
                float spice = Mathf.Sin(u * Mathf.PI * 14f);

                ApplyBone(_pelvis, w, new Vector3(-0.014f * flick, 0.022f * flick, 0.012f * (1f - flick)), new Vector3(8f - 10f * flick, -14f + 18f * flick, -8f * flick), SquashScale(0.94f + 0.10f * flick));
                ApplyBone(_spine, w, Vector3.zero, new Vector3(10f - 10f * flick, -10f + 14f * flick, 6f * flick), Vector3.one);
                ApplyBone(_head, w, Vector3.zero, new Vector3(-4f * flick, 8f * flick, 10f * flick), Vector3.one);

                // Left arm snaps wok upward-back; right arm shakes spice jar high above wok!
                ApplyArm(_armUpperL, _armLowerL, _sideSignL, w, liftUpDeg: 14f + 34f * flick, swingForwardDeg: 62f - 16f * flick, elbowBendDeg: 20f);
                ApplyArm(_armUpperR, _armLowerR, _sideSignR, w, liftUpDeg: 44f + 12f * spice, swingForwardDeg: 48f, elbowBendDeg: 18f);
                ApplySprout(w, -14f * flick + 10f, 10f * flick, 16f * flick);
                ApplyPropWristOffset(w, Vector3.zero, new Vector3(22f * spice, 0f, 16f * spice));
                ApplyWorkDeform(w, (1f - flick) * 14f, flick * 18f);

                if (allowParticles && u >= 0.35f && u <= 0.55f)
                {
                    TryEmitBeatBurst(cycleIdx * 4 + 0, new Color(1.00f, 0.62f, 0.24f, 1f), 3, 0.72f);
                }
            }
            else if (norm < 0.80f)
            {
                // Phase B: Tasting ladle up toward mouth!
                float u = (norm - 0.54f) / 0.26f;
                float taste = Mathf.Sin(u * Mathf.PI);

                ApplyBone(_pelvis, w, new Vector3(0f, 0.012f * taste, 0f), new Vector3(-6f * taste, 8f * taste, 0f), SquashScale(1f + 0.05f * taste));
                ApplyBone(_spine, w, Vector3.zero, new Vector3(-6f * taste, 6f * taste, 0f), Vector3.one);
                ApplyBone(_head, w, Vector3.zero, new Vector3(-14f * taste, 0f, 14f * taste), Vector3.one);

                ApplyArm(_armUpperL, _armLowerL, _sideSignL, w, liftUpDeg: 16f, swingForwardDeg: 46f, elbowBendDeg: 20f);
                ApplyArm(_armUpperR, _armLowerR, _sideSignR, w, liftUpDeg: 26f + 26f * taste, swingForwardDeg: 52f, elbowBendDeg: 28f);
                ApplySprout(w, -14f * taste, 0f, 14f * taste);
                ApplyPropWristOffset(w, Vector3.zero, new Vector3(-18f * taste, 0f, 0f));
                ApplyWorkDeform(w, 0f, 10f * taste);
            }
            else
            {
                // Phase C: Delighted chef's nod & happy bounce!
                float u = (norm - 0.80f) / 0.20f;
                float hop = Mathf.Sin(u * Mathf.PI);

                ApplyBone(_pelvis, w, new Vector3(0f, 0.042f * hop, 0f), new Vector3(-6f * hop, 0f, 0f), SquashScale(1f + 0.11f * hop));
                ApplyBone(_spine, w, Vector3.zero, new Vector3(-6f * hop, 0f, 0f), Vector3.one);
                ApplyBone(_head, w, Vector3.zero, new Vector3(14f * Mathf.Sin(u * Mathf.PI * 2f), 0f, 12f * hop), Vector3.one);

                ApplyArm(_armUpperL, _armLowerL, _sideSignL, w, liftUpDeg: 22f + 28f * hop, swingForwardDeg: 38f, elbowBendDeg: 14f);
                ApplyArm(_armUpperR, _armLowerR, _sideSignR, w, liftUpDeg: 26f + 32f * hop, swingForwardDeg: 38f, elbowBendDeg: 14f);
                ApplySprout(w, -18f * hop, 0f, 18f * hop);
                ApplyPropWristOffset(w, Vector3.zero, Vector3.zero);
                ApplyWorkDeform(w, 0f, hop * 18f);
            }
        }

        // 19. ArcadeOperate (ArcadeCabinet — 抓娃娃机微操):
        //     Focused forward lean with rapid twin-hand joystick nudges -> dramatic big-button slam -> excited tiptoe peek!
        private void ApplyArcadeOperate(float t, float w, bool allowParticles)
        {
            const float period = 3.00f;
            int cycleIdx = Mathf.FloorToInt(t / period);
            float norm = (t % period) / period;

            if (norm < 0.48f)
            {
                // Phase A: Focused forward lean with rapid twin-hand joystick micro-nudges!
                float u = norm / 0.48f;
                float nudge = Mathf.Sin(u * Mathf.PI * 10f);
                float leanSide = Mathf.Sin(u * Mathf.PI * 3f);

                ApplyBone(_pelvis, w, new Vector3(0.016f * leanSide, 0.004f, 0.022f), new Vector3(12f, 10f * leanSide, -7f * leanSide), Vector3.one);
                ApplyBone(_spine, w, Vector3.zero, new Vector3(12f, 8f * leanSide, 5f * leanSide), Vector3.one);
                ApplyBone(_head, w, Vector3.zero, new Vector3(-8f, 10f * leanSide, 12f * leanSide), Vector3.one);

                ApplyArm(_armUpperL, _armLowerL, _sideSignL, w, liftUpDeg: 20f + 6f * nudge, swingForwardDeg: 58f + 10f * nudge, elbowBendDeg: 22f);
                ApplyArm(_armUpperR, _armLowerR, _sideSignR, w, liftUpDeg: 20f - 6f * nudge, swingForwardDeg: 58f - 8f * nudge, elbowBendDeg: 22f);
                ApplySprout(w, 10f, 8f * leanSide, 14f * nudge);
                ApplyPropWristOffset(w, Vector3.zero, new Vector3(12f * nudge, 12f * leanSide, 0f));
                ApplyWorkDeform(w, 8f, 0f);
            }
            else if (norm < 0.68f)
            {
                // Phase B: Dramatic big-button slam!
                float u = (norm - 0.48f) / 0.20f;
                float wind = u < 0.45f ? Mathf.SmoothStep(0f, 1f, u / 0.45f) : (1f - Mathf.SmoothStep(0f, 1f, (u - 0.45f) / 0.25f));
                float slam = u < 0.45f ? 0f : Mathf.Sin(Mathf.Clamp01((u - 0.45f) / 0.55f) * Mathf.PI);

                ApplyBone(_pelvis, w, new Vector3(0f, 0.018f * wind, 0.026f * slam), new Vector3(-6f * wind + 16f * slam, 0f, 0f), SquashScale(1f + 0.06f * wind - 0.11f * slam));
                ApplyBone(_spine, w, Vector3.zero, new Vector3(-4f * wind + 14f * slam, 0f, 0f), Vector3.one);
                ApplyBone(_head, w, Vector3.zero, new Vector3(-6f * wind + 8f * slam, 0f, 0f), Vector3.one);

                ApplyArm(_armUpperR, _armLowerR, _sideSignR, w, liftUpDeg: 22f + 42f * wind - 22f * slam, swingForwardDeg: 54f + 16f * slam, elbowBendDeg: 18f);
                ApplyArm(_armUpperL, _armLowerL, _sideSignL, w, liftUpDeg: 22f, swingForwardDeg: 54f, elbowBendDeg: 20f);
                ApplySprout(w, -16f * wind + 26f * slam, 0f, 0f);
                ApplyPropWristOffset(w, Vector3.zero, new Vector3(-18f * wind + 30f * slam, 0f, 0f));
                ApplyWorkDeform(w, slam * 26f, wind * 12f);
            }
            else
            {
                // Phase C: Excited tiptoe peek & happy bounce!
                float u = (norm - 0.68f) / 0.32f;
                float tiptoe = Mathf.Sin(u * Mathf.PI);
                float bounce = Mathf.Abs(Mathf.Sin(u * Mathf.PI * 3f));

                ApplyBone(_pelvis, w, new Vector3(0f, 0.038f * tiptoe + 0.010f * bounce, 0.016f * tiptoe), new Vector3(6f * tiptoe, 0f, 6f * Mathf.Sin(u * Mathf.PI * 2f)), SquashScale(1f + 0.11f * tiptoe));
                ApplyBone(_spine, w, Vector3.zero, new Vector3(4f * tiptoe, 0f, 0f), Vector3.one);
                ApplyBone(_head, w, Vector3.zero, new Vector3(-12f * tiptoe, 0f, 14f * Mathf.Sin(u * Mathf.PI * 2f)), Vector3.one);

                ApplyArm(_armUpperL, _armLowerL, _sideSignL, w, liftUpDeg: 34f + 18f * bounce, swingForwardDeg: 48f, elbowBendDeg: 24f);
                ApplyArm(_armUpperR, _armLowerR, _sideSignR, w, liftUpDeg: 34f + 18f * bounce, swingForwardDeg: 48f, elbowBendDeg: 24f);
                ApplySprout(w, -18f * tiptoe, 0f, 20f * Mathf.Sin(u * Mathf.PI * 2f));
                ApplyPropWristOffset(w, Vector3.zero, Vector3.zero);
                ApplyWorkDeform(w, 0f, tiptoe * 20f);

                if (allowParticles && u >= 0.35f && u <= 0.65f)
                {
                    TryEmitBeatBurst(cycleIdx * 4 + 0, new Color(1.00f, 0.68f, 0.92f, 1f), 3, 0.85f);
                }
            }
        }

        // =====================================================================
        // PART 2: 6 INDIVIDUALIZED WALKING GAITS + TIRED WADDLE BLEND
        // =====================================================================

        private void ApplyLocomotionGaitPose(float phase, float weight, float tiredWeight, bool isIndoorDoorway)
        {
            float w = Mathf.Clamp01(weight);
            if (w <= 0.001f) return;

            float yCap = isIndoorDoorway ? 0.028f : 0.058f;
            float lateralCap = isIndoorDoorway ? 0.018f : MaxPelvisLateralOffset;

            Vector3 pelvisPos = Vector3.zero;
            Vector3 pelvisRot = Vector3.zero;
            Vector3 spineRot = Vector3.zero;
            Vector3 headRot = Vector3.zero;
            float squashY = 1f;
            float armLiftL = 10f, armFwdL = 12f, elbowL = 12f;
            float armLiftR = 10f, armFwdR = 12f, elbowR = 12f;
            float legPitchL = 0f, legPitchR = 0f, legRoll = 4f;
            Vector3 sproutRot = Vector3.zero;
            float deformSquash = 0f, deformStretch = 0f;

            switch (_walkGaitStyle)
            {
                case TuanziWalkGaitStyle.BouncyHop:
                {
                    // High buoyant spring (+0.055m bounce), jaunty arm swing, big joyful sprout bounce!
                    float a = phase * 8.4f;
                    float s = Mathf.Sin(a);
                    float hop = Mathf.Abs(s);
                    pelvisPos = new Vector3(0.014f * s, Mathf.Min(yCap, 0.055f * hop), 0.008f * hop);
                    pelvisRot = new Vector3(-4f * hop, 10f * s, -7f * s);
                    spineRot = new Vector3(-3f * hop, 6f * s, 5f * s);
                    headRot = new Vector3(-6f * hop, -4f * s, 11f * s);
                    squashY = 0.93f + 0.14f * hop;
                    armLiftL = 18f + 22f * Mathf.Clamp01(s);
                    armFwdL = 22f * s + 12f;
                    armLiftR = 18f + 22f * Mathf.Clamp01(-s);
                    armFwdR = -22f * s + 12f;
                    elbowL = elbowR = 12f;
                    legPitchL = 20f * s;
                    legPitchR = -20f * s;
                    sproutRot = new Vector3(-20f * hop, 8f * s, 24f * s);
                    deformSquash = (1f - hop) * 14f;
                    deformStretch = hop * 18f;
                    break;
                }
                case TuanziWalkGaitStyle.WaddleDuck:
                {
                    // Wide adorable penguin/duck side-to-side roll (±13°), outward balance arms, counter-sway head!
                    float a = phase * 6.8f;
                    float s = Mathf.Sin(a);
                    float hop = Mathf.Abs(s);
                    pelvisPos = new Vector3(Mathf.Clamp(0.036f * s, -lateralCap, lateralCap), Mathf.Min(yCap, 0.016f * hop), 0f);
                    pelvisRot = new Vector3(4f, 12f * s, -13f * s);
                    spineRot = new Vector3(3f, 8f * s, 11f * s);
                    headRot = new Vector3(-3f, -10f * s, -14f * s);
                    squashY = 0.95f + 0.06f * hop;
                    armLiftL = 24f + 8f * Mathf.Clamp01(-s);
                    armFwdL = 8f + 10f * s;
                    armLiftR = 24f + 8f * Mathf.Clamp01(s);
                    armFwdR = 8f - 10f * s;
                    elbowL = elbowR = 6f;
                    legPitchL = 14f * s;
                    legPitchR = -14f * s;
                    legRoll = 9f;
                    sproutRot = new Vector3(6f, 0f, -26f * s);
                    deformSquash = (1f - hop) * 12f;
                    deformStretch = hop * 6f;
                    break;
                }
                case TuanziWalkGaitStyle.BriskHustle:
                {
                    // Eager +13° forward lean, fast compact pumping arms & legs, head focused ahead!
                    float a = phase * 10.8f;
                    float s = Mathf.Sin(a);
                    float hop = Mathf.Abs(s);
                    pelvisPos = new Vector3(0.008f * s, Mathf.Min(yCap, 0.022f * hop), 0.022f);
                    pelvisRot = new Vector3(13f, 8f * s, -4f * s);
                    spineRot = new Vector3(11f, 6f * s, 3f * s);
                    headRot = new Vector3(-14f, -4f * s, 4f * s);
                    squashY = 0.96f + 0.07f * hop;
                    armLiftL = 14f + 12f * Mathf.Clamp01(s);
                    armFwdL = 24f + 30f * s;
                    armLiftR = 14f + 12f * Mathf.Clamp01(-s);
                    armFwdR = 24f - 30f * s;
                    elbowL = elbowR = 24f;
                    legPitchL = 26f * s;
                    legPitchR = -26f * s;
                    sproutRot = new Vector3(-18f - 8f * hop, 0f, 12f * s);
                    deformSquash = 6f;
                    deformStretch = hop * 10f;
                    break;
                }
                case TuanziWalkGaitStyle.LeisureStroll:
                {
                    // Upright/relaxed -4° lean, slow casual arm sway, head curiously looking left & right!
                    float a = phase * 5.6f;
                    float s = Mathf.Sin(a);
                    float look = Mathf.Sin(phase * 1.9f);
                    float hop = Mathf.Abs(s);
                    pelvisPos = new Vector3(0.012f * s, Mathf.Min(yCap, 0.014f * hop), 0f);
                    pelvisRot = new Vector3(-4f, 6f * s, -5f * s);
                    spineRot = new Vector3(-4f, 6f * look, 4f * s);
                    headRot = new Vector3(-4f, 20f * look, 10f * look);
                    squashY = 0.98f + 0.04f * hop;
                    armLiftL = 8f + 6f * Mathf.Clamp01(s);
                    armFwdL = 6f + 14f * s;
                    armLiftR = 8f + 6f * Mathf.Clamp01(-s);
                    armFwdR = 6f - 14f * s;
                    elbowL = elbowR = 8f;
                    legPitchL = 12f * s;
                    legPitchR = -12f * s;
                    sproutRot = new Vector3(4f, 12f * look, 14f * look);
                    break;
                }
                case TuanziWalkGaitStyle.MarchProud:
                {
                    // Puffed-chest upright posture, crisp exaggerated high arm & leg swings, chin-up rhythm!
                    float a = phase * 7.8f;
                    float s = Mathf.Sin(a);
                    float hop = Mathf.Abs(s);
                    pelvisPos = new Vector3(0f, Mathf.Min(yCap, 0.026f * hop), 0f);
                    pelvisRot = new Vector3(-7f, 12f * s, -4f * s);
                    spineRot = new Vector3(-7f, 8f * s, 3f * s);
                    headRot = new Vector3(-10f, -5f * s, 5f * s);
                    squashY = 0.96f + 0.08f * hop;
                    armLiftL = 14f + 34f * Mathf.Clamp01(s);
                    armFwdL = 16f + 36f * s;
                    armLiftR = 14f + 34f * Mathf.Clamp01(-s);
                    armFwdR = 16f - 36f * s;
                    elbowL = elbowR = 10f;
                    legPitchL = 28f * s;
                    legPitchR = -28f * s;
                    sproutRot = new Vector3(-14f * hop, 0f, 16f * s);
                    deformStretch = hop * 12f;
                    break;
                }
                case TuanziWalkGaitStyle.TiptoeSneak:
                {
                    // Light quick nimble steps, curious forward head bob, tucked close-in elbows with playful peeks!
                    float a = phase * 9.8f;
                    float s = Mathf.Sin(a);
                    float peek = Mathf.Sin(phase * 2.8f);
                    float hop = Mathf.Abs(s);
                    pelvisPos = new Vector3(0.010f * s, Mathf.Min(yCap, 0.020f + 0.016f * hop), 0.012f);
                    pelvisRot = new Vector3(9f, 8f * peek, -5f * s);
                    spineRot = new Vector3(8f, 6f * peek, 4f * s);
                    headRot = new Vector3(-6f + 6f * hop, 16f * peek, 12f * peek);
                    squashY = 1.02f + 0.06f * hop;
                    armLiftL = 20f + 8f * hop;
                    armFwdL = 34f + 10f * s;
                    armLiftR = 20f + 8f * hop;
                    armFwdR = 34f - 10f * s;
                    elbowL = elbowR = 28f;
                    legPitchL = 16f * s;
                    legPitchR = -16f * s;
                    sproutRot = new Vector3(10f * hop, 10f * peek, 18f * peek);
                    deformStretch = 10f * hop;
                    break;
                }
            }

            // Softly blend into a cute droopy slow-bobbing tired waddle when stamina < 28!
            if (tiredWeight > 0.001f)
            {
                float ta = phase * 5.2f;
                float ts = Mathf.Sin(ta);
                float thop = Mathf.Abs(ts);
                pelvisPos = Vector3.Lerp(pelvisPos, new Vector3(0.018f * ts, Mathf.Min(yCap, 0.010f * thop), 0.008f), tiredWeight);
                pelvisRot = Vector3.Lerp(pelvisRot, new Vector3(9f, 8f * ts, -10f * ts), tiredWeight);
                spineRot = Vector3.Lerp(spineRot, new Vector3(12f, 4f * ts, 8f * ts), tiredWeight);
                headRot = Vector3.Lerp(headRot, new Vector3(12f + 4f * thop, -6f * ts, 14f * ts), tiredWeight);
                squashY = Mathf.Lerp(squashY, 0.94f + 0.04f * thop, tiredWeight);
                armLiftL = Mathf.Lerp(armLiftL, 4f, tiredWeight);
                armLiftR = Mathf.Lerp(armLiftR, 4f, tiredWeight);
                armFwdL = Mathf.Lerp(armFwdL, 12f + 8f * ts, tiredWeight);
                armFwdR = Mathf.Lerp(armFwdR, 12f - 8f * ts, tiredWeight);
                sproutRot = Vector3.Lerp(sproutRot, new Vector3(22f, 0f, 18f * ts), tiredWeight);
            }

            // Layer cleanly over the base Run clip so feet & gait harmonize without snapping!
            ApplyBone(_pelvis, w * 0.68f, pelvisPos, pelvisRot, SquashScale(squashY));
            ApplyBone(_spine, w * 0.65f, Vector3.zero, spineRot, Vector3.one);
            ApplyBone(_head, w * 0.62f, Vector3.zero, headRot, Vector3.one);
            ApplyArm(_armUpperL, _armLowerL, _sideSignL, w * 0.56f, armLiftL, armFwdL, elbowL);
            ApplyArm(_armUpperR, _armLowerR, _sideSignR, w * 0.56f, armLiftR, armFwdR, elbowR);
            ApplyBone(_legUpperL, w * 0.40f, Vector3.zero, new Vector3(legPitchL, 0f, legRoll), Vector3.one);
            ApplyBone(_legUpperR, w * 0.40f, Vector3.zero, new Vector3(legPitchR, 0f, -legRoll), Vector3.one);
            ApplySprout(w * 0.72f, sproutRot.x, sproutRot.y, sproutRot.z);

            if (deformSquash > 0.01f || deformStretch > 0.01f)
            {
                ApplyWorkDeform(w * 0.7f, deformSquash, deformStretch);
            }
        }

        // Cute periodic mini-flourish during long work sessions (happy stretch-hop / proud nod)
        private void ApplyMiniFlourish(float u, float w)
        {
            float env = Mathf.Sin(u * Mathf.PI);
            if (_flourishVariant == 0)
            {
                ApplyBone(_pelvis, w, new Vector3(0f, 0.048f * env, 0f), new Vector3(-6f * env, 0f, 0f), SquashScale(1f + 0.11f * env));
                ApplyBone(_spine, w, Vector3.zero, new Vector3(-8f * env, 0f, 0f), Vector3.one);
                ApplyBone(_head, w, Vector3.zero, new Vector3(-10f * env, 0f, 12f * Mathf.Sin(u * Mathf.PI * 2f)), Vector3.one);
                ApplyArm(_armUpperL, _armLowerL, _sideSignL, w, liftUpDeg: 56f * env, swingForwardDeg: 24f, elbowBendDeg: 6f);
                ApplyArm(_armUpperR, _armLowerR, _sideSignR, w, liftUpDeg: 56f * env, swingForwardDeg: 24f, elbowBendDeg: 6f);
                ApplySprout(w, -20f * env, 0f, 22f * Mathf.Sin(u * Mathf.PI * 2f));
                ApplyWorkDeform(w, 0f, env * 18f);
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
                ApplyWorkDeform(w, 4f * env, 4f * env);
            }
        }

        // Adorable subtle step-hop & sprout bounce when stepping across a building doorway!
        private void ApplyIndoorWalkStepAccent(float phase, float w)
        {
            float stride = Mathf.Sin(phase * 11.5f);
            float hop = Mathf.Abs(stride);
            ApplyBone(_pelvis, w * 0.42f, new Vector3(0.008f * stride, 0.014f * hop, 0f), new Vector3(4f, 7f * stride, -5f * stride), SquashScale(0.96f + 0.07f * hop));
            ApplyBone(_head, w * 0.35f, Vector3.zero, new Vector3(-4f * hop, 0f, 7f * stride), Vector3.one);
            ApplySprout(w * 0.55f, -10f * hop, 0f, 16f * stride);
        }

        /// <summary>
        /// Rotates an arm cleanly in character space using its detected <paramref name="sideSign"/>:
        /// positive <paramref name="liftUpDeg"/> ALWAYS lifts upward toward +Y;
        /// positive <paramref name="swingForwardDeg"/> ALWAYS reaches forward toward +Z (in front of face/tummy).
        /// </summary>
        // Rotate the existing shoulder chain without scaling bones or detaching sockets.
        private void AimResearchProp(bool left,float weight,float elevation)
        {
            var shoulder=(left?_armUpperL:_armUpperR).Transform;
            var hand=left?HandLPropPivot:HandRPropPivot;
            if(!hand || !shoulder || !hand.IsChildOf(shoulder)) return;
            var arm=hand.position-shoulder.position;
            if(arm.sqrMagnitude<.00001f) return;
            Vector3 direction=transform.forward+transform.up*elevation+transform.right*(left?-.28f:.28f);
            shoulder.rotation=Quaternion.Slerp(Quaternion.identity,Quaternion.FromToRotation(arm,direction),weight)*shoulder.rotation;
        }

        private void ApplyArm(BoneSlot upper, BoneSlot lower, float sideSign, float w, float liftUpDeg, float swingForwardDeg, float elbowBendDeg)
        {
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

        private void ApplyPropWristOffset(float w, Vector3 charPosOffset, Vector3 charEulerDeg)
        {
            if (!_socketHandR.Valid) return;
            ApplyBone(_socketHandR, w, charPosOffset, charEulerDeg, Vector3.one);
        }

        private void RestorePropSocketsImmediate()
        {
            if (_socketHandR.Valid)
            {
                _socketHandR.Transform.localPosition = _socketHandR.RestLocalPos;
                _socketHandR.Transform.localRotation = _socketHandR.RestLocalRot;
            }
            if (_socketHandL.Valid)
            {
                _socketHandL.Transform.localPosition = _socketHandL.RestLocalPos;
                _socketHandL.Transform.localRotation = _socketHandL.RestLocalRot;
            }
        }

        private void ApplyWorkDeform(float w, float squash, float stretch)
        {
            if (_expressionController == null) return;
            if (_expressionController.CurrentExpression == TuanziExpressionController.TuanziExpression.Pout) return;
            _expressionController.SetDeform(squash * w, stretch * w);
            _appliedWorkDeform = true;
        }

        private void ClearAppliedWorkDeform()
        {
            if (!_appliedWorkDeform) return;
            _appliedWorkDeform = false;
            if (_expressionController != null &&
                _expressionController.CurrentExpression != TuanziExpressionController.TuanziExpression.Pout)
            {
                _expressionController.SetDeform(0f, 0f);
            }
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

            if (bone == _pelvis.Transform)
            {
                charPosOffset = ClampPelvisCharOffset(charPosOffset);
                Vector3 localOffset = parent.InverseTransformVector(transform.TransformDirection(charPosOffset));
                Vector3 targetLocalPos = slot.RestLocalPos + localOffset;
                bone.localPosition = Vector3.Lerp(bone.localPosition, targetLocalPos, weight);
            }
            else if (charPosOffset.sqrMagnitude > 1e-8f)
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

        private void ApplyBoneAdditive(BoneSlot slot, Vector3 charPosOffset, Vector3 charEulerDeg)
        {
            if (!slot.Valid || slot.Transform.parent == null) return;
            Transform bone = slot.Transform;
            Transform parent = bone.parent;

            if (charEulerDeg.sqrMagnitude > 1e-6f)
            {
                Quaternion charDelta = Quaternion.Euler(charEulerDeg);
                Quaternion parentToChar = Quaternion.Inverse(parent.rotation) * transform.rotation;
                Quaternion boneSpaceDelta = parentToChar * charDelta * Quaternion.Inverse(parentToChar);
                bone.localRotation = boneSpaceDelta * bone.localRotation;
            }

            if (charPosOffset.sqrMagnitude > 1e-8f)
            {
                if (bone == _pelvis.Transform)
                {
                    Vector3 curCharOffset = transform.InverseTransformDirection(parent.TransformVector(bone.localPosition - slot.RestLocalPos));
                    Vector3 clampedTotal = ClampPelvisCharOffset(curCharOffset + charPosOffset);
                    Vector3 clampedLocal = parent.InverseTransformVector(transform.TransformDirection(clampedTotal));
                    bone.localPosition = slot.RestLocalPos + clampedLocal;
                }
                else
                {
                    Vector3 localOffset = parent.InverseTransformVector(transform.TransformDirection(charPosOffset));
                    bone.localPosition += localOffset;
                }
            }
        }

        private static Vector3 ClampPelvisCharOffset(Vector3 offset)
        {
            return new Vector3(
                Mathf.Clamp(offset.x, -MaxPelvisLateralOffset, MaxPelvisLateralOffset),
                Mathf.Max(0f, offset.y),
                Mathf.Clamp(offset.z, MinPelvisForwardOffset, MaxPelvisForwardOffset));
        }

        private void TryEmitBeatBurst(int beatKey, Color tint, int count, float heightOffset)
        {
            if (!Application.isPlaying || _burstCooldown > 0f || _lastBeatCycle == beatKey) return;
            _lastBeatCycle = beatKey;
            _burstCooldown = BurstMinCooldown;

            Vector3 origin = _hasPropAnchor
                ? Vector3.Lerp(transform.position + transform.forward * 0.42f + Vector3.up * heightOffset, _propAnchorWorldPos + Vector3.up * 0.35f, 0.55f)
                : transform.position + transform.forward * 0.42f + Vector3.up * heightOffset;

            WorkBeatFxPool.Emit(origin, tint, count);
        }

        private static Vector3 SquashScale(float yScale)
        {
            float clampedY = Mathf.Clamp(yScale, 0.88f, 1.14f);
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

        // ---------------------------------------------------------------------
        // Zero-GC Pooled Micro-Burst Visual FX (shared Mesh + shared URP Unlit Material)
        // ---------------------------------------------------------------------

        private sealed class WorkBeatFxPool : MonoBehaviour
        {
            private const int PoolSize = 28;
            private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
            private static readonly int ColorId = Shader.PropertyToID("_Color");

            private struct Particle
            {
                public Transform Transform;
                public MeshRenderer Renderer;
                public Vector3 Velocity;
                public float Age;
                public float Lifetime;
                public float BaseScale;
                public Color Color;
                public bool Active;
            }

            private static WorkBeatFxPool _instance;
            private static Mesh _sharedMesh;
            private static Material _sharedMaterial;

            private Particle[] _particles;
            private MaterialPropertyBlock _mpb;
            private int _nextCursor;
            private int _activeCount;

            [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
            private static void ResetStaticPool()
            {
                _instance = null;
                _sharedMesh = null;
                _sharedMaterial = null;
            }

            public static void Emit(Vector3 worldPos, Color tint, int count)
            {
                if (!Application.isPlaying) return;
                EnsurePool();
                if (_instance == null || _instance._particles == null) return;

                int clamped = Mathf.Clamp(count, 1, 4);
                for (int i = 0; i < clamped; i++)
                {
                    _instance.SpawnOne(worldPos, tint, i, clamped);
                }
            }

            private static void EnsurePool()
            {
                if (_instance != null) return;

                var shader = Shader.Find("Universal Render Pipeline/Unlit");
                if (shader == null) shader = Shader.Find("Sprites/Default");
                if (shader == null) return;

                if (_sharedMesh == null)
                {
                    _sharedMesh = BuildDiamondSparkMesh();
                }
                if (_sharedMaterial == null)
                {
                    _sharedMaterial = new Material(shader)
                    {
                        name = "M_TuanziWorkBeatSpark",
                        enableInstancing = true,
                        hideFlags = HideFlags.DontSave
                    };
                }

                var root = new GameObject("_TuanziWorkFxPool")
                {
                    hideFlags = HideFlags.DontSave
                };
                _instance = root.AddComponent<WorkBeatFxPool>();
                _instance.InitializeSlots();
            }

            private void InitializeSlots()
            {
                _mpb = new MaterialPropertyBlock();
                _particles = new Particle[PoolSize];

                for (int i = 0; i < PoolSize; i++)
                {
                    var go = new GameObject("Spark")
                    {
                        hideFlags = HideFlags.DontSave
                    };
                    go.transform.SetParent(transform, false);
                    var mf = go.AddComponent<MeshFilter>();
                    mf.sharedMesh = _sharedMesh;
                    var mr = go.AddComponent<MeshRenderer>();
                    mr.sharedMaterial = _sharedMaterial;
                    mr.shadowCastingMode = ShadowCastingMode.Off;
                    mr.receiveShadows = false;
                    mr.lightProbeUsage = LightProbeUsage.Off;
                    mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
                    mr.enabled = false;

                    _particles[i] = new Particle
                    {
                        Transform = go.transform,
                        Renderer = mr,
                        Active = false
                    };
                }
            }

            private void SpawnOne(Vector3 origin, Color tint, int idx, int total)
            {
                int slot = _nextCursor;
                _nextCursor = (_nextCursor + 1) % PoolSize;

                ref Particle p = ref _particles[slot];
                if (!p.Active) _activeCount++;

                float angle = ((idx + 0.5f) / Mathf.Max(1, total)) * Mathf.PI * 2f + Time.time * 2.3f;
                float radial = 0.28f + (idx % 2) * 0.16f;
                Vector3 vel = new Vector3(Mathf.Cos(angle) * radial, 0.72f + (idx % 3) * 0.18f, Mathf.Sin(angle) * radial);

                p.Active = true;
                p.Age = 0f;
                p.Lifetime = 0.48f + (idx % 2) * 0.10f;
                p.BaseScale = 0.085f + (idx % 2) * 0.028f;
                p.Velocity = vel;
                p.Color = tint;

                p.Transform.position = origin;
                p.Transform.rotation = Quaternion.Euler(0f, angle * Mathf.Rad2Deg, 0f);
                p.Transform.localScale = Vector3.one * (p.BaseScale * 0.5f);

                _mpb.SetColor(BaseColorId, tint);
                _mpb.SetColor(ColorId, tint);
                p.Renderer.SetPropertyBlock(_mpb);
                p.Renderer.enabled = true;
            }

            private void Update()
            {
                if (_activeCount <= 0 || _particles == null) return;

                float dt = Mathf.Min(Time.deltaTime, 0.05f);
                if (dt <= 0f) return;

                for (int i = 0; i < PoolSize; i++)
                {
                    ref Particle p = ref _particles[i];
                    if (!p.Active) continue;

                    p.Age += dt;
                    if (p.Age >= p.Lifetime)
                    {
                        p.Active = false;
                        p.Renderer.enabled = false;
                        _activeCount = Mathf.Max(0, _activeCount - 1);
                        continue;
                    }

                    float u = p.Age / p.Lifetime;
                    p.Velocity.y -= 1.35f * dt;
                    p.Transform.position += p.Velocity * dt;
                    p.Transform.Rotate(0f, 180f * dt, 60f * dt, Space.Self);

                    float scaleEnv = u < 0.25f ? (u / 0.25f) : (1f - (u - 0.25f) / 0.75f);
                    p.Transform.localScale = Vector3.one * (p.BaseScale * Mathf.Max(0.01f, scaleEnv));
                }
            }

            private void OnDestroy()
            {
                if (_instance == this) _instance = null;
            }

            private static Mesh BuildDiamondSparkMesh()
            {
                var m = new Mesh
                {
                    name = "TuanziWorkDiamondSpark",
                    hideFlags = HideFlags.DontSave
                };
                m.vertices = new[]
                {
                    new Vector3( 0f,  1.0f,  0f),
                    new Vector3( 0.65f, 0f,  0f),
                    new Vector3( 0f,  0f,  0.65f),
                    new Vector3(-0.65f, 0f,  0f),
                    new Vector3( 0f,  0f, -0.65f),
                    new Vector3( 0f, -1.0f,  0f)
                };
                m.triangles = new[]
                {
                    0, 1, 2,  0, 2, 3,  0, 3, 4,  0, 4, 1,
                    5, 2, 1,  5, 3, 2,  5, 4, 3,  5, 1, 4
                };
                m.RecalculateNormals();
                m.RecalculateBounds();
                return m;
            }
        }
    }
}
