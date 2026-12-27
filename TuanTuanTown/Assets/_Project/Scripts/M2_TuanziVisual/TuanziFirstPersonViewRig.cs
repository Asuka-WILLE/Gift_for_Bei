using System.Collections.Generic;
using TuanTuanTown.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace TuanTuanTown.TuanziVisual
{
    /// <summary>
    /// Camera-locked First-Person Viewmodel Rig for 长草颜团子.
    /// Uses shoulder-anchored analytical 2-bone IK (UpperArm -> continuous forearm and mochi paw),
    /// tool-first socket-locked two-hand/palm grips with guaranteed paw separation, and multi-ray
    /// per-arm &amp; tool anti-clipping pullback against interior walls, counters, and doors.
    /// </summary>
    public sealed class TuanziFirstPersonViewRig
    {
        private enum PropKind
        {
            None = 0,
            BreadPeel,
            RollingPin,
            CoffeePour,
            MilkTeaShaker,
            WokSpatula,
            AxeHandle,
            Pickaxe,
            SickleWheat,
            BerryBasket,
            MilkPail,
            CraftMallet,
            QuillNotebook,
            BrassFocusRing,
            ServiceBell,
            JamJar,
            SupplyCrate,
            JoystickSlap,
            PorcelainTeacup,
            QuiltedBlanket,
            SoftRoll
        }

        private readonly struct ToolClearanceProfile
        {
            public readonly float HalfWidthX;
            public readonly float FrontExtentZ;
            public readonly float LowerExtentY;
            public readonly float ProbeRadius;

            public ToolClearanceProfile(float halfWidthX, float frontExtentZ, float lowerExtentY, float probeRadius)
            {
                HalfWidthX = halfWidthX;
                FrontExtentZ = frontExtentZ;
                LowerExtentY = lowerExtentY;
                ProbeRadius = probeRadius;
            }
        }

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private const float UpperArmLength = 0.125f;
        private const float ForearmLength = 0.125f;
        private const float MaxIkReach = UpperArmLength + ForearmLength - 0.008f; // 0.242m
        private const float DualArmMaxReach = 0.232f;
        private const int MaxClearanceIterations = 4;
        internal const float DoorHandContactMaxDistance = 0.85f;
        internal const float DoorHandMaxVerticalDelta = 0.72f;
        public static readonly Vector3 DoorPawTipLocal = new Vector3(0f, 0f, 0.048f);

        private static readonly Vector3 PropAnchorLocalL = new Vector3(0.01f, 0.018f, 0.048f);
        private static readonly Vector3 PropAnchorLocalR = new Vector3(-0.006f, 0.020f, 0.046f);

        private static readonly Vector3 ShoulderLocalL = new Vector3(-0.205f, -0.265f, 0.145f);
        private static readonly Vector3 ShoulderLocalR = new Vector3( 0.205f, -0.265f, 0.145f);
        private static readonly Vector3 PoleLocalL = new Vector3(-0.30f, -0.34f, 0.08f);
        private static readonly Vector3 PoleLocalR = new Vector3( 0.30f, -0.34f, 0.08f);

        private static Material s_pawMat;
        private static Material s_propMat;
        private static Material s_magicMat;
        private static Texture2D s_paletteTex;
        private static Mesh s_upperArmMesh;
        private readonly MochiSleeve _skinL = new MochiSleeve(true);
        private readonly MochiSleeve _skinR = new MochiSleeve(false);
        private static Mesh s_magicMesh;
        private static readonly Dictionary<PropKind, Mesh> s_propMeshes = new Dictionary<PropKind, Mesh>();
        private static readonly Dictionary<PropKind, Mesh> s_leftPropMeshes = new Dictionary<PropKind, Mesh>();

        private readonly TuanziVisualFacade _owner;
        private readonly GameObject _rootGo;
        private readonly Transform _root;

        private readonly Transform _shoulderL;
        private readonly Transform _upperArmL;
        private readonly Transform _elbowL;
        private readonly Transform _wristL;
        private readonly Transform _shoulderR;
        private readonly Transform _upperArmR;
        private readonly Transform _elbowR;
        private readonly Transform _wristR;

        private readonly MeshRenderer _upperRendererL;
        private readonly MeshRenderer _foreRendererL;
        private readonly MeshRenderer _upperRendererR;
        private readonly MeshRenderer _foreRendererR;

        private readonly Transform _propAnchorL;
        private readonly Transform _propAnchorR;
        private readonly Transform _propAnchorCenter;
        private readonly Transform _magicSparkle;
        private readonly MeshRenderer _magicRenderer;
        private readonly MeshFilter _propFilterR;
        private readonly MeshRenderer _propRendererR;
        private readonly MeshFilter _propFilterL;
        private readonly MeshRenderer _propRendererL;
        private readonly MeshFilter _propFilterCenter;
        private readonly MeshRenderer _propRendererCenter;

        private readonly MaterialPropertyBlock _pawMpb = new MaterialPropertyBlock();
        private readonly RaycastHit[] _clearHits = new RaycastHit[32];
        private readonly Collider[] _clearOverlaps = new Collider[32];
        private readonly Vector4[] _propProbeBuf = new Vector4[12];
        private SphereCollider _probeCollider;

        private bool _visible;
        private Color _lastTint = new Color(-1f, -1f, -1f, -1f);
        private float _centerPullback;
        private float _leftTuck;
        private float _rightTuck;
        private float _toolPullZ;
        private float _toolShiftX;
        private float _toolLiftY;
        private float _carriedPropStowWeight;
        private float _postDoorStowHoldTimer;
        private float _propRevealScale = 1f;
        private float _magicSpinPhase;
        private bool _wasToolMaster;
        private bool _doorArmLocked;
        private bool _doorArmLockedLeft;
        private bool _isDoorHandContactValid;
        private float _lastDoorHandToHandleDistance = float.PositiveInfinity;
        private bool _hasLastSafeToolPose;
        private Vector3 _lastSafeToolPos;
        private Quaternion _lastSafeToolRot = Quaternion.identity;
        private PropKind _lastSafeToolProp = PropKind.None;
        private bool _hasLastSafeWristL;
        private Vector3 _lastSafeWristPosL;
        private Quaternion _lastSafeWristRotL = Quaternion.identity;
        private bool _hasLastSafeWristR;
        private Vector3 _lastSafeWristPosR;
        private Quaternion _lastSafeWristRotR = Quaternion.identity;
        private Vector3 _lastBendPlaneL = new Vector3(-0.55f, -0.68f, -0.48f);
        private Vector3 _lastBendPlaneR = new Vector3( 0.55f, -0.68f, -0.48f);
        private PropKind _activePropKind = PropKind.None;
        private float _doorTuck;
        private Quaternion _doorWristRotL = Quaternion.identity;
        private Quaternion _doorWristRotR = Quaternion.identity;

        public GameObject RootObject => _rootGo;
        public Transform LeftHandTransform => _wristL;
        public Transform RightHandTransform => _wristR;
        public Transform LeftShoulderTransform => _shoulderL;
        public Transform RightShoulderTransform => _shoulderR;
        public Transform ActivePropTransform => GetActivePropTransform();
        public bool IsVisible => _visible && _rootGo != null && _rootGo.activeSelf;
        public bool IsDoorHandContactValid => _isDoorHandContactValid;
        public float LastDoorHandToHandleDistance => _lastDoorHandToHandleDistance;
        public float LastCenterPullback => _centerPullback;
        public float LastLeftTuck => _leftTuck;
        public float LastRightTuck => _rightTuck;
        public float LastToolPullZ => _toolPullZ;
        public float LastToolShiftX => _toolShiftX;
        public float LastToolLiftY => _toolLiftY;

        public TuanziFirstPersonViewRig(TuanziVisualFacade owner)
        {
            _owner = owner;
            EnsureSharedAssets();

            _rootGo = new GameObject($"_FPViewRig_{owner.name}")
            {
                hideFlags = HideFlags.DontSave
            };
            _root = _rootGo.transform;

            _shoulderL = new GameObject("FP_Shoulder_L").transform;
            _shoulderL.SetParent(_root, false);
            _shoulderL.localPosition = ShoulderLocalL;

            _shoulderR = new GameObject("FP_Shoulder_R").transform;
            _shoulderR.SetParent(_root, false);
            _shoulderR.localPosition = ShoulderLocalR;

            _upperArmL = CreatePart("FP_UpperArm_L", _root, s_upperArmMesh, s_pawMat, out _, out _upperRendererL);
            _elbowL = CreatePart("FP_Forearm_L", _root, _skinL.Surface, s_pawMat, out _, out _foreRendererL);
            _wristL = new GameObject("FP_MochiPaw_L").transform;
            _wristL.SetParent(_root, false);

            _upperArmR = CreatePart("FP_UpperArm_R", _root, s_upperArmMesh, s_pawMat, out _, out _upperRendererR);
            _elbowR = CreatePart("FP_Forearm_R", _root, _skinR.Surface, s_pawMat, out _, out _foreRendererR);
            _wristR = new GameObject("FP_MochiPaw_R").transform;
            _wristR.SetParent(_root, false);

            _propAnchorL = new GameObject("FP_PropAnchor_L").transform;
            _propAnchorL.SetParent(_wristL, false);
            _propAnchorL.localPosition = PropAnchorLocalL;

            _propAnchorR = new GameObject("FP_PropAnchor_R").transform;
            _propAnchorR.SetParent(_wristR, false);
            _propAnchorR.localPosition = PropAnchorLocalR;

            _propAnchorCenter = new GameObject("FP_PropAnchor_Center").transform;
            _propAnchorCenter.SetParent(_root, false);

            CreatePart("FP_PropMesh_L", _propAnchorL, null, s_propMat, out _propFilterL, out _propRendererL);
            CreatePart("FP_PropMesh_R", _propAnchorR, null, s_propMat, out _propFilterR, out _propRendererR);
            CreatePart("FP_PropMesh_Center", _propAnchorCenter, null, s_propMat, out _propFilterCenter, out _propRendererCenter);

            _magicSparkle = CreatePart("FP_MagicSparkle", _root, s_magicMesh, s_magicMat, out _, out _magicRenderer);
            _magicRenderer.enabled = false;

            _rootGo.SetActive(false);
        }

        public void SetVisible(bool visible)
        {
            _visible = visible;
            if (_rootGo != null)
            {
                _rootGo.SetActive(visible);
            }
            if (!visible)
            {
                _doorTuck = 0f;
                _centerPullback = 0f;
                _leftTuck = 0f;
                _rightTuck = 0f;
                _toolPullZ = 0f;
                _toolShiftX = 0f;
                _toolLiftY = 0f;
                _carriedPropStowWeight = 0f;
                _postDoorStowHoldTimer = 0f;
                _propRevealScale = 1f;
                _magicSpinPhase = 0f;
                if (_magicRenderer != null) _magicRenderer.enabled = false;
                _wasToolMaster = false;
                _doorArmLocked = false;
                _doorArmLockedLeft = false;
                _isDoorHandContactValid = false;
                _lastDoorHandToHandleDistance = float.PositiveInfinity;
                _hasLastSafeToolPose = false;
                _hasLastSafeWristL = false;
                _hasLastSafeWristR = false;
            }
        }

        public void Dispose()
        {
            _visible = false;
            DestroyProbeCollider();
            _skinL.Dispose();
            _skinR.Dispose();
            if (_rootGo != null)
            {
                if (Application.isPlaying) Object.Destroy(_rootGo);
                else Object.DestroyImmediate(_rootGo);
            }
        }

        private SphereCollider EnsureProbeCollider()
        {
            if (_probeCollider != null) return _probeCollider;
            var go = new GameObject("_FP_RigDepenetrationProbe")
            {
                hideFlags = HideFlags.HideAndDontSave,
                layer = 2 // Ignore Raycast
            };
            go.transform.position = new Vector3(0f, -9999f, 0f);
            _probeCollider = go.AddComponent<SphereCollider>();
            _probeCollider.radius = 0.03f;
            _probeCollider.isTrigger = true;
            return _probeCollider;
        }

        private void DestroyProbeCollider()
        {
            if (_probeCollider == null) return;
            GameObject go = _probeCollider.gameObject;
            _probeCollider = null;
            if (go != null)
            {
                if (Application.isPlaying) Object.Destroy(go);
                else Object.DestroyImmediate(go);
            }
        }

        public void UpdatePresentation(Vector3 cameraWorldPos, Quaternion cameraWorldRot, float dt)
        {
            if (!_visible || _rootGo == null || _owner == null) return;
            if (!_rootGo.activeSelf) _rootGo.SetActive(true);

            _root.SetPositionAndRotation(cameraWorldPos, cameraWorldRot);

            SyncBodyTint();
            DriveHandsAndProps(cameraWorldPos, cameraWorldRot, dt);
        }

        private Transform GetActivePropTransform()
        {
            if (_propRendererCenter != null && _propRendererCenter.enabled) return _propAnchorCenter;
            if (_propRendererR != null && _propRendererR.enabled) return _propAnchorR;
            if (_propRendererL != null && _propRendererL.enabled) return _propAnchorL;
            return null;
        }

        private void SyncBodyTint()
        {
            Color tint = _owner.ExpressionController != null ? _owner.ExpressionController.BodyTint : Color.white;
            if (tint == _lastTint) return;
            _lastTint = tint;

            _pawMpb.Clear();
            _pawMpb.SetColor(BaseColorId, tint);
            _pawMpb.SetColor(ColorId, tint);
            if (_upperRendererL != null) _upperRendererL.SetPropertyBlock(_pawMpb);
            if (_foreRendererL != null) _foreRendererL.SetPropertyBlock(_pawMpb);
            if (_upperRendererR != null) _upperRendererR.SetPropertyBlock(_pawMpb);
            if (_foreRendererR != null) _foreRendererR.SetPropertyBlock(_pawMpb);
        }

        private void DriveHandsAndProps(Vector3 camPos, Quaternion camRot, float dt)
        {
            _isDoorHandContactValid = false;
            _lastDoorHandToHandleDistance = float.PositiveInfinity;
            SetArmVisibility(true, true);
            SetArmVisibility(false, true);
            var drv = _owner.WorkMotionDriver;
            if (drv == null)
            {
                Vector3 idleL = new Vector3(-0.185f, -0.175f, 0.290f);
                Vector3 idleR = new Vector3( 0.185f, -0.175f, 0.290f);
                Quaternion rL = Quaternion.Euler(-16f, 14f, -10f);
                Quaternion rR = Quaternion.Euler(-16f, -14f, 10f);
                ApplyArticulatedArm(true, idleL, rL);
                ApplyArticulatedArm(false, idleR, rR);
                ApplyPropKind(PropKind.None, dt);
                UpdateMagicSparkle(camPos, camRot, null, false, 0f, dt);
                return;
            }

            // Strictly read-only presentation: never advance animation phases here (P1-14).

            Vector3 wristL = new Vector3(-0.185f, -0.175f, 0.290f);
            Vector3 rotL = new Vector3(-16f, 14f, -10f);
            Vector3 wristR = new Vector3( 0.185f, -0.175f, 0.290f);
            Vector3 rotR = new Vector3(-16f, -14f, 10f);
            Vector3 toolPos = new Vector3(0f, -0.165f, 0.285f);
            Vector3 toolRot = Vector3.zero;
            float toolFrontExtent = 0.12f;
            bool useToolMaster = false;
            PropKind desiredProp = PropKind.None;

            bool pushWithLeft = false;
            float doorContactWeight = 0f;
            Quaternion? doorPushRotOverride = null;
            Vector3 workShoulderOffsetL = Vector3.zero;
            Vector3 workShoulderOffsetR = Vector3.zero;
            if (drv.IsDoorOpening)
            {
                // Lock pushing/pulling arm side once at interaction start using preferLeftArm or character-body space (P0-06).
                if (!_doorArmLocked)
                {
                    if (drv.HasDoorPushArmPreference)
                    {
                        _doorArmLockedLeft = drv.DoorPushPreferLeft;
                    }
                    else if (drv.HasDoorHandleWorldPos)
                    {
                        Vector3 bodyLocal = _owner.transform.InverseTransformPoint(drv.DoorHandleWorldPos);
                        _doorArmLockedLeft = bodyLocal.x < 0f;
                    }
                    else
                    {
                        _doorArmLockedLeft = false;
                    }
                    _doorArmLocked = true;
                }
                pushWithLeft = _doorArmLockedLeft;

                float p = Mathf.Clamp01(drv.DoorOpenProgress);
                float push = Mathf.Sin(p * Mathf.PI);
                float approach = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(p / 0.22f));

                if (drv.HasDoorHandleWorldPos && _root != null)
                {
                    Vector3 handleLocal = _root.InverseTransformPoint(drv.DoorHandleWorldPos);
                    Vector3 shoulderBase = pushWithLeft ? ShoulderLocalL : ShoulderLocalR;
                    Vector3 toHandle = handleLocal - shoulderBase;
                    float handleDist = toHandle.magnitude;
                    Vector3 reachDir = handleDist > 1e-4f ? (toHandle / handleDist) : Vector3.forward;

                    // Cute raised telekinetic paw gesture: stay strictly inside chubby stubby arm proportions (zero stretching!).
                    float cuteReach = Mathf.Clamp(handleDist * 0.38f, 0.145f, 0.185f);
                    float waveZ = drv.IsDoorPullOutward ? -0.024f * push : 0.022f * push;
                    Vector3 contactWrist = shoulderBase + reachDir * cuteReach + new Vector3(0f, 0.012f * push, waveZ);
                    Vector3 toContact = contactWrist - shoulderBase;
                    if (toContact.magnitude > 0.222f)
                    {
                        contactWrist = shoulderBase + toContact.normalized * 0.222f;
                    }

                    Vector3 pawTipApprox = contactWrist + reachDir * DoorPawTipLocal.z;
                    float verticalDelta = Mathf.Abs(handleLocal.y - pawTipApprox.y);
                    float pawToHandleApprox = Vector3.Distance(pawTipApprox, handleLocal);
                    float reachGate = (pawToHandleApprox <= DoorHandContactMaxDistance + 0.05f && verticalDelta <= DoorHandMaxVerticalDelta) ? 1f : 0f;
                    float depthFade = SmoothRange(0.14f, 0.22f, handleLocal.z) * (1f - SmoothRange(0.95f, 1.15f, handleLocal.z));
                    float sideFade = pushWithLeft
                        ? (1f - SmoothRange(0.24f, 0.44f, handleLocal.x)) * (1f - SmoothRange(0.62f, 0.80f, -handleLocal.x))
                        : (1f - SmoothRange(0.24f, 0.44f, -handleLocal.x)) * (1f - SmoothRange(0.62f, 0.80f, handleLocal.x));
                    float endRelease = 1f - SmoothRange(0.80f, 0.98f, p);
                    float contactWeight = approach * reachGate * depthFade * sideFade * endRelease;
                    doorContactWeight = contactWeight;

                    Quaternion aimRot = SafeLookRotation(reachDir, Vector3.up, Vector3.forward) *
                                        Quaternion.Euler(0f, 0f, pushWithLeft ? -10f : 10f);
                    _doorWristRotL = pushWithLeft ? aimRot : Quaternion.Euler(rotL);
                    _doorWristRotR = !pushWithLeft ? aimRot : Quaternion.Euler(rotR);

                    Vector3 followWrist = drv.IsDoorPullOutward
                        ? new Vector3(pushWithLeft ? -0.175f : 0.175f, -0.155f, 0.285f)
                        : new Vector3(pushWithLeft ? -0.165f : 0.165f, -0.150f, 0.300f);
                    Quaternion followRot = Quaternion.Euler(
                        -14f,
                        pushWithLeft ? 15f : -15f,
                        pushWithLeft ? -9f : 9f);

                    if (pushWithLeft)
                    {
                        wristR = new Vector3(0.195f, -0.205f, 0.255f);
                        rotR = new Vector3(-24f, -16f, 12f);
                        Vector3 readyL = Vector3.Lerp(wristL, followWrist, approach);
                        Quaternion readyRotL = Quaternion.Slerp(Quaternion.Euler(rotL), followRot, approach);
                        wristL = Vector3.Lerp(readyL, contactWrist, contactWeight);
                        doorPushRotOverride = Quaternion.Slerp(readyRotL, aimRot, contactWeight);
                    }
                    else
                    {
                        wristL = new Vector3(-0.195f, -0.205f, 0.255f);
                        rotL = new Vector3(-24f, 16f, -12f);
                        Vector3 readyR = Vector3.Lerp(wristR, followWrist, approach);
                        Quaternion readyRotR = Quaternion.Slerp(Quaternion.Euler(rotR), followRot, approach);
                        wristR = Vector3.Lerp(readyR, contactWrist, contactWeight);
                        doorPushRotOverride = Quaternion.Slerp(readyRotR, aimRot, contactWeight);
                    }
                }
                else
                {
                    float zMotion = drv.IsDoorPullOutward ? (0.30f - 0.03f * push) : (0.30f + 0.03f * push);
                    if (pushWithLeft)
                    {
                        wristR = new Vector3(0.195f, -0.205f, 0.255f);
                        rotR = new Vector3(-24f, -16f, 12f);
                        wristL = new Vector3(-0.165f + 0.018f * approach, -0.150f + 0.025f * approach, zMotion);
                        rotL = new Vector3(-10f - 10f * approach, 16f - 12f * push, -6f);
                    }
                    else
                    {
                        wristL = new Vector3(-0.195f, -0.205f, 0.255f);
                        rotL = new Vector3(-24f, 16f, -12f);
                        wristR = new Vector3(0.165f - 0.018f * approach, -0.150f + 0.025f * approach, zMotion);
                        rotR = new Vector3(-10f - 10f * approach, -16f + 12f * push, 6f);
                    }
                }
                _postDoorStowHoldTimer = 0.38f;
                PropKind carriedDuringDoor = ResolveCarriedToolProp(drv);
                if (!pushWithLeft || carriedDuringDoor == PropKind.None || dt <= 0f)
                {
                    _carriedPropStowWeight = 1f;
                    desiredProp = PropKind.None;
                }
                else
                {
                    // Smoothly lower casual carried prop (e.g. teacup) out of viewport on the non-operating right hand before hiding (P0-D)
                    _carriedPropStowWeight = Mathf.MoveTowards(_carriedPropStowWeight, 1f, dt * 11f);
                    if (_carriedPropStowWeight < 0.85f)
                    {
                        float s = Mathf.SmoothStep(0f, 1f, _carriedPropStowWeight);
                        wristR = Vector3.Lerp(new Vector3(0.170f, -0.165f, 0.295f), new Vector3(0.180f, -0.245f, 0.235f), s);
                        rotR = Vector3.Lerp(new Vector3(-4f, -14f, 4f), new Vector3(-28f, -16f, 12f), s);
                        desiredProp = carriedDuringDoor;
                    }
                    else
                    {
                        desiredProp = PropKind.None;
                    }
                }
            }
            else
            {
                _doorArmLocked = false;
                if (drv.IsWorkingMotionActive && (drv.BlendWeight > 0.15f || !Application.isPlaying))
                {
                    _carriedPropStowWeight = 0f;
                    _postDoorStowHoldTimer = 0f;
                    float t = drv.CurrentWorkPhase;
                    desiredProp = ComputeWorkPose(
                        drv.CurrentStyle, t,
                        ref wristL, ref rotL, ref wristR, ref rotR,
                        ref toolPos, ref toolRot, ref toolFrontExtent, ref useToolMaster);

                    // Anchor workstation framing & inverse-solve working-end contact (R3-07)
                    ApplyWorkstationAnchorFraming(
                        drv, camPos, camRot, useToolMaster,
                        ref wristL, ref wristR, ref rotR, ref toolPos, ref toolRot,
                        ref workShoulderOffsetL, ref workShoulderOffsetR);
                }
                else if (drv.IsLocomotionMoving || drv.IsIndoorWalkStepping || drv.LocomotionBlendWeight > 0.15f)
                {
                    float p = drv.GetWalkCycleAngle();
                    ComputeWalkPose(drv.WalkGaitStyle, p, drv.IsLocomotionTired, ref wristL, ref rotL, ref wristR, ref rotR);
                    desiredProp = ResolveCarriedToolProp(drv);
                }
                else
                {
                    float idleT = drv.IdlePhase;
                    float breathe = Mathf.Sin(idleT * 2.0f);
                    wristL += new Vector3(0f, 0.007f * breathe, 0f);
                    wristR += new Vector3(0f, 0.007f * breathe, 0f);
                    rotL += new Vector3(1.5f * breathe, 0f, 0f);
                    rotR += new Vector3(1.5f * breathe, 0f, 0f);
                    desiredProp = ResolveCarriedToolProp(drv);
                }
            }

            // Smooth carried-prop stow/raise across doorway traversal & post-door clear margin (zero 1-frame pop & zero prop-through-door, P0-D)
            if (!drv.IsDoorOpening && !useToolMaster && !drv.IsWorkingMotionActive)
            {
                if (drv.IsIndoorWalkStepping)
                {
                    _postDoorStowHoldTimer = 0.38f;
                }
                else if (dt > 0f && _postDoorStowHoldTimer > 0f)
                {
                    _postDoorStowHoldTimer = Mathf.Max(0f, _postDoorStowHoldTimer - dt);
                }

                bool wantStow = drv.IsIndoorWalkStepping || _postDoorStowHoldTimer > 0f || IsCarriedPropNearDoor(camPos, camRot);
                if (wantStow)
                {
                    _carriedPropStowWeight = dt > 0f ? Mathf.MoveTowards(_carriedPropStowWeight, 1f, dt * 10f) : 1f;
                }
                else
                {
                    _carriedPropStowWeight = dt > 0f ? Mathf.MoveTowards(_carriedPropStowWeight, 0f, dt * 3.5f) : 0f;
                }

                if (desiredProp == PropKind.PorcelainTeacup)
                {
                    wristR = new Vector3(0.170f, -0.165f, 0.295f);
                    rotR = new Vector3(-4f, -14f, 4f);
                }

                if (desiredProp != PropKind.None)
                {
                    if (_carriedPropStowWeight > 0.001f)
                    {
                        float s = Mathf.SmoothStep(0f, 1f, _carriedPropStowWeight);
                        wristR = Vector3.Lerp(wristR, new Vector3(0.180f, -0.245f, 0.235f), s);
                        rotR = Vector3.Lerp(rotR, new Vector3(-28f, -16f, 12f), s);
                    }
                    if (_carriedPropStowWeight >= 0.85f)
                    {
                        desiredProp = PropKind.None;
                    }
                }
            }

            if (useToolMaster)
            {
                // Multi-point/multi-ray two-hand tool anti-clipping (center, left, right, lower & lateral) BEFORE solving 2-bone IK (P0-08)
                ToolClearanceProfile prof = GetToolClearanceProfile(desiredProp, toolFrontExtent);
                ComputeTwoHandToolClearance(
                    camPos, camRot, toolPos, Quaternion.Euler(toolRot), wristL, wristR, prof,
                    out float targetPullZ, out float targetShiftX, out float targetLiftY);

                // Frame-0 immediate avoidance on urgent obstacles; smooth recovery only when backing away (P0-D)
                _toolPullZ = BlendClearanceAsymmetric(_toolPullZ, targetPullZ, dt);
                _toolShiftX = BlendClearanceSigned(_toolShiftX, targetShiftX, dt);
                _toolLiftY = BlendClearanceAsymmetric(_toolLiftY, targetLiftY, dt);

                Vector3 safeToolPos = toolPos + new Vector3(_toolShiftX, _toolLiftY, -_toolPullZ);
                Quaternion safeToolRot = Quaternion.Euler(toolRot);

                // Strictly rigid two-hand grip (P1-05): compute smoothed tool transform FIRST,
                // then run unified closed-loop obstacle clearance + dual-shoulder reachability convergence (R3-05, P1-D)
                bool snapToolAnchor = dt <= 0f || !_wasToolMaster || _activePropKind != desiredProp;
                ApplySmoothedPose(_propAnchorCenter, safeToolPos, safeToolRot, snapToolAnchor ? 0f : dt);
                Vector3 finalToolPos = _propAnchorCenter.localPosition;
                Quaternion finalToolRot = _propAnchorCenter.localRotation;

                // During materialization the grip is still forming. Approach from the last
                // displayed pose in tool space, then solve clearance and IK as usual.
                if (dt > 0f && (desiredProp == PropKind.RollingPin || desiredProp == PropKind.BreadPeel))
                {
                    float reveal = _activePropKind == desiredProp ? _propRevealScale : 0f;
                    if (reveal < 1f)
                    {
                        Quaternion inv = Quaternion.Inverse(finalToolRot);
                        float blend = Mathf.Clamp01(dt / Mathf.Max(0.001f, (1f - reveal) * 0.18f));
                        wristL = Vector3.Lerp(inv * (_wristL.localPosition - finalToolPos), wristL, blend);
                        wristR = Vector3.Lerp(inv * (_wristR.localPosition - finalToolPos), wristR, blend);
                        rotL = Quaternion.Slerp(inv * _wristL.localRotation, Quaternion.Euler(rotL), blend).eulerAngles;
                        rotR = Quaternion.Slerp(inv * _wristR.localRotation, Quaternion.Euler(rotR), blend).eulerAngles;
                    }
                }

                bool toolClear = ResolveDisplayedTwoHandPose(
                    camPos, camRot, drv, desiredProp, ref finalToolPos, finalToolRot,
                    wristL, wristR, rotL, rotR, workShoulderOffsetL, workShoulderOffsetR);
                if (!toolClear && _hasLastSafeToolPose && _lastSafeToolProp == desiredProp)
                {
                    finalToolPos = _lastSafeToolPos;
                    finalToolRot = _lastSafeToolRot;
                    toolClear = ResolveDisplayedTwoHandPose(
                        camPos, camRot, drv, desiredProp, ref finalToolPos, finalToolRot,
                        wristL, wristR, rotL, rotR, workShoulderOffsetL, workShoulderOffsetR);
                }

                if (toolClear)
                {
                    _lastSafeToolPos = finalToolPos;
                    _lastSafeToolRot = finalToolRot;
                    _lastSafeToolProp = desiredProp;
                    _hasLastSafeToolPose = true;
                }
                else
                {
                    desiredProp = PropKind.None;
                    RestoreArmWithoutProp(true, camPos, camRot, Vector3.zero);
                    RestoreArmWithoutProp(false, camPos, camRot, Vector3.zero);
                }
                _wasToolMaster = toolClear;
            }
            else
            {
                // Multi-ray anti-clipping clearance probes (walls, counters, ovens, doorframes, closed/open doors).
                // Both paws must stay clear of the moving door.
                ComputeMultiRayClearance(
                    camPos, camRot,
                    desiredProp != PropKind.None ? 0.34f : 0.31f,
                    out float targetCenterPull, out float targetLeftTuck, out float targetRightTuck);

                _centerPullback = BlendClearanceAsymmetric(_centerPullback, targetCenterPull, dt);
                _leftTuck = BlendClearanceAsymmetric(_leftTuck, targetLeftTuck, dt);
                _rightTuck = BlendClearanceAsymmetric(_rightTuck, targetRightTuck, dt);

                bool activeDoorOpL = drv.IsDoorOpening && pushWithLeft && doorContactWeight > 0.20f;
                bool activeDoorOpR = drv.IsDoorOpening && !pushWithLeft && doorContactWeight > 0.20f;

                float backL = activeDoorOpL ? 0f : Mathf.Max(_centerPullback * 0.45f, _leftTuck * 0.55f);
                float backR = activeDoorOpR ? 0f : Mathf.Max(_centerPullback * 0.45f, _rightTuck * 0.55f);
                Vector3 targetWristL = activeDoorOpL
                    ? wristL
                    : wristL + new Vector3(_leftTuck * 0.14f, -_leftTuck * 0.08f, -backL);
                Vector3 targetWristR = activeDoorOpR
                    ? wristR
                    : wristR + new Vector3(-_rightTuck * 0.14f, -_rightTuck * 0.08f, -backR);
                // Fold the elbows inward before the shoulders pass the jamb. A clear wrist
                // alone is insufficient because the bend of the forearm faces the door leaf.
                bool nearDoor = !drv.IsWorkingMotionActive && (drv.IsDoorOpening ||
                    HasDoorProxyInSphere(camPos + camRot * new Vector3(0f, -0.18f, 0.19f), 0.55f));
                float tuckTarget = nearDoor ? 1f : 0f;
                _doorTuck = dt > 0f ? Mathf.MoveTowards(_doorTuck, tuckTarget, dt * 6f) : tuckTarget;
                float tuck = Mathf.SmoothStep(0f, 0.062f, _doorTuck);
                if (tuck > 0f)
                {
                    float release = 0.65f * Mathf.SmoothStep(0f, 1f, doorContactWeight);
                    targetWristL.x = Mathf.Min(-0.092f, targetWristL.x + tuck * (pushWithLeft ? 1f - release : 1f));
                    targetWristR.x = Mathf.Max(0.092f, targetWristR.x - tuck * (pushWithLeft ? 1f : 1f - release));
                }
                Quaternion qL = (doorPushRotOverride.HasValue && pushWithLeft) ? doorPushRotOverride.Value : Quaternion.Euler(rotL);
                Quaternion qR = (doorPushRotOverride.HasValue && !pushWithLeft) ? doorPushRotOverride.Value : Quaternion.Euler(rotR);
                ApplySmoothedPose(_propAnchorCenter, toolPos, Quaternion.Euler(toolRot), dt);

                float alphaStd = dt > 0f ? (1f - Mathf.Exp(-18f * dt)) : 1f;
                float alphaOp = dt > 0f ? (1f - Mathf.Exp(-16f * dt)) : 1f;
                float alphaL = activeDoorOpL ? alphaOp : alphaStd;
                float alphaR = activeDoorOpR ? alphaOp : alphaStd;
                Vector3 finalL = dt > 0f ? Vector3.Lerp(_wristL.localPosition, targetWristL, alphaL) : targetWristL;
                Quaternion finalRotL = dt > 0f ? Quaternion.Slerp(_wristL.localRotation, qL, alphaL) : qL;
                Vector3 finalR = dt > 0f ? Vector3.Lerp(_wristR.localPosition, targetWristR, alphaR) : targetWristR;
                Quaternion finalRotR = dt > 0f ? Quaternion.Slerp(_wristR.localRotation, qR, alphaR) : qR;

                if (dt > 0f && tuck > 0f)
                {
                    // Limit steering velocity before collision resolution. Safety corrections
                    // still take precedence over smoothing when the door is moving.
                    finalL = Vector3.MoveTowards(_wristL.localPosition, finalL, 0.90f * dt);
                    finalR = Vector3.MoveTowards(_wristR.localPosition, finalR, 0.90f * dt);
                }
                Vector3 effShoulderOffsetL = Vector3.right * tuck;
                Vector3 effShoulderOffsetR = Vector3.left * tuck;

                bool clearL = ResolveDisplayedSingleHandPose(
                    camPos, camRot, true, finalL, finalRotL, effShoulderOffsetL, desiredProp, drv);
                bool clearR = ResolveDisplayedSingleHandPose(
                    camPos, camRot, false, finalR, finalRotR, effShoulderOffsetR, desiredProp, drv);

                // The old pose is camera-local, so recheck it in the current camera and obstacle transforms.
                // Door fallback keeps the locked paw aimed at the handle (rotation must not revert to idle).
                if (!clearL && _hasLastSafeWristL)
                    clearL = ResolveDisplayedSingleHandPose(camPos, camRot, true, _lastSafeWristPosL,
                        drv.IsDoorOpening && pushWithLeft ? _doorWristRotL : _lastSafeWristRotL,
                        effShoulderOffsetL, desiredProp, drv);
                if (!clearR && _hasLastSafeWristR)
                    clearR = ResolveDisplayedSingleHandPose(camPos, camRot, false, _lastSafeWristPosR,
                        drv.IsDoorOpening && !pushWithLeft ? _doorWristRotR : _lastSafeWristRotR,
                        effShoulderOffsetR, desiredProp, drv);

                if (clearL)
                {
                    _lastSafeWristPosL = _wristL.localPosition;
                    _lastSafeWristRotL = _wristL.localRotation;
                    _hasLastSafeWristL = true;
                }
                else
                {
                    RestoreArmWithoutProp(true, camPos, camRot, effShoulderOffsetL);
                }

                if (clearR)
                {
                    _lastSafeWristPosR = _wristR.localPosition;
                    _lastSafeWristRotR = _wristR.localRotation;
                    _hasLastSafeWristR = true;
                }
                else
                {
                    RestoreArmWithoutProp(false, camPos, camRot, effShoulderOffsetR);
                }

                if ((!clearL && HasLeftCompanionProp(desiredProp)) || !clearR)
                {
                    if (!drv.IsWorkingMotionActive && desiredProp != PropKind.None)
                    {
                        _carriedPropStowWeight = 1f;
                        _postDoorStowHoldTimer = 0.38f;
                    }
                    desiredProp = PropKind.None;
                }

                if (drv.IsDoorOpening && drv.HasDoorHandleWorldPos)
                {
                    Transform paw = pushWithLeft ? _wristL : _wristR;
                    Vector3 pawTipWorld = paw.TransformPoint(DoorPawTipLocal);
                    _lastDoorHandToHandleDistance = Vector3.Distance(pawTipWorld, drv.DoorHandleWorldPos);
                    bool verticalOk = Mathf.Abs(drv.DoorHandleWorldPos.y - pawTipWorld.y) <= DoorHandMaxVerticalDelta;
                    _isDoorHandContactValid = (pushWithLeft ? clearL : clearR) && doorContactWeight > 0.25f &&
                        verticalOk && _lastDoorHandToHandleDistance <= DoorHandContactMaxDistance;
                }
                _wasToolMaster = false;
            }

            if (!useToolMaster && IsCenterMasterProp(desiredProp))
            {
                desiredProp = PropKind.None;
            }
            ApplyPropKind(desiredProp, dt);
            UpdateMagicSparkle(camPos, camRot, drv, pushWithLeft, drv.IsDoorOpening ? doorContactWeight : 0f, dt);
        }

        private void ApplyWorkstationAnchorFraming(
            TuanziWorkMotionDriver drv,
            Vector3 camPos,
            Quaternion camRot,
            bool useToolMaster,
            ref Vector3 wristL,
            ref Vector3 wristR,
            ref Vector3 wristRotR,
            ref Vector3 toolPos,
            ref Vector3 toolRot,
            ref Vector3 workShoulderOffsetL,
            ref Vector3 workShoulderOffsetR)
        {
            if (drv == null || !drv.HasPropAnchorWorldPos || _root == null || _owner == null) return;
            if (drv.CurrentStyle == TuanziWorkMotionStyle.CozySleepBed) return;

            // Compute look-away yaw relative to character body forward (matches _fpLookYawOffset with zero M1 dependency)
            Vector3 bodyFwd = _owner.transform.forward;
            bodyFwd.y = 0f;
            Vector3 camFwd = camRot * Vector3.forward;
            camFwd.y = 0f;
            float lookYawAbs = (bodyFwd.sqrMagnitude > 1e-4f && camFwd.sqrMagnitude > 1e-4f)
                ? Mathf.Abs(Vector3.SignedAngle(bodyFwd.normalized, camFwd.normalized, Vector3.up))
                : 0f;

            // Gentle look-away attenuation when the player turns head away from the workstation
            float anchorWeight = 1f - 0.80f * SmoothRange(18f, 72f, lookYawAbs);
            float lookAwayDrop = SmoothRange(32f, 80f, lookYawAbs);

            Vector3 anchorWorld = drv.PropAnchorWorldPos;
            Vector3 anchorLocal = _root.InverseTransformPoint(anchorWorld);
            if (anchorLocal.z < 0.22f || anchorLocal.z > 1.75f || Mathf.Abs(anchorLocal.x) > 0.95f)
            {
                if (lookAwayDrop > 0.01f)
                {
                    if (useToolMaster) toolPos.y -= 0.035f * lookAwayDrop;
                    else { wristL.y -= 0.030f * lookAwayDrop; wristR.y -= 0.030f * lookAwayDrop; }
                }
                return;
            }

            if (useToolMaster)
            {
                float bx = Mathf.Clamp(anchorLocal.x * 0.14f, -0.022f, 0.022f);
                float by = Mathf.Clamp((anchorLocal.y - (-0.16f)) * 0.16f, -0.018f, 0.020f);
                float bz = Mathf.Clamp((anchorLocal.z - 0.56f) * 0.08f, -0.012f, 0.014f);
                toolPos += new Vector3(bx, by, bz) * anchorWeight;
                toolPos.y -= 0.022f * lookAwayDrop;
            }
            else
            {
                float bx = Mathf.Clamp(anchorLocal.x * 0.12f, -0.020f, 0.020f);
                float by = Mathf.Clamp((anchorLocal.y - (-0.16f)) * 0.14f, -0.016f, 0.018f);
                float bz = Mathf.Clamp((anchorLocal.z - 0.56f) * 0.06f, -0.010f, 0.012f);
                Vector3 bias = new Vector3(bx, by, bz) * anchorWeight + new Vector3(0f, -0.020f * lookAwayDrop, 0f);
                // Apply symmetrically using a constant neutral Y reference so inter-hand separation and stroke amplitude remain 100% undamped
                wristL += bias;
                wristR += bias;
            }
        }

        private static float SmoothRange(float edge0, float edge1, float value)
        {
            return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(edge0, edge1, value));
        }

        private static float BlendClearanceAsymmetric(float current, float target, float dt)
        {
            // Immediate frame-0 avoidance when obstacle grows closer; smooth recovery only when backing away (P0-D)
            if (dt <= 0f || target >= current) return target;
            return Mathf.Lerp(current, target, 1f - Mathf.Exp(-10f * dt));
        }

        private static float BlendClearanceSigned(float current, float target, float dt)
        {
            if (dt <= 0f || Mathf.Abs(target) >= Mathf.Abs(current) || (target * current < 0f && Mathf.Abs(target) > 0.004f))
            {
                return target;
            }
            return Mathf.Lerp(current, target, 1f - Mathf.Exp(-10f * dt));
        }

        private static ToolClearanceProfile GetToolClearanceProfile(PropKind kind, float fallbackFrontExtent)
        {
            switch (kind)
            {
                case PropKind.BreadPeel:
                    return new ToolClearanceProfile(0.085f, 0.20f, 0.025f, 0.045f);
                case PropKind.RollingPin:
                    return new ToolClearanceProfile(0.175f, 0.052f, 0.004f, 0.022f);
                case PropKind.MilkTeaShaker:
                    return new ToolClearanceProfile(0.085f, 0.060f, 0.055f, 0.045f);
                case PropKind.JamJar:
                    return new ToolClearanceProfile(0.090f, 0.060f, 0.045f, 0.045f);
                case PropKind.SupplyCrate:
                    return new ToolClearanceProfile(0.125f, 0.095f, 0.065f, 0.052f);
                case PropKind.QuiltedBlanket:
                    return new ToolClearanceProfile(0.290f, 0.150f, 0.055f, 0.048f);
                default:
                    return new ToolClearanceProfile(0.11f, Mathf.Max(0.06f, fallbackFrontExtent), 0.04f, 0.045f);
            }
        }

        private void ComputeTwoHandToolClearance(
            Vector3 camPos,
            Quaternion camRot,
            Vector3 toolPos,
            Quaternion toolRot,
            Vector3 gripOffsetL,
            Vector3 gripOffsetR,
            ToolClearanceProfile prof,
            out float pullZ,
            out float shiftX,
            out float liftY)
        {
            pullZ = 0f;
            shiftX = 0f;
            liftY = 0f;

            Vector3 fwd = camRot * Vector3.forward;
            Vector3 right = camRot * Vector3.right;
            float r = prof.ProbeRadius;

            // 1. Center front edge ray
            float centerDepth = Mathf.Clamp(toolPos.z + prof.FrontExtentZ + 0.03f, 0.30f, 0.68f);
            Vector3 centerOrigin = camPos + camRot * new Vector3(toolPos.x, toolPos.y, 0.04f);
            float centerHit = SphereProbe(centerOrigin, fwd, r, centerDepth);
            float pullCenter = centerHit < centerDepth ? Mathf.Clamp(centerDepth - centerHit, 0f, 0.26f) : 0f;

            // 2. Left & Right tool edge rays (covering full width of rolling pin, crate, blanket, peel)
            float edgeDepth = Mathf.Clamp(toolPos.z + prof.FrontExtentZ * 0.88f + 0.03f, 0.28f, 0.64f);
            Vector3 leftOrigin = camPos + camRot * new Vector3(toolPos.x - prof.HalfWidthX, toolPos.y, 0.04f);
            float leftHit = SphereProbe(leftOrigin, fwd, r * 0.90f, edgeDepth);
            float pullLeft = leftHit < edgeDepth ? Mathf.Clamp(edgeDepth - leftHit, 0f, 0.24f) : 0f;

            Vector3 rightOrigin = camPos + camRot * new Vector3(toolPos.x + prof.HalfWidthX, toolPos.y, 0.04f);
            float rightHit = SphereProbe(rightOrigin, fwd, r * 0.90f, edgeDepth);
            float pullRight = rightHit < edgeDepth ? Mathf.Clamp(edgeDepth - rightHit, 0f, 0.24f) : 0f;

            // 3. Lower tool edge ray (detects hearth ledges, counters, bed frames beneath the camera sightline)
            Vector3 lowerOrigin = camPos + camRot * new Vector3(toolPos.x, toolPos.y - prof.LowerExtentY, 0.04f);
            float lowerHit = SphereProbe(lowerOrigin, fwd, r * 0.85f, centerDepth);
            float pullLower = lowerHit < centerDepth ? Mathf.Clamp(centerDepth - lowerHit, 0f, 0.24f) : 0f;

            // 4. Lateral side sweeps from tool center out to +/- HalfWidthX (catches side walls, doorframes, headboards)
            Vector3 toolWorldCenter = camPos + camRot * toolPos;
            float latCheck = prof.HalfWidthX + 0.035f;
            float latLeftHit = SphereProbe(toolWorldCenter, -right, r * 0.80f, latCheck);
            float latRightHit = SphereProbe(toolWorldCenter, right, r * 0.80f, latCheck);
            float latPushRight = latLeftHit < latCheck ? Mathf.Clamp(latCheck - latLeftHit, 0f, 0.14f) : 0f;
            float latPushLeft = latRightHit < latCheck ? Mathf.Clamp(latCheck - latRightHit, 0f, 0.14f) : 0f;

            // 5. Hand grip rays (verify neither gripped wrist enters side furniture/walls)
            Vector3 gripL = toolPos + toolRot * gripOffsetL;
            Vector3 gripR = toolPos + toolRot * gripOffsetR;
            float gripDepthL = Mathf.Clamp(gripL.z + 0.06f, 0.22f, 0.56f);
            float gripDepthR = Mathf.Clamp(gripR.z + 0.06f, 0.22f, 0.56f);
            float hitGripL = SphereProbe(camPos + camRot * new Vector3(gripL.x, gripL.y, 0.04f), fwd, 0.042f, gripDepthL);
            float hitGripR = SphereProbe(camPos + camRot * new Vector3(gripR.x, gripR.y, 0.04f), fwd, 0.042f, gripDepthR);
            float pullGripL = hitGripL < gripDepthL ? Mathf.Clamp(gripDepthL - hitGripL, 0f, 0.22f) : 0f;
            float pullGripR = hitGripR < gripDepthR ? Mathf.Clamp(gripDepthR - hitGripR, 0f, 0.22f) : 0f;

            // Combine into unified rigid tool correction (lift over ledges when upper path is clear, shift away from side walls, retract depth)
            if (pullLower > pullCenter + 0.02f)
            {
                liftY = Mathf.Clamp((pullLower - pullCenter) * 0.65f, 0f, 0.10f);
            }
            shiftX = Mathf.Clamp((pullLeft - pullRight) * 0.45f + (latPushRight - latPushLeft), -0.14f, 0.14f);
            float sidePull = Mathf.Max(Mathf.Max(pullLeft, pullRight), Mathf.Max(pullGripL, pullGripR));
            float lowerRemainingPull = Mathf.Max(0f, pullLower - liftY * 1.15f);
            pullZ = Mathf.Clamp(Mathf.Max(Mathf.Max(pullCenter, lowerRemainingPull), sidePull), 0f, 0.26f);
        }

        private static bool ClampToolToDualArmReach(
            ref Vector3 toolPos,
            Quaternion toolRot,
            Vector3 gripOffsetL,
            Vector3 gripOffsetR,
            float maxReach,
            Vector3 shoulderOffsetL = default,
            Vector3 shoulderOffsetR = default)
        {
            Vector3 startPos = toolPos;
            Vector3 offL = toolRot * gripOffsetL;
            Vector3 offR = toolRot * gripOffsetR;
            Vector3 centerL = ShoulderLocalL + shoulderOffsetL - offL;
            Vector3 centerR = ShoulderLocalR + shoulderOffsetR - offR;
            const float minReach = 0.085f;

            // Alternating projection onto the intersection of both shoulder reach spheres (convex, converges in <= 6 iterations) (P1-D / R3-05)
            for (int iter = 0; iter < 6; iter++)
            {
                Vector3 dL = toolPos - centerL;
                float lenL = dL.magnitude;
                if (lenL > maxReach)
                {
                    toolPos = centerL + (dL / lenL) * maxReach;
                }
                else if (lenL < minReach && lenL > 1e-5f)
                {
                    toolPos = centerL + (dL / lenL) * minReach;
                }

                Vector3 dR = toolPos - centerR;
                float lenR = dR.magnitude;
                if (lenR > maxReach)
                {
                    toolPos = centerR + (dR / lenR) * maxReach;
                }
                else if (lenR < minReach && lenR > 1e-5f)
                {
                    toolPos = centerR + (dR / lenR) * minReach;
                }
            }

            return (toolPos - startPos).sqrMagnitude > 1e-7f;
        }

        private bool IsCarriedPropNearDoor(Vector3 camPos, Quaternion camRot)
        {
            if (HasDoorProxyInSphere(camPos, 0.46f)) return true;
            Vector3 carryProbeWorld = camPos + camRot * new Vector3(0.158f, -0.158f, 0.32f);
            return HasDoorProxyInSphere(carryProbeWorld, 0.22f);
        }

        private bool HasDoorProxyInSphere(Vector3 worldCenter, float radius)
        {
            int count = Physics.OverlapSphereNonAlloc(worldCenter, radius, _clearOverlaps, ~0, QueryTriggerInteraction.Ignore);
            Collider[] cols = _clearOverlaps;
            if (count == _clearOverlaps.Length)
            {
                cols = Physics.OverlapSphere(worldCenter, radius, ~0, QueryTriggerInteraction.Ignore);
                count = cols.Length;
            }
            for (int i = 0; i < count; i++)
            {
                Collider col = cols[i];
                if (col == null || !col.enabled || col.isTrigger || col == _probeCollider) continue;
                string n = col.name;
                if (n.StartsWith("CamProxy_Door", System.StringComparison.Ordinal))
                {
                    return true;
                }
            }
            return false;
        }

        private int PopulateTwoHandProbePoints(PropKind kind)
        {
            switch (kind)
            {
                case PropKind.BreadPeel:
                    _propProbeBuf[0] = new Vector4( 0.000f,  0.012f,  0.201f, 0.022f); // peel front tip
                    _propProbeBuf[1] = new Vector4(-0.074f,  0.012f,  0.130f, 0.022f); // blade left edge
                    _propProbeBuf[2] = new Vector4( 0.074f,  0.012f,  0.130f, 0.022f); // blade right edge
                    _propProbeBuf[3] = new Vector4( 0.000f,  0.072f,  0.130f, 0.030f); // loaf crown
                    _propProbeBuf[4] = new Vector4( 0.000f,  0.000f, -0.175f, 0.018f); // rear handle tail
                    return 5;
                case PropKind.RollingPin:
                    _propProbeBuf[0] = new Vector4(-0.170f,  0.000f,  0.000f, 0.018f); // left handle end
                    _propProbeBuf[1] = new Vector4( 0.170f,  0.000f,  0.000f, 0.018f); // right handle end
                    _propProbeBuf[2] = new Vector4(-0.085f,  0.000f,  0.000f, 0.022f); // barrel left
                    _propProbeBuf[3] = new Vector4( 0.000f,  0.000f,  0.000f, 0.022f); // barrel center
                    _propProbeBuf[4] = new Vector4( 0.085f,  0.000f,  0.000f, 0.022f); // barrel right
                    return 5;
                case PropKind.MilkTeaShaker:
                    _propProbeBuf[0] = new Vector4( 0.000f, -0.045f,  0.000f, 0.036f); // bottom base
                    _propProbeBuf[1] = new Vector4( 0.000f,  0.094f,  0.000f, 0.024f); // cap top
                    _propProbeBuf[2] = new Vector4(-0.040f,  0.035f,  0.000f, 0.022f); // left wall
                    _propProbeBuf[3] = new Vector4( 0.040f,  0.035f,  0.000f, 0.022f); // right wall
                    return 4;
                case PropKind.JamJar:
                    _propProbeBuf[0] = new Vector4( 0.000f, -0.032f,  0.000f, 0.038f);
                    _propProbeBuf[1] = new Vector4( 0.000f,  0.056f,  0.000f, 0.040f);
                    return 2;
                case PropKind.SupplyCrate:
                    _propProbeBuf[0] = new Vector4(-0.088f,  0.010f,  0.068f, 0.028f);
                    _propProbeBuf[1] = new Vector4( 0.088f,  0.010f,  0.068f, 0.028f);
                    _propProbeBuf[2] = new Vector4(-0.088f, -0.045f,  0.068f, 0.024f);
                    _propProbeBuf[3] = new Vector4( 0.088f, -0.045f,  0.068f, 0.024f);
                    _propProbeBuf[4] = new Vector4( 0.000f,  0.010f,  0.068f, 0.030f);
                    return 5;
                case PropKind.QuiltedBlanket:
                    _propProbeBuf[0] = new Vector4(-0.285f,  0.005f,  0.040f, 0.030f); // outer left fold
                    _propProbeBuf[1] = new Vector4( 0.285f,  0.005f,  0.040f, 0.030f); // outer right fold
                    _propProbeBuf[2] = new Vector4( 0.000f, -0.015f,  0.155f, 0.028f); // front center edge
                    _propProbeBuf[3] = new Vector4(-0.235f, -0.015f,  0.140f, 0.026f); // front left corner
                    _propProbeBuf[4] = new Vector4( 0.235f, -0.015f,  0.140f, 0.026f); // front right corner
                    return 5;
                default:
                    _propProbeBuf[0] = new Vector4(0f, 0f, 0.06f, 0.035f);
                    return 1;
            }
        }

        private int PopulateSingleHandProbePoints(PropKind kind, bool isLeft)
        {
            if (kind == PropKind.None) return 0;

            if (isLeft)
            {
                switch (kind)
                {
                    case PropKind.CoffeePour:
                        _propProbeBuf[0] = new Vector4(0.000f, 0.060f, 0.010f, 0.038f); // cup rim
                        _propProbeBuf[1] = new Vector4(0.000f, 0.016f, 0.010f, 0.032f); // cup base
                        return 2;
                    case PropKind.WokSpatula:
                        _propProbeBuf[0] = new Vector4( 0.000f, 0.010f, 0.225f, 0.028f); // wok front rim
                        _propProbeBuf[1] = new Vector4(-0.088f, 0.010f, 0.135f, 0.026f); // wok left rim
                        _propProbeBuf[2] = new Vector4( 0.088f, 0.010f, 0.135f, 0.026f); // wok right rim
                        return 3;
                    case PropKind.SickleWheat:
                        _propProbeBuf[0] = new Vector4(0.000f, 0.075f, 0.045f, 0.035f);
                        return 1;
                    case PropKind.BerryBasket:
                        _propProbeBuf[0] = new Vector4(0.000f, 0.030f, 0.025f, 0.055f);
                        return 1;
                    case PropKind.QuillNotebook:
                        _propProbeBuf[0] = new Vector4( 0.000f, 0.020f, 0.100f, 0.028f);
                        _propProbeBuf[1] = new Vector4(-0.052f, 0.020f, 0.035f, 0.024f);
                        _propProbeBuf[2] = new Vector4( 0.052f, 0.020f, 0.035f, 0.024f);
                        return 3;
                    default:
                        return 0;
                }
            }

            switch (kind)
            {
                case PropKind.PorcelainTeacup:
                    // Full teacup silhouette in _propAnchorR local space: saucer ring (r=0.055), cup rim (y=0.061), base & C-handle (P0-D)
                    _propProbeBuf[0] = new Vector4( 0.000f, 0.016f,  0.006f, 0.022f); // saucer center / base
                    _propProbeBuf[1] = new Vector4( 0.055f, 0.019f,  0.006f, 0.016f); // saucer +X rim
                    _propProbeBuf[2] = new Vector4(-0.055f, 0.019f,  0.006f, 0.016f); // saucer -X rim
                    _propProbeBuf[3] = new Vector4( 0.000f, 0.019f,  0.061f, 0.016f); // saucer +Z front rim
                    _propProbeBuf[4] = new Vector4( 0.000f, 0.019f, -0.049f, 0.016f); // saucer -Z back rim
                    _propProbeBuf[5] = new Vector4( 0.000f, 0.061f,  0.042f, 0.016f); // cup front rim
                    _propProbeBuf[6] = new Vector4( 0.036f, 0.061f,  0.006f, 0.016f); // cup +X rim
                    _propProbeBuf[7] = new Vector4(-0.046f, 0.042f,  0.006f, 0.016f); // cup C-handle outer arc
                    _propProbeBuf[8] = new Vector4( 0.000f, 0.061f, -0.028f, 0.016f); // cup rear rim
                    return 9;
                case PropKind.CoffeePour:
                    _propProbeBuf[0] = new Vector4( 0.000f, 0.022f, 0.020f, 0.044f); // kettle body
                    _propProbeBuf[1] = new Vector4(-0.095f, 0.072f, 0.065f, 0.018f); // spout tip
                    _propProbeBuf[2] = new Vector4( 0.044f, 0.026f, 0.010f, 0.018f); // handle
                    return 3;
                case PropKind.WokSpatula:
                    _propProbeBuf[0] = new Vector4(0.000f, 0.010f, 0.155f, 0.024f); // blade tip
                    _propProbeBuf[1] = new Vector4(0.000f, 0.005f, 0.080f, 0.018f); // shaft
                    return 2;
                case PropKind.AxeHandle:
                    _propProbeBuf[0] = new Vector4(0.000f, 0.110f, 0.100f, 0.036f); // axe edge
                    _propProbeBuf[1] = new Vector4(0.000f, 0.145f, 0.055f, 0.026f); // head crown
                    return 2;
                case PropKind.Pickaxe:
                    _propProbeBuf[0] = new Vector4(-0.080f, 0.105f, 0.045f, 0.020f);
                    _propProbeBuf[1] = new Vector4( 0.080f, 0.105f, 0.045f, 0.020f);
                    _propProbeBuf[2] = new Vector4( 0.000f, 0.115f, 0.045f, 0.024f);
                    return 3;
                case PropKind.SickleWheat:
                    _propProbeBuf[0] = new Vector4(-0.055f, 0.095f, 0.055f, 0.020f);
                    return 1;
                case PropKind.BerryBasket:
                    _propProbeBuf[0] = new Vector4(0.000f, 0.035f, 0.035f, 0.032f);
                    return 1;
                case PropKind.MilkPail:
                    _propProbeBuf[0] = new Vector4(0.000f, 0.000f, 0.025f, 0.044f);
                    _propProbeBuf[1] = new Vector4(0.000f, 0.048f, 0.025f, 0.044f);
                    return 2;
                case PropKind.CraftMallet:
                    _propProbeBuf[0] = new Vector4(-0.0225f, 0.071f, 0.0725f, 0.018f); // head front-left corner
                    _propProbeBuf[1] = new Vector4( 0.0225f, 0.071f, 0.0725f, 0.018f); // head front-right corner
                    _propProbeBuf[2] = new Vector4(-0.0225f, 0.071f, -0.0125f, 0.018f); // head rear-left corner
                    _propProbeBuf[3] = new Vector4( 0.0225f, 0.071f, -0.0125f, 0.018f); // head rear-right corner
                    _propProbeBuf[4] = new Vector4( 0.0000f, 0.119f, 0.0500f, 0.016f); // head top ridge
                    _propProbeBuf[5] = new Vector4( 0.0000f, 0.031f, 0.0525f, 0.020f); // OBB bounds FwdTip sample
                    _propProbeBuf[6] = new Vector4(-0.0021f, -0.037f, 0.030f, 0.020f); // OBB bounds BottomSpan left sample
                    _propProbeBuf[7] = new Vector4( 0.0021f, -0.037f, 0.030f, 0.020f); // OBB bounds BottomSpan right sample
                    _propProbeBuf[8] = new Vector4( 0.0000f, 0.031f, -0.0225f, 0.020f); // OBB bounds LengthBody back sample
                    _propProbeBuf[9] = new Vector4( 0.0000f, -0.057f, 0.000f, 0.014f); // handle bottom tail
                    _propProbeBuf[10] = new Vector4(0.0000f, 0.097f, 0.020f, 0.014f); // handle top near head
                    return 11;
                case PropKind.QuillNotebook:
                    _propProbeBuf[0] = new Vector4(-0.020f, 0.105f, 0.045f, 0.018f);
                    return 1;
                case PropKind.BrassFocusRing:
                    _propProbeBuf[0] = new Vector4(0.000f, 0.018f, 0.055f, 0.034f);
                    return 1;
                case PropKind.ServiceBell:
                    _propProbeBuf[0] = new Vector4(0.000f, 0.026f, 0.025f, 0.036f);
                    return 1;
                case PropKind.JoystickSlap:
                    _propProbeBuf[0] = new Vector4(0.000f, 0.022f, 0.035f, 0.026f);
                    return 1;
                default:
                    return 0;
            }
        }

        private bool TryComputePointDepenetration(Vector3 worldPt, float radius, out Vector3 pushWorld)
        {
            pushWorld = Vector3.zero;
            Transform ownerRoot = _owner != null ? _owner.transform : null;

            int count = Physics.OverlapSphereNonAlloc(worldPt, radius, _clearOverlaps, ~0, QueryTriggerInteraction.Ignore);
            Collider[] cols = _clearOverlaps;
            if (count == _clearOverlaps.Length)
            {
                cols = Physics.OverlapSphere(worldPt, radius, ~0, QueryTriggerInteraction.Ignore);
                count = cols.Length;
            }

            if (count == 0) return false;

            SphereCollider probe = EnsureProbeCollider();
            probe.radius = radius;
            bool hitAny = false;

            for (int i = 0; i < count; i++)
            {
                Collider col = cols[i];
                if (ShouldIgnoreRigCollision(col, ownerRoot)) continue;

                bool resolved = false;
                bool isNonConvexMesh = col is MeshCollider mc && !mc.convex;
                if (!isNonConvexMesh &&
                    Physics.ComputePenetration(
                        probe, worldPt + pushWorld, Quaternion.identity,
                        col, col.transform.position, col.transform.rotation,
                        out Vector3 sepDir, out float sepDist))
                {
                    if (sepDist > 0.0001f && sepDir.sqrMagnitude > 1e-6f)
                    {
                        pushWorld += sepDir.normalized * Mathf.Min(0.28f, sepDist + 0.004f);
                        hitAny = true;
                        resolved = true;
                    }
                }

                if (!resolved)
                {
                    Vector3 closest = col.ClosestPoint(worldPt + pushWorld);
                    Vector3 delta = (worldPt + pushWorld) - closest;
                    float dist = delta.magnitude;
                    if (dist < radius && dist > 1e-5f)
                    {
                        pushWorld += (delta / dist) * Mathf.Min(0.22f, radius - dist + 0.004f);
                        hitAny = true;
                    }
                }
            }

            return hitAny;
        }

        private bool ResolveFinalTwoHandClearanceStep(
            Vector3 camPos,
            Quaternion camRot,
            Vector3 origToolPos,
            ref Vector3 toolPos,
            Quaternion toolRot,
            PropKind kind,
            Vector3 gripOffsetL,
            Vector3 gripOffsetR,
            Vector3 supportLocal = default,
            bool hasSupport = false)
        {
            int count = PopulateTwoHandProbePoints(kind);
            if (count + 2 <= _propProbeBuf.Length)
            {
                _propProbeBuf[count++] = new Vector4(gripOffsetL.x, gripOffsetL.y, gripOffsetL.z, 0.034f);
                _propProbeBuf[count++] = new Vector4(gripOffsetR.x, gripOffsetR.y, gripOffsetR.z, 0.034f);
            }

            Vector3 camFwd = camRot * Vector3.forward;
            Quaternion invCamRot = Quaternion.Inverse(camRot);
            float maxBackPullZ = 0f;
            float neededLiftY = 0f;
            Vector3 maxPosPush = Vector3.zero;
            Vector3 minNegPush = Vector3.zero;
            bool anyAdjust = false;

            // Support-plane probe: keep the working end resting ON TOP of the surface below it
            // (counter slab, hearth ledge) instead of letting depenetration push it under the lip (R3-07).
            if (hasSupport)
            {
                Vector3 supportWorld = camPos + camRot * (toolPos + toolRot * supportLocal);
                int supCount = Physics.OverlapSphereNonAlloc(supportWorld, 0.05f, _clearOverlaps, ~0, QueryTriggerInteraction.Ignore);
                Collider[] supCols = _clearOverlaps;
                if (supCount == _clearOverlaps.Length)
                {
                    supCols = Physics.OverlapSphere(supportWorld, 0.05f, ~0, QueryTriggerInteraction.Ignore);
                    supCount = supCols.Length;
                }
                Transform ownerRoot = _owner != null ? _owner.transform : null;
                for (int i = 0; i < supCount; i++)
                {
                    Collider col = supCols[i];
                    if (ShouldIgnoreRigCollision(col, ownerRoot)) continue;
                    float topY = col.bounds.max.y;
                    if (topY > supportWorld.y - 0.002f && topY < supportWorld.y + 0.11f &&
                        col.bounds.max.y - col.bounds.min.y > 0.02f)
                    {
                        float lift = topY + 0.004f - supportWorld.y;
                        if (lift > neededLiftY) neededLiftY = lift;
                    }
                }
                if (neededLiftY > 0.001f)
                {
                    neededLiftY = Mathf.Min(neededLiftY, 0.08f);
                    anyAdjust = true;
                }
            }

            for (int i = 0; i < count; i++)
            {
                Vector4 p = _propProbeBuf[i];
                Vector3 ptLocal = toolPos + toolRot * new Vector3(p.x, p.y, p.z);
                float r = p.w;

                // 1. Forward segment sweep from near-camera plane catches thin walls/door leaves
                float startZ = Mathf.Min(0.05f, ptLocal.z);
                float segLen = ptLocal.z - startZ;
                if (segLen > 0.015f)
                {
                    Vector3 sweepOrigin = camPos + camRot * new Vector3(ptLocal.x, ptLocal.y, startZ);
                    float hitDist = SphereProbe(sweepOrigin, camFwd, r, segLen + 0.005f);
                    if (hitDist < segLen)
                    {
                        float neededPull = segLen - hitDist + 0.005f;
                        if (neededPull > maxBackPullZ) maxBackPullZ = neededPull;
                        anyAdjust = true;
                    }
                }

                // 2. Exact 3D ComputePenetration depenetration resolves lateral/vertical/depth overlap on frame 0
                Vector3 ptWorld = camPos + camRot * ptLocal;
                if (TryComputePointDepenetration(ptWorld, r + 0.004f, out Vector3 pushWorld))
                {
                    Vector3 pushLocal = invCamRot * pushWorld;
                    maxPosPush = Vector3.Max(maxPosPush, pushLocal);
                    minNegPush = Vector3.Min(minNegPush, pushLocal);
                    anyAdjust = true;
                }
            }

            if (!anyAdjust) return false;

            Vector3 step = new Vector3(
                maxPosPush.x + minNegPush.x,
                Mathf.Max(maxPosPush.y + minNegPush.y, neededLiftY),
                Mathf.Min(maxPosPush.z + minNegPush.z, -maxBackPullZ));
            if (step.sqrMagnitude < 1e-7f) return false;

            Vector3 prev = toolPos;
            toolPos += step;
            Vector3 totalDelta = toolPos - origToolPos;
            totalDelta.x = Mathf.Clamp(totalDelta.x, -0.20f, 0.20f);
            totalDelta.y = Mathf.Clamp(totalDelta.y, -0.10f, 0.24f);
            totalDelta.z = Mathf.Clamp(totalDelta.z, -0.32f, 0.04f);
            toolPos = origToolPos + totalDelta;
            return (toolPos - prev).sqrMagnitude > 1e-7f;
        }

        private void ResolveClosedLoopSingleHand(
            Vector3 camPos,
            Quaternion camRot,
            bool isLeft,
            ref Vector3 wristPos,
            ref Quaternion wristRot,
            Vector3 shoulderOffset,
            PropKind kind)
        {
            Vector3 propAnchorOffset = isLeft ? PropAnchorLocalL : PropAnchorLocalR;
            int propCount = PopulateSingleHandProbePoints(kind, isLeft);
            int totalCount = 0;

            for (int i = 0; i < propCount && totalCount < _propProbeBuf.Length - 2; i++)
            {
                Vector4 p = _propProbeBuf[i];
                _propProbeBuf[totalCount++] = new Vector4(
                    propAnchorOffset.x + p.x,
                    propAnchorOffset.y + p.y,
                    propAnchorOffset.z + p.z,
                    p.w);
            }
            // Cover both ends of the palm, including the raised thumb. Pull back even
            // during the handle gesture, with a small margin for motion of the leaf.
            _propProbeBuf[totalCount++] = new Vector4(0f, 0f, 0f, 0.052f);
            _propProbeBuf[totalCount++] = new Vector4(0f, 0.004f, 0.024f, 0.058f);

            Vector3 camFwd = camRot * Vector3.forward;
            Quaternion invCamRot = Quaternion.Inverse(camRot);
            Vector3 origWristPos = wristPos;

            // Unified convergence loop: IK reach & wrist-twist clamping runs BEFORE probing so rotated prop probes match final displayed Transform 1:1 (R3-05)
            for (int iter = 0; iter < 4; iter++)
            {
                SolveArmPoseKinematics(isLeft, wristPos, wristRot, shoulderOffset, out Vector3 solvedWrist, out Quaternion solvedRot, out _);
                wristPos = solvedWrist;
                wristRot = solvedRot;

                float maxBackPullZ = 0f;
                Vector3 maxPosPush = Vector3.zero;
                Vector3 minNegPush = Vector3.zero;
                bool anyAdjust = false;

                for (int i = 0; i < totalCount; i++)
                {
                    Vector4 p = _propProbeBuf[i];
                    Vector3 ptLocal = wristPos + wristRot * new Vector3(p.x, p.y, p.z);
                    float r = p.w;

                    float startZ = Mathf.Min(0.05f, ptLocal.z);
                    float segLen = ptLocal.z - startZ;
                    if (segLen > 0.015f)
                    {
                        Vector3 sweepOrigin = camPos + camRot * new Vector3(ptLocal.x, ptLocal.y, startZ);
                        float hitDist = SphereProbe(sweepOrigin, camFwd, r, segLen + 0.005f);
                        if (hitDist < segLen)
                        {
                            float neededPull = segLen - hitDist + 0.005f;
                            if (neededPull > maxBackPullZ) maxBackPullZ = neededPull;
                            anyAdjust = true;
                        }
                    }

                    Vector3 ptWorld = camPos + camRot * ptLocal;
                    if (TryComputePointDepenetration(ptWorld, r + 0.004f, out Vector3 pushWorld))
                    {
                        Vector3 pushLocal = invCamRot * pushWorld;
                        maxPosPush = Vector3.Max(maxPosPush, pushLocal);
                        minNegPush = Vector3.Min(minNegPush, pushLocal);
                        anyAdjust = true;
                    }
                }

                if (!anyAdjust) break;

                Vector3 step = new Vector3(
                    maxPosPush.x + minNegPush.x,
                    maxPosPush.y + minNegPush.y,
                    Mathf.Min(maxPosPush.z + minNegPush.z, -maxBackPullZ));
                if (step.sqrMagnitude < 1e-7f) break;

                Vector3 prev = wristPos;
                wristPos += step;
                Vector3 totalDelta = wristPos - origWristPos;
                totalDelta.x = Mathf.Clamp(totalDelta.x, -0.20f, 0.20f);
                totalDelta.y = Mathf.Clamp(totalDelta.y, -0.14f, 0.18f);
                totalDelta.z = Mathf.Clamp(totalDelta.z, -0.32f, 0.04f);
                wristPos = origWristPos + totalDelta;
                if ((wristPos - prev).sqrMagnitude < 1e-7f) break;
            }

            // Final clamp after last clearance step so displayed pose always satisfies IK reach & twist limits (R3-05)
            SolveArmPoseKinematics(isLeft, wristPos, wristRot, shoulderOffset, out Vector3 finalWrist, out Quaternion finalRot, out _);
            wristPos = finalWrist;
            wristRot = finalRot;
        }

        private bool HasBlockingPointOverlap(Vector3 worldPt, float radius)
        {
            if (radius <= 0.002f) return false;
            Transform ownerRoot = _owner != null ? _owner.transform : null;
            int count = Physics.OverlapSphereNonAlloc(worldPt, radius, _clearOverlaps, ~0, QueryTriggerInteraction.Ignore);
            Collider[] cols = _clearOverlaps;
            if (count == _clearOverlaps.Length)
            {
                cols = Physics.OverlapSphere(worldPt, radius, ~0, QueryTriggerInteraction.Ignore);
                count = cols.Length;
            }
            for (int i = 0; i < count; i++)
            {
                if (!ShouldIgnoreRigCollision(cols[i], ownerRoot)) return true;
            }
            return false;
        }

        private bool HasRealPostIkTwoHandPenetration(PropKind kind, TuanziWorkMotionDriver drv)
        {
            if (_propAnchorCenter == null) return false;
            int count = PopulateTwoHandProbePoints(kind);
            bool hasWorkAnchor = drv != null && drv.IsWorkingMotionActive && drv.HasPropAnchorWorldPos;
            Vector3 workAnchor = hasWorkAnchor ? drv.PropAnchorWorldPos : Vector3.zero;

            for (int i = 0; i < count; i++)
            {
                Vector4 p = _propProbeBuf[i];
                Vector3 worldPt = _propAnchorCenter.TransformPoint(new Vector3(p.x, p.y, p.z));
                if (hasWorkAnchor && Vector3.Distance(worldPt, workAnchor) <= 0.06f) continue;
                if (HasBlockingPointOverlap(worldPt, Mathf.Max(0.008f, p.w - 0.004f)))
                {
                    return true;
                }
            }

            if (_elbowL != null && _wristL != null &&
                HasBlockingPointOverlap(Vector3.Lerp(_elbowL.position, _wristL.position, 0.55f), 0.024f))
            {
                return true;
            }
            if (_elbowR != null && _wristR != null &&
                HasBlockingPointOverlap(Vector3.Lerp(_elbowR.position, _wristR.position, 0.55f), 0.024f))
            {
                return true;
            }
            return false;
        }

        private bool HasRealPostIkSingleHandPenetration(bool isLeft, PropKind kind, TuanziWorkMotionDriver drv)
        {
            Transform wristTr = isLeft ? _wristL : _wristR;
            Transform propAnchor = isLeft ? _propAnchorL : _propAnchorR;
            if (wristTr == null) return false;

            bool hasWorkAnchor = drv != null && drv.IsWorkingMotionActive && drv.HasPropAnchorWorldPos;
            Vector3 workAnchor = hasWorkAnchor ? drv.PropAnchorWorldPos : Vector3.zero;

            if (propAnchor != null)
            {
                int propCount = PopulateSingleHandProbePoints(kind, isLeft);
                for (int i = 0; i < propCount; i++)
                {
                    Vector4 p = _propProbeBuf[i];
                    Vector3 worldPt = propAnchor.TransformPoint(new Vector3(p.x, p.y, p.z));
                    if (hasWorkAnchor && Vector3.Distance(worldPt, workAnchor) <= 0.06f) continue;
                    if (HasBlockingPointOverlap(worldPt, Mathf.Max(0.008f, p.w - 0.004f)))
                    {
                        return true;
                    }
                }
            }

            Vector3 pawCenterWorld = wristTr.TransformPoint(new Vector3(0f, 0.004f, 0.024f));
            if (HasBlockingPointOverlap(pawCenterWorld, 0.055f) || HasBlockingPointOverlap(wristTr.position, 0.049f))
            {
                return true;
            }
            return false;
        }

        private void SolveArmPoseKinematics(
            bool isLeft,
            Vector3 wristTarget,
            Quaternion wristRot,
            Vector3 shoulderOffset,
            out Vector3 finalWrist,
            out Quaternion clampedWristRot,
            out Vector3 elbowPos)
        {
            Vector3 shoulder = (isLeft ? ShoulderLocalL : ShoulderLocalR) + shoulderOffset;
            Vector3 pole = (isLeft ? PoleLocalL : PoleLocalR) + shoulderOffset;

            Vector3 toWrist = wristTarget - shoulder;
            float rawDist = toWrist.magnitude;
            float dist = Mathf.Clamp(rawDist, 0.085f, MaxIkReach);
            Vector3 dir = rawDist > 1e-4f ? (toWrist / rawDist) : Vector3.forward;
            finalWrist = shoulder + dir * dist;

            float cosA = Mathf.Clamp(
                (UpperArmLength * UpperArmLength + dist * dist - ForearmLength * ForearmLength) / (2f * UpperArmLength * dist),
                -0.995f, 0.995f);
            float sinA = Mathf.Sqrt(Mathf.Max(0f, 1f - cosA * cosA));

            Vector3 prevBend = isLeft ? _lastBendPlaneL : _lastBendPlaneR;
            Vector3 projectedPole = Vector3.ProjectOnPlane(pole - shoulder, dir);
            Vector3 bendPlane = projectedPole;
            if (bendPlane.sqrMagnitude < 1e-4f)
            {
                bendPlane = Vector3.ProjectOnPlane(prevBend, dir);
                if (bendPlane.sqrMagnitude < 1e-4f)
                {
                    Vector3 sideAxis = isLeft ? Vector3.left : Vector3.right;
                    bendPlane = Vector3.ProjectOnPlane(sideAxis, dir);
                    if (bendPlane.sqrMagnitude < 1e-4f) bendPlane = Vector3.down;
                }
            }
            bendPlane.Normalize();
            if (projectedPole.sqrMagnitude < 0.02f && Vector3.Dot(bendPlane, prevBend) < -0.5f)
            {
                bendPlane = -bendPlane;
            }

            elbowPos = shoulder + dir * (UpperArmLength * cosA) + bendPlane * (UpperArmLength * sinA);
            Quaternion foreRot = SafeLookRotation(finalWrist - elbowPos, Vector3.up, -bendPlane);
            clampedWristRot = ClampWristRelativeToForearm(foreRot, wristRot);
        }

        private void SetArmVisibility(bool isLeft, bool visible)
        {
            MeshRenderer upper = isLeft ? _upperRendererL : _upperRendererR;
            MeshRenderer fore = isLeft ? _foreRendererL : _foreRendererR;
            if (upper != null) upper.enabled = visible;
            if (fore != null) fore.enabled = visible;
        }

        /// <summary>
        /// Converged clearance + dual-arm reachability loop, then applies the final displayed
        /// transforms and re-checks real post-IK penetration (R3-05). Returns true only when the
        /// displayed pose is verified collision-free.
        /// </summary>
        private bool ResolveDisplayedTwoHandPose(
            Vector3 camPos,
            Quaternion camRot,
            TuanziWorkMotionDriver drv,
            PropKind kind,
            ref Vector3 toolPos,
            Quaternion toolRot,
            Vector3 gripOffsetL,
            Vector3 gripOffsetR,
            Vector3 wristRotEulerL,
            Vector3 wristRotEulerR,
            Vector3 shoulderOffsetL,
            Vector3 shoulderOffsetR)
        {
            for (int attempt = 0; attempt < 2; attempt++)
            {
                Vector3 origToolPos = toolPos;
                for (int loop = 0; loop < MaxClearanceIterations; loop++)
                {
                    bool movedClear = ResolveFinalTwoHandClearanceStep(
                        camPos, camRot, origToolPos, ref toolPos, toolRot, kind, gripOffsetL, gripOffsetR);
                    bool movedReach = ClampToolToDualArmReach(
                        ref toolPos, toolRot, gripOffsetL, gripOffsetR, DualArmMaxReach, shoulderOffsetL, shoulderOffsetR);
                    if (!movedClear && !movedReach) break;
                }

                _propAnchorCenter.localPosition = toolPos;
                _propAnchorCenter.localRotation = toolRot;
                ApplyArticulatedArm(true, toolPos + toolRot * gripOffsetL, toolRot * Quaternion.Euler(wristRotEulerL), shoulderOffsetL);
                ApplyArticulatedArm(false, toolPos + toolRot * gripOffsetR, toolRot * Quaternion.Euler(wristRotEulerR), shoulderOffsetR);

                if (!HasRealPostIkTwoHandPenetration(kind, drv))
                {
                    SetArmVisibility(true, true);
                    SetArmVisibility(false, true);
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Unified IK reach/wrist-twist clamping + multi-point clearance convergence, applied to
        /// the real transforms and re-verified post-IK (R3-05).
        /// </summary>
        private bool ResolveDisplayedSingleHandPose(
            Vector3 camPos,
            Quaternion camRot,
            bool isLeft,
            Vector3 wristPos,
            Quaternion wristRot,
            Vector3 shoulderOffset,
            PropKind kind,
            TuanziWorkMotionDriver drv)
        {
            for (int attempt = 0; attempt < 2; attempt++)
            {
                ResolveClosedLoopSingleHand(
                    camPos, camRot, isLeft, ref wristPos, ref wristRot, shoulderOffset, kind);
                ApplyArticulatedArm(isLeft, wristPos, wristRot, shoulderOffset);

                if (!HasRealPostIkSingleHandPenetration(isLeft, kind, drv))
                {
                    SetArmVisibility(isLeft, true);
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Safe fallback when no collision-free pose converges: tuck the bare arm close to the
        /// body; if even that penetrates, hide the arm renderers rather than display clipping.
        /// </summary>
        private void RestoreArmWithoutProp(
            bool isLeft,
            Vector3 camPos,
            Quaternion camRot,
            Vector3 shoulderOffset)
        {
            Vector3 tuckPos = new Vector3(isLeft ? -0.170f : 0.170f, -0.220f, 0.225f);
            Quaternion tuckRot = Quaternion.Euler(-24f, isLeft ? 14f : -14f, isLeft ? -8f : 8f);
            bool clear = ResolveDisplayedSingleHandPose(
                camPos, camRot, isLeft, tuckPos, tuckRot, shoulderOffset, PropKind.None,
                drv: null);
            if (!clear)
            {
                SetArmVisibility(isLeft, false);
            }
        }

        private void ApplySmoothedPose(Transform tr, Vector3 localPos, Quaternion localRot, float dt)
        {
            float alpha = dt > 0f ? (1f - Mathf.Exp(-18f * dt)) : 1f;
            tr.localPosition = Vector3.Lerp(tr.localPosition, localPos, alpha);
            tr.localRotation = Quaternion.Slerp(tr.localRotation, localRot, alpha);
        }

        private void ApplyArticulatedArm(bool isLeft, Vector3 wristTarget, Quaternion wristRot, Vector3 shoulderOffset = default)
        {
            Vector3 shoulder = (isLeft ? ShoulderLocalL : ShoulderLocalR) + shoulderOffset;
            Vector3 pole = (isLeft ? PoleLocalL : PoleLocalR) + shoulderOffset;
            Transform shoulderTr = isLeft ? _shoulderL : _shoulderR;
            Transform upperTr = isLeft ? _upperArmL : _upperArmR;
            Transform elbowTr = isLeft ? _elbowL : _elbowR;
            Transform wristTr = isLeft ? _wristL : _wristR;

            // Keep exposed shoulder Transform strictly synced with actual IK shoulder root (P1-04)
            if (shoulderTr != null)
            {
                shoulderTr.localPosition = shoulder;
            }

            Vector3 toWrist = wristTarget - shoulder;
            float rawDist = toWrist.magnitude;
            float dist = Mathf.Clamp(rawDist, 0.085f, MaxIkReach);
            Vector3 dir = rawDist > 1e-4f ? (toWrist / rawDist) : Vector3.forward;
            Vector3 finalWrist = shoulder + dir * dist;

            // Law-of-cosines analytical 2-bone elbow solution with previous-frame stable bend plane (P1-04)
            float cosA = Mathf.Clamp(
                (UpperArmLength * UpperArmLength + dist * dist - ForearmLength * ForearmLength) / (2f * UpperArmLength * dist),
                -0.995f, 0.995f);
            float sinA = Mathf.Sqrt(Mathf.Max(0f, 1f - cosA * cosA));

            Vector3 prevBend = isLeft ? _lastBendPlaneL : _lastBendPlaneR;
            Vector3 projectedPole = Vector3.ProjectOnPlane(pole - shoulder, dir);
            Vector3 bendPlane = projectedPole;
            if (bendPlane.sqrMagnitude < 1e-4f)
            {
                bendPlane = Vector3.ProjectOnPlane(prevBend, dir);
                if (bendPlane.sqrMagnitude < 1e-4f)
                {
                    Vector3 sideAxis = isLeft ? Vector3.left : Vector3.right;
                    bendPlane = Vector3.ProjectOnPlane(sideAxis, dir);
                    if (bendPlane.sqrMagnitude < 1e-4f) bendPlane = Vector3.down;
                }
            }
            bendPlane.Normalize();
            if (projectedPole.sqrMagnitude < 0.02f && Vector3.Dot(bendPlane, prevBend) < -0.5f)
            {
                bendPlane = -bendPlane;
            }
            if (isLeft) _lastBendPlaneL = bendPlane;
            else _lastBendPlaneR = bendPlane;

            Vector3 elbowPos = shoulder + dir * (UpperArmLength * cosA) + bendPlane * (UpperArmLength * sinA);

            Vector3 upperVec = elbowPos - shoulder;
            upperTr.localPosition = shoulder;
            upperTr.localRotation = SafeLookRotation(upperVec, Vector3.up, -bendPlane);
            upperTr.localScale = Vector3.one;

            Vector3 foreVec = finalWrist - elbowPos;
            Quaternion foreRot = SafeLookRotation(foreVec, Vector3.up, -bendPlane);
            elbowTr.localPosition = elbowPos;
            elbowTr.localRotation = foreRot;
            elbowTr.localScale = Vector3.one;

            wristTr.localPosition = finalWrist;
            wristTr.localRotation = ClampWristRelativeToForearm(foreRot, wristRot);
            (isLeft ? _skinL : _skinR).Bend(Quaternion.Inverse(foreRot) * wristTr.localRotation);
        }

        private static Quaternion SafeLookRotation(Vector3 forward, Vector3 preferredUp, Vector3 fallbackUp)
        {
            if (forward.sqrMagnitude < 1e-6f) forward = Vector3.forward;
            else forward.Normalize();

            Vector3 up = preferredUp;
            if (up.sqrMagnitude < 1e-6f || Mathf.Abs(Vector3.Dot(forward, up.normalized)) > 0.94f)
            {
                up = fallbackUp;
                if (up.sqrMagnitude < 1e-6f || Mathf.Abs(Vector3.Dot(forward, up.normalized)) > 0.94f)
                {
                    up = Mathf.Abs(forward.y) > 0.9f ? Vector3.forward : Vector3.up;
                }
            }
            return Quaternion.LookRotation(forward, up.normalized);
        }

        private static Quaternion ClampWristRelativeToForearm(Quaternion foreRot, Quaternion targetWristRot)
        {
            Quaternion rel = Quaternion.Inverse(foreRot) * targetWristRot;
            Quaternion twist = new Quaternion(0f, 0f, rel.z, rel.w);
            float twistMag = Mathf.Sqrt(twist.z * twist.z + twist.w * twist.w);
            if (twistMag <= 1e-5f) return targetWristRot;

            twist.z /= twistMag;
            twist.w /= twistMag;
            Quaternion swing = rel * Quaternion.Inverse(twist);

            float twistDeg = 2f * Mathf.Atan2(twist.z, twist.w) * Mathf.Rad2Deg;
            if (twistDeg > 180f) twistDeg -= 360f;
            if (twistDeg < -180f) twistDeg += 360f;
            float clampedTwistDeg = Mathf.Clamp(twistDeg, -65f, 65f);

            swing.ToAngleAxis(out float swingDeg, out Vector3 swingAxis);
            if (swingDeg > 180f)
            {
                swingDeg -= 360f;
                swingAxis = -swingAxis;
            }
            if (swingAxis.sqrMagnitude > 1e-5f && Mathf.Abs(swingDeg) > 78f)
            {
                swing = Quaternion.AngleAxis(Mathf.Sign(swingDeg) * 78f, swingAxis.normalized);
            }

            return foreRot * swing * Quaternion.AngleAxis(clampedTwistDeg, Vector3.forward);
        }

        private void ComputeMultiRayClearance(
            Vector3 camPos,
            Quaternion camRot,
            float probeDepth,
            out float centerPullback,
            out float leftTuck,
            out float rightTuck)
        {
            centerPullback = 0f;
            leftTuck = 0f;
            rightTuck = 0f;

            Vector3 fwd = camRot * Vector3.forward;
            float maxCheck = Mathf.Clamp(probeDepth + 0.06f, 0.34f, 0.44f);

            float closestCenter = SphereProbe(camPos, fwd, 0.065f, maxCheck);
            if (closestCenter < maxCheck)
            {
                centerPullback = Mathf.Clamp(maxCheck - closestCenter, 0f, 0.14f);
            }

            Vector3 originL = camPos + camRot * new Vector3(-0.14f, -0.15f, 0.06f);
            float closestL = SphereProbe(originL, fwd, 0.050f, 0.30f);
            if (closestL < 0.30f)
            {
                leftTuck = Mathf.Clamp(0.30f - closestL, 0f, 0.12f);
            }

            Vector3 originR = camPos + camRot * new Vector3(0.14f, -0.15f, 0.06f);
            float closestR = SphereProbe(originR, fwd, 0.050f, 0.30f);
            if (closestR < 0.30f)
            {
                rightTuck = Mathf.Clamp(0.30f - closestR, 0f, 0.12f);
            }
        }

        private bool ShouldIgnoreRigCollision(Collider col, Transform ownerRoot)
        {
            if (col == null || !col.enabled || col.isTrigger) return true;
            if (col == _probeCollider) return true;
            if (ownerRoot != null && (col.transform == ownerRoot || col.transform.IsChildOf(ownerRoot))) return true;
            if (col.GetComponent<ITownBuilding>() != null) return true;
            // Telekinetic gestures never need an exemption for the swinging door.

            string colName = col.name;
            if (colName.IndexOf("PickProxy", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                colName.IndexOf("ClickPick", System.StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return true;
            }
            if (col is BoxCollider &&
                !colName.StartsWith("NavPier_", System.StringComparison.Ordinal) &&
                !colName.StartsWith("CamProxy_", System.StringComparison.Ordinal) &&
                colName.IndexOf("Rail", System.StringComparison.OrdinalIgnoreCase) < 0 &&
                colName.IndexOf("Deck", System.StringComparison.OrdinalIgnoreCase) < 0 &&
                (colName.IndexOf("BrookBridge", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                 col.transform.Find("E_Terrain_BrookBridge") != null) &&
                col.bounds.size.y > 0.30f)
            {
                return true;
            }

            return false;
        }

        private float SphereProbe(Vector3 origin, Vector3 dir, float radius, float maxDist)
        {
            Transform ownerRoot = _owner != null ? _owner.transform : null;

            // Initial overlap detection (catches walls/furniture already overlapping probe origin) + saturation fallback (P0-08)
            int overlapCount = Physics.OverlapSphereNonAlloc(origin, radius * 0.90f, _clearOverlaps, ~0, QueryTriggerInteraction.Ignore);
            Collider[] overlapCols = _clearOverlaps;
            if (overlapCount == _clearOverlaps.Length)
            {
                overlapCols = Physics.OverlapSphere(origin, radius * 0.90f, ~0, QueryTriggerInteraction.Ignore);
                overlapCount = overlapCols.Length;
            }
            for (int i = 0; i < overlapCount; i++)
            {
                if (!ShouldIgnoreRigCollision(overlapCols[i], ownerRoot))
                {
                    return 0f;
                }
            }

            int hits = Physics.SphereCastNonAlloc(origin, radius, dir, _clearHits, maxDist, ~0, QueryTriggerInteraction.Ignore);
            RaycastHit[] hitBuffer = _clearHits;
            if (hits == _clearHits.Length)
            {
                hitBuffer = Physics.SphereCastAll(origin, radius, dir, maxDist, ~0, QueryTriggerInteraction.Ignore);
                hits = hitBuffer.Length;
            }

            float closest = maxDist;
            for (int i = 0; i < hits; i++)
            {
                var h = hitBuffer[i];
                if (ShouldIgnoreRigCollision(h.collider, ownerRoot)) continue;
                if (h.distance < closest) closest = h.distance;
            }
            return closest;
        }

        private static bool IsCenterMasterProp(PropKind kind)
        {
            return kind == PropKind.SoftRoll || kind == PropKind.BreadPeel || kind == PropKind.RollingPin ||
                   kind == PropKind.MilkTeaShaker || kind == PropKind.JamJar ||
                   kind == PropKind.SupplyCrate || kind == PropKind.QuiltedBlanket;
        }

        private static PropKind ResolveCarriedToolProp(TuanziWorkMotionDriver drv)
        {
            if (drv == null) return PropKind.None;
            Transform handR = drv.HandRPropPivot;
            if (handR == null || handR.childCount == 0) return PropKind.None;

            // Only return single-hand paw-attached props during walk/idle (never center-master two-hand tools like BreadPeel/MilkTeaShaker/SupplyCrate, which would float unheld while arms swing).
            for (int i = 0; i < handR.childCount; i++)
            {
                var c = handR.GetChild(i);
                if (c == null || !c.gameObject.activeSelf) continue;
                string n = c.name;
                if (n.Contains("Axe")) return PropKind.AxeHandle;
                if (n.Contains("Pickaxe")) return PropKind.Pickaxe;
                if (n.Contains("Wheat")) return PropKind.SickleWheat;
                if (n.Contains("Mug")) return PropKind.PorcelainTeacup;
                if (n.Contains("Palette") || n.Contains("Brush")) return PropKind.CraftMallet;
                if (n.Contains("Flask") || n.Contains("Blueprint")) return PropKind.QuillNotebook;
                if (n.Contains("Bell")) return PropKind.ServiceBell;
                if (n.Contains("MilkBucket")) return PropKind.MilkPail;
                if (n.Contains("Can")) return PropKind.BerryBasket;
            }
            return PropKind.None;
        }

        private static void ComputeWalkPose(
            TuanziWalkGaitStyle gait,
            float phase,
            bool tired,
            ref Vector3 posL,
            ref Vector3 rotL,
            ref Vector3 posR,
            ref Vector3 rotR)
        {
            float s = Mathf.Sin(phase);
            float c = Mathf.Cos(phase);
            float bounce = Mathf.Abs(s);

            float swingZ = 0.026f;
            float swingY = 0.015f;
            float pitchAmp = 9f;
            float rollAmp = 5f;

            switch (gait)
            {
                case TuanziWalkGaitStyle.BouncyHop:
                    swingZ = 0.024f; swingY = 0.020f; pitchAmp = 11f;
                    break;
                case TuanziWalkGaitStyle.WaddleDuck:
                    swingZ = 0.018f; swingY = 0.014f; rollAmp = 11f;
                    posL.x = -0.195f; posR.x = 0.195f;
                    break;
                case TuanziWalkGaitStyle.BriskHustle:
                    swingZ = 0.030f; swingY = 0.018f; pitchAmp = 14f;
                    posL.y = -0.165f; posR.y = -0.165f;
                    break;
                case TuanziWalkGaitStyle.LeisureStroll:
                    swingZ = 0.020f; swingY = 0.010f; pitchAmp = 7f;
                    break;
                case TuanziWalkGaitStyle.MarchProud:
                    swingZ = 0.028f; swingY = 0.018f; pitchAmp = 12f;
                    posL.y = -0.162f; posR.y = -0.162f;
                    break;
                case TuanziWalkGaitStyle.TiptoeSneak:
                    swingZ = 0.018f; swingY = 0.012f;
                    posL = new Vector3(-0.175f, -0.165f, 0.295f);
                    posR = new Vector3( 0.175f, -0.165f, 0.295f);
                    break;
            }

            if (tired)
            {
                swingZ *= 0.55f;
                posL.y -= 0.016f;
                posR.y -= 0.016f;
            }

            posL += new Vector3(-0.006f * c, swingY * bounce, swingZ * s);
            posR += new Vector3( 0.006f * c, swingY * bounce, -swingZ * s);
            rotL += new Vector3(-pitchAmp * s, 0f, rollAmp * c);
            rotR += new Vector3( pitchAmp * s, 0f, -rollAmp * c);
        }

        private static PropKind ComputeWorkPose(
            TuanziWorkMotionStyle style,
            float t,
            ref Vector3 posL,
            ref Vector3 rotL,
            ref Vector3 posR,
            ref Vector3 rotR,
            ref Vector3 toolPos,
            ref Vector3 toolRot,
            ref float toolFrontExtent,
            ref bool useToolMaster)
        {
            switch (style)
            {
                case TuanziWorkMotionStyle.OvenBake:
                {
                    // Cute chubby telekinetic peel control in foreground of glowing oven with both symmetric paws visible
                    float push = Mathf.Sin(t * 2.1f);
                    float lift = Mathf.Max(0f, Mathf.Cos(t * 2.1f));
                    useToolMaster = true;
                    toolFrontExtent = 0.16f;
                    toolPos = new Vector3(0.0f, -0.142f + 0.015f * lift, 0.292f + 0.020f * push);
                    toolRot = new Vector3(-5f * lift, 0f, 0f);
                    posL = new Vector3(-0.110f, 0.009f, 0.025f);
                    rotL = new Vector3(-12f,  22f, -10f);
                    posR = new Vector3( 0.110f, 0.009f, 0.025f);
                    rotR = new Vector3(-12f, -22f,  10f);
                    return PropKind.BreadPeel;
                }
                case TuanziWorkMotionStyle.KneadBake:
                {
                    // Cute foreground telekinetic dough-rolling wave (never stretches through counters or mixing bowls!)
                    float a = t * 5.6f;
                    float roll = Mathf.Sin(a);
                    float kneadX = Mathf.Cos(a * 0.5f);
                    useToolMaster = true;
                    toolFrontExtent = 0.045f;
                    toolPos = new Vector3(0.014f * kneadX, -0.162f - 0.004f * Mathf.Abs(roll), 0.285f + 0.024f * roll);
                    toolRot = new Vector3(18f * roll, 0f, -3f * kneadX);
                    posL = new Vector3(-0.138f, 0.002f, -0.012f);
                    rotL = new Vector3(-16f, 12f, -8f);
                    posR = new Vector3( 0.138f, 0.002f, -0.012f);
                    rotR = new Vector3(-16f, -12f, 8f);
                    return PropKind.RollingPin;
                }
                case TuanziWorkMotionStyle.CafePour:
                {
                    // Kettle-spout-over-cup-rim solver sized cleanly for chubby stubby mochi arms
                    float pour = 0.5f + 0.5f * Mathf.Sin(t * 2.4f);
                    float swirlX = Mathf.Sin(t * 4.8f);
                    float swirlZ = Mathf.Cos(t * 4.8f);
                    posL = new Vector3(-0.068f, -0.178f + 0.008f * pour, 0.268f);
                    rotL = new Vector3(-8f, 18f, -4f);
                    rotR = new Vector3(-6f, -22f, 26f + 14f * pour);
                    Vector3 cupRim = posL + Quaternion.Euler(rotL) * (PropAnchorLocalL + new Vector3(0f, 0.060f, 0.010f));
                    Vector3 spoutTarget = cupRim + new Vector3(0.010f * swirlX, 0.040f + 0.014f * pour, 0.008f * swirlZ);
                    posR = spoutTarget - Quaternion.Euler(rotR) * (PropAnchorLocalR + new Vector3(-0.095f, 0.072f, 0.065f));
                    return PropKind.CoffeePour;
                }
                case TuanziWorkMotionStyle.ShakeBrew:
                {
                    // Bouncy chest-level bartender shake within stubby arm reach
                    float shake = Mathf.Sin(t * 11.5f);
                    float figX = Mathf.Cos(t * 5.75f);
                    float hop = Mathf.Abs(Mathf.Sin(t * 5.75f));
                    useToolMaster = true;
                    toolFrontExtent = 0.06f;
                    toolPos = new Vector3(0.020f * figX, -0.158f + 0.020f * shake, 0.272f + 0.012f * hop);
                    toolRot = new Vector3(14f * shake, 0f, -10f * figX);
                    posL = new Vector3(-0.105f, 0.002f, -0.014f);
                    rotL = new Vector3(-12f, 30f, -12f);
                    posR = new Vector3( 0.105f, 0.012f, -0.014f);
                    rotR = new Vector3(-12f, -30f, 12f);
                    return PropKind.MilkTeaShaker;
                }
                case TuanziWorkMotionStyle.WokCook:
                {
                    // Spatula-blade-inside-wok-bowl solver sized cleanly for chubby stubby mochi arms
                    float toss = Mathf.Sin(t * 7.2f);
                    float stirCos = Mathf.Cos(t * 5.2f);
                    float stirSin = Mathf.Sin(t * 5.2f);
                    posL = new Vector3(-0.090f, -0.172f + 0.018f * Mathf.Max(0f, toss), 0.258f + 0.014f * toss);
                    rotL = new Vector3(-16f - 8f * toss, 18f, -8f);
                    rotR = new Vector3(-16f - 5f * toss, -52f + 10f * stirCos, 12f);
                    Vector3 wokCenter = posL + Quaternion.Euler(rotL) * (PropAnchorLocalL + new Vector3(0f, 0.012f, 0.135f));
                    Vector3 bladeTarget = wokCenter + new Vector3(0.020f * stirCos, 0.016f + 0.008f * Mathf.Max(0f, toss), 0.018f * stirSin);
                    posR = bladeTarget - Quaternion.Euler(rotR) * (PropAnchorLocalR + new Vector3(0f, 0.010f, 0.125f));
                    return PropKind.WokSpatula;
                }
                case TuanziWorkMotionStyle.HammerStrike:
                {
                    float chop = Mathf.Sin(t * 4.2f);
                    float raise = Mathf.Max(0f, chop);
                    float impact = Mathf.Max(0f, -chop);
                    posL = new Vector3(-0.178f, -0.180f + 0.018f * raise, 0.285f);
                    rotL = new Vector3(-22f, 16f, -10f);
                    posR = new Vector3(0.165f, -0.148f + 0.042f * raise - 0.025f * impact, 0.292f + 0.028f * impact);
                    rotR = new Vector3(-30f * raise + 24f * impact, -16f, 8f);
                    return PropKind.AxeHandle;
                }
                case TuanziWorkMotionStyle.QuarryMine:
                {
                    float swing = Mathf.Sin(t * 4.0f);
                    float raise = Mathf.Max(0f, swing);
                    float strike = Mathf.Max(0f, -swing);
                    posL = new Vector3(-0.175f, -0.175f + 0.024f * raise, 0.285f + 0.018f * strike);
                    rotL = new Vector3(-18f * raise + 16f * strike, 18f, -8f);
                    posR = new Vector3(0.165f, -0.145f + 0.042f * raise - 0.024f * strike, 0.292f + 0.026f * strike);
                    rotR = new Vector3(-32f * raise + 22f * strike, -16f, 8f);
                    return PropKind.Pickaxe;
                }
                case TuanziWorkMotionStyle.HoeHarvest:
                {
                    float sweep = Mathf.Sin(t * 3.8f);
                    posL = new Vector3(-0.175f, -0.168f, 0.290f);
                    rotL = new Vector3(-14f, 18f, -8f);
                    posR = new Vector3(0.155f + 0.040f * sweep, -0.168f, 0.295f + 0.018f * Mathf.Cos(t * 3.8f));
                    rotR = new Vector3(-16f, -18f - 24f * sweep, 12f);
                    return PropKind.SickleWheat;
                }
                case TuanziWorkMotionStyle.OrchardPick:
                {
                    float reach = 0.5f + 0.5f * Mathf.Sin(t * 3.2f);
                    posL = new Vector3(-0.170f, -0.170f, 0.290f);
                    rotL = new Vector3(-12f, 18f, -6f);
                    posR = new Vector3(0.170f, -0.150f + 0.042f * reach, 0.278f + 0.028f * reach);
                    rotR = new Vector3(-10f - 16f * reach, -14f, 8f);
                    return PropKind.BerryBasket;
                }
                case TuanziWorkMotionStyle.RanchTend:
                {
                    float alt = Mathf.Sin(t * 4.8f);
                    float fwd = Mathf.Cos(t * 4.8f);
                    posL = new Vector3(-0.170f, -0.168f + 0.028f * alt, 0.286f + 0.012f * fwd);
                    rotL = new Vector3(-18f - 8f * alt, 16f, -8f);
                    posR = new Vector3( 0.170f, -0.168f - 0.028f * alt, 0.286f - 0.012f * fwd);
                    rotR = new Vector3(-18f + 8f * alt, -16f, 8f);
                    return PropKind.MilkPail;
                }
                case TuanziWorkMotionStyle.CraftPolish:
                {
                    float tap = 0.5f - 0.5f * Mathf.Cos(t * 5.2f);
                    float strike = 1f - tap;
                    posL = new Vector3(-0.145f, -0.172f, 0.292f);
                    rotL = new Vector3(-14f, 22f, -8f);
                    posR = new Vector3(0.150f, -0.162f + 0.045f * tap, 0.292f + 0.018f * strike);
                    rotR = new Vector3(-28f * tap + 18f * strike, -18f, 8f);
                    return PropKind.CraftMallet;
                }
                case TuanziWorkMotionStyle.ResearchObserve:
                {
                    float write = Mathf.Sin(t * 7.0f);
                    float sweep = Mathf.Cos(t * 3.5f);
                    posL = new Vector3(-0.165f, -0.162f, 0.290f);
                    rotL = new Vector3(-12f, 20f, -10f);
                    posR = new Vector3(0.142f + 0.022f * write, -0.155f + 0.015f * sweep, 0.294f + 0.012f * write);
                    rotR = new Vector3(-20f + 10f * write, -16f, 8f);
                    return PropKind.QuillNotebook;
                }
                case TuanziWorkMotionStyle.TelescopePeer:
                {
                    float tune = Mathf.Sin(t * 2.5f);
                    float tuneCos = Mathf.Cos(t * 2.5f);
                    posL = new Vector3(-0.172f, -0.140f + 0.012f * tuneCos, 0.295f);
                    rotL = new Vector3(-14f, 22f, -10f);
                    posR = new Vector3(0.162f + 0.014f * tuneCos, -0.142f + 0.024f * tune, 0.292f + 0.012f * tune);
                    rotR = new Vector3(-14f + 6f * tuneCos, -18f, 18f * tune);
                    return PropKind.BrassFocusRing;
                }
                case TuanziWorkMotionStyle.ClerkWave:
                {
                    float wave = Mathf.Sin(t * 5.6f);
                    posL = new Vector3(-0.185f + 0.022f * wave, -0.135f + 0.024f * Mathf.Abs(wave), 0.285f);
                    rotL = new Vector3(-12f, 14f, -14f * wave);
                    posR = new Vector3(0.170f, -0.165f + 0.018f * Mathf.Abs(Mathf.Cos(t * 4.5f)), 0.290f);
                    rotR = new Vector3(-16f, -16f, 10f * Mathf.Sin(t * 4.5f));
                    return PropKind.ServiceBell;
                }
                case TuanziWorkMotionStyle.ShopShelfSort:
                {
                    float sortX = Mathf.Sin(t * 2.8f);
                    float reach = 0.5f + 0.5f * Mathf.Cos(t * 2.8f);
                    useToolMaster = true;
                    toolFrontExtent = 0.07f;
                    toolPos = new Vector3(0.024f * sortX, -0.160f + 0.020f * reach, 0.275f + 0.015f * reach);
                    toolRot = new Vector3(-5f * reach, 6f * sortX, -4f * sortX);
                    posL = new Vector3(-0.105f, 0.004f, -0.016f);
                    rotL = new Vector3(-12f, 30f, -8f);
                    posR = new Vector3( 0.105f, 0.004f, -0.016f);
                    rotR = new Vector3(-12f, -30f, 8f);
                    return PropKind.JamJar;
                }
                case TuanziWorkMotionStyle.WarehouseCarry:
                {
                    float sway = Mathf.Sin(t * 2.6f);
                    float bob = Mathf.Abs(sway);
                    useToolMaster = true;
                    toolFrontExtent = 0.10f;
                    toolPos = new Vector3(0.020f * sway, -0.162f + 0.018f * bob, 0.286f);
                    toolRot = new Vector3(0f, 0f, -5f * sway);
                    posL = new Vector3(-0.118f, -0.004f, -0.018f);
                    rotL = new Vector3(-14f, 26f, -6f);
                    posR = new Vector3( 0.118f, -0.004f, -0.018f);
                    rotR = new Vector3(-14f, -26f, 6f);
                    return PropKind.SupplyCrate;
                }
                case TuanziWorkMotionStyle.ArcadeOperate:
                {
                    float wiggle = Mathf.Sin(t * 8.0f);
                    float slap = Mathf.Max(0f, Mathf.Sin(t * 3.5f));
                    posL = new Vector3(-0.155f + 0.016f * wiggle, -0.168f, 0.295f);
                    rotL = new Vector3(-16f, 12f, -9f * wiggle);
                    posR = new Vector3(0.160f, -0.160f + 0.028f * slap, 0.295f);
                    rotR = new Vector3(-8f - 18f * slap, -14f, 6f);
                    return PropKind.JoystickSlap;
                }
                case TuanziWorkMotionStyle.EatSnack:
                {
                    float bite = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(1f - Mathf.Abs(Mathf.Repeat(t, 1.2f) / 1.2f - 0.32f) * 3.2f));
                    useToolMaster = true;
                    toolFrontExtent = 0.06f;
                    toolPos = new Vector3(0, -0.158f + 0.064f * bite, 0.28f - 0.084f * bite);
                    toolRot = new Vector3(-14f * bite, 0, 0);
                    posL = new Vector3(-0.096f, -0.016f, 0);
                    posR = new Vector3(0.096f, -0.016f, 0);
                    rotL = new Vector3(-12, 20, -8);
                    rotR = new Vector3(-12, -20, 8);
                    return PropKind.SoftRoll;
                }
                case TuanziWorkMotionStyle.CottageLounge:
                {
                    float sip = 0.5f + 0.5f * Mathf.Sin(t * 1.8f);
                    posL = new Vector3(-0.175f, -0.180f, 0.285f);
                    rotL = new Vector3(-18f, 16f, -10f);
                    posR = new Vector3(0.170f - 0.036f * sip, -0.168f + 0.036f * sip, 0.295f - 0.024f * sip);
                    rotR = new Vector3(-4f + 12f * sip, -16f - 6f * sip, 5f + 4f * sip);
                    return PropKind.PorcelainTeacup;
                }
                case TuanziWorkMotionStyle.CozySleepBed:
                {
                    float breathe = Mathf.Sin(t * 1.6f);
                    float nestle = Mathf.Cos(t * 1.6f);
                    useToolMaster = true;
                    toolFrontExtent = 0.15f;
                    toolPos = new Vector3(0.008f * nestle, -0.195f + 0.012f * breathe, 0.285f + 0.005f * breathe);
                    toolRot = new Vector3(10f - 2.5f * breathe, 0f, 2.0f * nestle);
                    posL = new Vector3(-0.165f, 0.022f, -0.020f);
                    rotL = new Vector3(-22f, 16f, -12f);
                    posR = new Vector3( 0.165f, 0.022f, -0.020f);
                    rotR = new Vector3(-22f, -16f, 12f);
                    return PropKind.QuiltedBlanket;
                }
                case TuanziWorkMotionStyle.CheerPlay:
                default:
                {
                    float wave = Mathf.Sin(t * 4.8f);
                    posL = new Vector3(-0.192f, -0.138f + 0.032f * Mathf.Abs(wave), 0.285f);
                    rotL = new Vector3(-8f, 14f, -16f * wave);
                    posR = new Vector3( 0.192f, -0.138f + 0.032f * Mathf.Abs(Mathf.Cos(t * 4.8f)), 0.285f);
                    rotR = new Vector3(-8f, -14f, 16f * wave);
                    return PropKind.None;
                }
            }
        }

        private static bool HasLeftCompanionProp(PropKind kind)
        {
            return kind == PropKind.CoffeePour || kind == PropKind.WokSpatula || kind == PropKind.SickleWheat ||
                   kind == PropKind.BerryBasket || kind == PropKind.QuillNotebook;
        }

        private void ApplyPropKind(PropKind kind, float dt)
        {
            bool changed = _activePropKind != kind;
            if (changed)
            {
                _activePropKind = kind;

                _propRendererL.enabled = false;
                _propRendererR.enabled = false;
                _propRendererCenter.enabled = false;

                if (kind == PropKind.None)
                {
                    _propRevealScale = 1f;
                }
                else
                {
                    _propRevealScale = dt > 0f ? Mathf.Min(1f, dt * 5.5f) : 1f;
                    bool centerProp = IsCenterMasterProp(kind);
                    bool leftAlso = HasLeftCompanionProp(kind);

                    if (centerProp)
                    {
                        _propFilterCenter.sharedMesh = GetOrBuildPropMesh(kind);
                        _propRendererCenter.enabled = _propFilterCenter.sharedMesh != null;
                    }
                    else
                    {
                        _propFilterR.sharedMesh = GetOrBuildPropMesh(kind);
                        _propRendererR.enabled = _propFilterR.sharedMesh != null;
                        if (leftAlso)
                        {
                            _propFilterL.sharedMesh = GetOrBuildLeftCompanionMesh(kind);
                            _propRendererL.enabled = _propFilterL.sharedMesh != null;
                        }
                    }
                }
            }
            else if (kind != PropKind.None)
            {
                _propRevealScale = dt > 0f ? Mathf.MoveTowards(_propRevealScale, 1f, dt * 5.5f) : 1f;
            }

            Vector3 revealVec = Vector3.one * _propRevealScale;
            if (_propFilterCenter != null) _propFilterCenter.transform.localScale = revealVec;
            if (_propFilterR != null) _propFilterR.transform.localScale = revealVec;
            if (_propFilterL != null) _propFilterL.transform.localScale = revealVec;
        }

        private void UpdateMagicSparkle(
            Vector3 camPos,
            Quaternion camRot,
            TuanziWorkMotionDriver drv,
            bool pushWithLeft,
            float doorContactWeight,
            float dt)
        {
            if (_magicSparkle == null || _magicRenderer == null) return;
            if (drv != null && drv.IsWorkingMotionActive && !drv.IsDoorOpening &&
                (_activePropKind == PropKind.BreadPeel || _activePropKind == PropKind.RollingPin))
            {
                _magicSpinPhase += Mathf.Max(0f, dt) * 2.8f;
                bool peel = _activePropKind == PropKind.BreadPeel;
                float bob = Mathf.Sin(_magicSpinPhase * 1.7f);
                // Float just over the left grip, clear of the loaf, HUD and tool surface.
                _magicSparkle.localPosition = _propAnchorCenter.localPosition +
                    new Vector3(peel ? -0.058f : -0.086f, (peel ? 0.056f : 0.068f) + 0.006f * bob, -0.005f);
                _magicSparkle.localRotation = Quaternion.Euler(0f, 0f, 16f * bob);
                _magicSparkle.localScale = Vector3.one * (_propRevealScale * (0.35f + 0.045f * bob));
                _magicRenderer.enabled = true;
                return;
            }

            bool show = drv != null && drv.IsDoorOpening && drv.HasDoorHandleWorldPos &&
                        doorContactWeight > 0.05f &&
                        _lastDoorHandToHandleDistance <= DoorHandContactMaxDistance + 0.08f;
            if (!show)
            {
                _magicRenderer.enabled = false;
                return;
            }

            Transform paw = pushWithLeft ? _wristL : _wristR;
            Vector3 pawTip = paw != null ? paw.TransformPoint(DoorPawTipLocal) : camPos + camRot * new Vector3(0f, -0.10f, 0.30f);
            Vector3 handleWorld = drv.DoorHandleWorldPos;
            Vector3 toHandle = handleWorld - pawTip;
            float dist = toHandle.magnitude;
            Vector3 sparklePos = Vector3.Lerp(pawTip, handleWorld, 0.44f);

            // Keep sparkle cleanly in the open air between paw and doorknob so it never overlaps the knob.
            if (dist > 0.11f)
            {
                Vector3 backFromHandle = -toHandle / dist;
                float minStandOff = Mathf.Min(0.095f, dist * 0.55f);
                if (Vector3.Distance(sparklePos, handleWorld) < minStandOff)
                {
                    sparklePos = handleWorld + backFromHandle * minStandOff;
                }
            }

            _magicSpinPhase += Mathf.Max(0f, dt) * 2.8f;
            float pulse = 0.88f + 0.12f * Mathf.Sin(_magicSpinPhase * 2.4f);
            float scale = Mathf.SmoothStep(0f, 1f, doorContactWeight) * pulse;
            _magicSparkle.position = sparklePos;
            _magicSparkle.rotation = camRot * Quaternion.Euler(0f, 0f, _magicSpinPhase * 28f);
            _magicSparkle.localScale = Vector3.one * scale;
            _magicRenderer.enabled = true;
        }

        private static Transform CreatePart(string name, Transform parent, Mesh mesh, Material mat, out MeshFilter mfOut, out MeshRenderer mrOut)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.enabled = mesh != null;
            mfOut = mf;
            mrOut = mr;
            return go.transform;
        }

        private static void EnsureSharedAssets()
        {
            if (s_pawMat == null)
            {
                Shader lit = Shader.Find("TuanTuanTown/SoftToonLit") ?? Shader.Find("Universal Render Pipeline/Lit");
                s_pawMat = new Material(lit) { name = "M_FP_MochiPaw", hideFlags = HideFlags.DontSave };
                s_pawMat.SetColor(BaseColorId, Color.white);
                s_pawMat.SetColor("_ShadowColor", new Color(0.84f, 0.87f, 0.94f, 1f));
                s_pawMat.SetFloat("_RimIntensity", 0.22f);
                s_pawMat.SetFloat("_AmbientLift", 0.28f);
            }

            if (s_paletteTex == null)
            {
                s_paletteTex = BuildPack4PaletteTexture();
            }

            if (s_propMat == null)
            {
                Shader lit = Shader.Find("TuanTuanTown/SoftToonLit") ?? Shader.Find("Universal Render Pipeline/Lit");
                s_propMat = new Material(lit) { name = "M_FP_ToolProp", hideFlags = HideFlags.DontSave };
                s_propMat.SetTexture("_BaseMap", s_paletteTex);
                s_propMat.SetColor(BaseColorId, Color.white);
                s_propMat.SetFloat("_AmbientLift", 0.24f);
            }

            if (s_magicMat == null)
            {
                Shader unlit = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("TuanTuanTown/SoftToonLit") ?? Shader.Find("Unlit/Color");
                s_magicMat = new Material(unlit) { name = "M_FP_MagicSparkle", hideFlags = HideFlags.DontSave };
                s_magicMat.SetColor(BaseColorId, new Color(1.0f, 0.96f, 0.72f, 1f));
                s_magicMat.SetColor(ColorId, new Color(1.0f, 0.96f, 0.72f, 1f));
            }

            if (s_upperArmMesh == null) s_upperArmMesh = BuildUpperArmMesh();
            if (s_magicMesh == null) s_magicMesh = BuildMagicSparkleMesh();
        }

        private static Texture2D BuildPack4PaletteTexture()
        {
            string[] hexes =
            {
                "#D8A366", "#E7BE83", "#9E633D", "#643D28", "#C9814E", "#F2E2C4", "#DFC496", "#765037",
                "#C8BEB0", "#7E848E", "#C96A4C", "#9E4A35", "#424752", "#A9B4C2", "#E4B44B", "#C97848",
                "#FAF3E3", "#D98E3E", "#EBB15B", "#593725", "#D8A878", "#EC6D7E", "#8FBE73", "#F8DC6E",
                "#EE8575", "#7FB8DC", "#B59CD8", "#84CCB5", "#F6F1E6", "#B8535B", "#E3B548", "#52739A",
                "#68B359", "#3F7E44", "#7B563A", "#E8C152", "#F7A8BE", "#FBE274", "#5BE0EA", "#B87CF2",
                "#FF7E2B", "#FFE38C", "#82F5FF", "#FFA1C2", "#EDF7FF", "#FFF6D4"
            };

            var pixels = new Color32[64];
            for (int i = 0; i < 64; i++) pixels[i] = new Color32(255, 255, 255, 255);
            for (int idx = 0; idx < hexes.Length; idx++)
            {
                if (ColorUtility.TryParseHtmlString(hexes[idx], out var c))
                {
                    int row = idx >> 3;
                    int col = idx & 7;
                    pixels[(7 - row) * 8 + col] = c;
                }
            }

            var tex = new Texture2D(8, 8, TextureFormat.RGBA32, false)
            {
                name = "T_FP_Palette",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.DontSave
            };
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            return tex;
        }

        private static Mesh BuildUpperArmMesh()
        {
            // Plump chubby mochi stub upper arm with overlapping rounded ends so joints look seamless (zero Slenderman sticks)
            var d = new SimpleMeshBuilder();
            const int rings = 10;
            const int segs = 20;
            var centers = new Vector3[rings];
            var radii = new Vector2[rings];
            for (int r = 0; r < rings; r++)
            {
                float t = r / (float)(rings - 1);
                float z = Mathf.Lerp(-0.020f, UpperArmLength + 0.022f, t);
                float swell = Mathf.Sin(t * Mathf.PI) * 0.0045f;
                centers[r] = new Vector3(0f, 0f, z);
                float rad = Mathf.Lerp(0.044f, 0.041f, t) + swell;
                radii[r] = new Vector2(rad, rad * 0.96f);
            }
            d.AddSmoothMochiLoft(centers, radii, null, null, 1f, segs, swatch: -1);
            return d.ToMesh("Mesh_FP_UpperArm");
        }

        // A single watertight loft, skinned in elbow space. The wrist stays a rigid IK
        // socket for tools. No internal caps, coincident faces or split normals at the joint.
        private sealed class MochiSleeve
        {
            public readonly Mesh Surface;
            private readonly Vector3[] _rest, _posed;
            private const int Sides = 24;
            private const int Rings = 31;

            public MochiSleeve(bool left)
            {
                var centers = new Vector3[Rings];
                var radii = new Vector2[Rings];
                var thumbs = new float[Rings];
                var pads = new float[Rings];
                for (int r = 0; r < Rings; ++r)
                {
                    float z = Mathf.Lerp(-0.022f, ForearmLength + 0.056f, r / (Rings - 1f));
                    float d = z - ForearmLength;
                    float palm = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.046f, 0.016f, d));
                    float tip = Mathf.Clamp01((d - 0.016f) / 0.041f);
                    float radius = Mathf.Lerp(0.041f, 0.046f, palm) * Mathf.Sqrt(1f - tip * tip);
                    centers[r] = new Vector3(0f, 0.004f * palm, z);
                    radii[r] = new Vector2(radius, radius * 0.92f);
                    float thumb = Mathf.Clamp01(1f - Mathf.Abs(d - 0.016f) / 0.030f);
                    thumbs[r] = 0.012f * Mathf.SmoothStep(0f, 1f, thumb);
                    pads[r] = 0.004f * thumb;
                }
                var builder = new SimpleMeshBuilder();
                builder.AddSmoothMochiLoft(centers, radii, thumbs, pads, left ? 1f : -1f, Sides, -1);
                Surface = builder.ToMesh(left ? "FP_MochiSleeve_L" : "FP_MochiSleeve_R");
                Surface.MarkDynamic();
                _rest = Surface.vertices;
                _posed = new Vector3[_rest.Length];
            }

            public void Bend(Quaternion relative)
            {
                Vector3 pivot = Vector3.forward * ForearmLength;
                // Blend over a full palm width so even a bent wrist has a round silhouette.
                for (int r = 0; r < Rings; ++r)
                {
                    int start = r * Sides;
                    float weight = Mathf.SmoothStep(0f, 1f,
                        Mathf.InverseLerp(-0.070f, 0.050f, _rest[start].z - pivot.z));
                    Quaternion rotation = Quaternion.Slerp(Quaternion.identity, relative, weight);
                    for (int i = start; i < start + Sides; ++i)
                        _posed[i] = pivot + rotation * (_rest[i] - pivot);
                }
                int cap = Rings * Sides;
                _posed[cap] = _rest[cap];
                _posed[cap + 1] = pivot + relative * (_rest[cap + 1] - pivot);
                Surface.vertices = _posed;
                Surface.RecalculateNormals();
                Surface.RecalculateBounds();
            }

            public void Dispose()
            {
                if (Surface == null) return;
                if (Application.isPlaying) Object.Destroy(Surface);
                else Object.DestroyImmediate(Surface);
            }
        }

        private static Mesh BuildMagicSparkleMesh()
        {
            // Crisp kawaii 4-point star (✦) + 2 tiny flanking diamond mini-stars in the camera plane
            var d = new SimpleMeshBuilder();
            d.AddDiamondStar(Vector3.zero, 0.028f, 0.0065f, 0.0045f);
            d.AddDiamondStar(new Vector3(0.036f, 0.024f, 0f), 0.013f, 0.0036f, 0.0028f);
            d.AddDiamondStar(new Vector3(-0.032f, -0.020f, 0f), 0.011f, 0.0032f, 0.0025f);
            return d.ToMesh("Mesh_FP_MagicSparkle");
        }

        private static Mesh GetOrBuildPropMesh(PropKind kind)
        {
            if (s_propMeshes.TryGetValue(kind, out var cached) && cached != null) return cached;
            var d = new SimpleMeshBuilder();
            switch (kind)
            {
                case PropKind.SoftRoll:
                    d.AddSphere(Vector3.zero, 0.064f, 18, 12, new Vector3(1.32f, 0.77f, 0.94f), 17);
                    for (int i = -1; i <= 1; i++)
                        d.AddBox(new Vector3(i * 0.028f, 0.048f - Mathf.Abs(i) * 0.003f, 0f),
                            new Vector3(0.009f, 0.005f, 0.038f), Quaternion.Euler(0f, 22f, 0f), 16);
                    break;
                case PropKind.BreadPeel:
                    // RPG bread peel: handle spans z=-0.20..+0.055 (rear grip z=-0.105, front grip z=+0.005), beveled blade & golden sourdough loaf
                    d.AddCapsule(new Vector3(0f, 0f, -0.20f), new Vector3(0f, 0.008f, 0.058f), 0.0135f, 0.0135f, 12, 2);
                    d.AddBox(new Vector3(0f, 0.011f, 0.068f), new Vector3(0.075f, 0.013f, 0.036f), Quaternion.identity, 1);
                    d.AddBox(new Vector3(0f, 0.012f, 0.130f), new Vector3(0.148f, 0.012f, 0.142f), Quaternion.identity, 1);
                    d.AddSphere(new Vector3(0f, 0.048f, 0.130f), 0.048f, 14, 9, new Vector3(1.12f, 0.66f, 1.32f), 17);
                    // Flour-dusted crust scoring accent
                    d.AddBox(new Vector3(0f, 0.078f, 0.125f), new Vector3(0.052f, 0.005f, 0.014f), Quaternion.Euler(0f, 18f, 0f), 16);
                    break;
                case PropKind.RollingPin:
                    d.AddCapsule(new Vector3(-0.17f, 0f, 0f), new Vector3(0.17f, 0f, 0f), 0.012f, 0.012f, 8, 2);
                    d.AddCapsule(new Vector3(-0.09f, 0f, 0f), new Vector3(0.09f, 0f, 0f), 0.026f, 0.026f, 12, 1);
                    break;
                case PropKind.CoffeePour:
                    d.AddCapsule(new Vector3(0f, -0.02f, 0.02f), new Vector3(0f, 0.065f, 0.02f), 0.044f, 0.034f, 12, 15);
                    d.AddCapsule(new Vector3(-0.038f, 0.02f, 0.04f), new Vector3(-0.095f, 0.072f, 0.065f), 0.007f, 0.004f, 8, 15);
                    d.AddBox(new Vector3(0.044f, 0.026f, 0.01f), new Vector3(0.012f, 0.05f, 0.022f), Quaternion.identity, 3);
                    break;
                case PropKind.MilkTeaShaker:
                    d.AddCapsule(new Vector3(0f, -0.045f, 0f), new Vector3(0f, 0.048f, 0f), 0.032f, 0.040f, 12, 13);
                    d.AddCapsule(new Vector3(0f, 0.048f, 0f), new Vector3(0f, 0.086f, 0f), 0.040f, 0.020f, 12, 21);
                    d.AddSphere(new Vector3(0f, 0.094f, 0f), 0.016f, 10, 7, Vector3.one, 14);
                    break;
                case PropKind.WokSpatula:
                    d.AddCapsule(new Vector3(0f, -0.015f, -0.03f), new Vector3(0f, 0.01f, 0.09f), 0.010f, 0.010f, 8, 2);
                    d.AddBox(new Vector3(0f, 0.01f, 0.125f), new Vector3(0.042f, 0.008f, 0.060f), Quaternion.identity, 13);
                    break;
                case PropKind.AxeHandle:
                    d.AddCapsule(new Vector3(0f, -0.05f, 0f), new Vector3(0f, 0.13f, 0.03f), 0.013f, 0.012f, 8, 0);
                    d.AddBox(new Vector3(0f, 0.11f, 0.055f), new Vector3(0.022f, 0.070f, 0.090f), Quaternion.identity, 13);
                    break;
                case PropKind.Pickaxe:
                    d.AddCapsule(new Vector3(0f, -0.05f, 0f), new Vector3(0f, 0.12f, 0.03f), 0.013f, 0.012f, 8, 2);
                    d.AddCapsule(new Vector3(-0.08f, 0.105f, 0.045f), new Vector3(0.08f, 0.105f, 0.045f), 0.011f, 0.011f, 8, 12);
                    break;
                case PropKind.SickleWheat:
                    d.AddCapsule(new Vector3(0f, -0.025f, 0f), new Vector3(0f, 0.048f, 0f), 0.011f, 0.011f, 8, 2);
                    d.AddCapsule(new Vector3(0f, 0.048f, 0f), new Vector3(-0.055f, 0.095f, 0.055f), 0.013f, 0.004f, 8, 13);
                    break;
                case PropKind.BerryBasket:
                    d.AddSphere(new Vector3(0f, 0.028f, 0.035f), 0.030f, 10, 8, new Vector3(0.95f, 1.15f, 0.95f), 21);
                    d.AddSphere(new Vector3(0f, 0.060f, 0.035f), 0.013f, 8, 5, new Vector3(1.2f, 0.45f, 1.2f), 32);
                    break;
                case PropKind.MilkPail:
                    d.AddCapsule(new Vector3(0f, -0.045f, 0.025f), new Vector3(0f, 0.048f, 0.025f), 0.040f, 0.044f, 12, 13);
                    d.AddCapsule(new Vector3(-0.044f, 0.048f, 0.025f), new Vector3(0.044f, 0.048f, 0.025f), 0.005f, 0.005f, 6, 14);
                    break;
                case PropKind.CraftMallet:
                    d.AddCapsule(new Vector3(0f, -0.045f, 0f), new Vector3(0f, 0.085f, 0.02f), 0.012f, 0.012f, 8, 0);
                    d.AddBox(new Vector3(0f, 0.095f, 0.03f), new Vector3(0.045f, 0.048f, 0.085f), Quaternion.identity, 3);
                    break;
                case PropKind.QuillNotebook:
                    d.AddCapsule(new Vector3(0f, -0.015f, 0f), new Vector3(-0.02f, 0.105f, 0.045f), 0.005f, 0.011f, 8, 28);
                    break;
                case PropKind.BrassFocusRing:
                    d.AddCapsule(new Vector3(0f, 0f, -0.02f), new Vector3(0f, 0.018f, 0.055f), 0.028f, 0.034f, 12, 14);
                    break;
                case PropKind.ServiceBell:
                    d.AddBox(new Vector3(0f, 0.008f, 0.025f), new Vector3(0.070f, 0.014f, 0.070f), Quaternion.identity, 3);
                    d.AddSphere(new Vector3(0f, 0.026f, 0.025f), 0.034f, 12, 8, new Vector3(1f, 0.85f, 1f), 14);
                    break;
                case PropKind.JamJar:
                    d.AddCapsule(new Vector3(0f, -0.032f, 0f), new Vector3(0f, 0.038f, 0f), 0.036f, 0.036f, 12, 21);
                    d.AddCapsule(new Vector3(0f, 0.040f, 0f), new Vector3(0f, 0.056f, 0f), 0.040f, 0.038f, 12, 28);
                    break;
                case PropKind.SupplyCrate:
                    d.AddBox(new Vector3(0f, 0.01f, 0f), new Vector3(0.17f, 0.11f, 0.13f), Quaternion.identity, 0);
                    d.AddBox(new Vector3(0f, 0.01f, 0f), new Vector3(0.176f, 0.024f, 0.136f), Quaternion.identity, 3);
                    break;
                case PropKind.JoystickSlap:
                    d.AddSphere(new Vector3(0f, 0.022f, 0.035f), 0.024f, 10, 8, Vector3.one, 21);
                    break;
                case PropKind.PorcelainTeacup:
                {
                    // Proper hollowed lathe porcelain cup + recessed amber tea surface + concave saucer seated flush on upturned palm (P1-06)
                    Vector3 cupCenter = new Vector3(0f, 0.008f, 0.006f);
                    // 1. Concave porcelain saucer seated directly on palm top (y=0.008..0.021m relative to _propAnchorR)
                    d.AddLathedSurface(cupCenter, new[]
                    {
                        0.026f, 0.000f,  // saucer foot ring resting solidly on palm pad
                        0.036f, 0.002f,  // lower saucer curve
                        0.054f, 0.009f,  // outer flared rim
                        0.055f, 0.012f,  // rolled rim lip
                        0.051f, 0.013f,  // inner rim crest
                        0.028f, 0.007f,  // concave saucer slope
                        0.021f, 0.006f   // recessed cup seat well
                    }, 20, swatch: 28, capBottom: true, capTop: true);

                    // 2. Hollowed celadon porcelain teacup (outer wall up to rim, rolled lip, then inner cavity wall descending inside!)
                    d.AddLathedSurface(cupCenter, new[]
                    {
                        0.020f, 0.006f,  // cup foot seated firmly inside saucer well
                        0.023f, 0.012f,  // lower belly
                        0.030f, 0.026f,  // mid belly
                        0.034f, 0.042f,  // upper wall
                        0.036f, 0.051f,  // outer rim lip
                        0.034f, 0.053f,  // top rim crest
                        0.0315f, 0.051f, // inner rim bevel
                        0.0295f, 0.038f, // inner upper cavity wall
                        0.025f, 0.022f,  // inner lower cavity wall
                        0.018f, 0.013f   // inner cup floor
                    }, 20, swatch: 27, capBottom: true, capTop: true);

                    // 3. Recessed warm amber honey tea liquid disc seated 9mm below the cup rim (zero flat green lid!)
                    d.AddDisc(cupCenter + new Vector3(0f, 0.0425f, 0f), 0.0295f, 18, swatch: 18);
                    d.AddDisc(cupCenter + new Vector3(0.006f, 0.0432f, 0.004f), 0.010f, 12, swatch: 45);

                    // 4. Curved 3-segment porcelain C-handle anchored solidly into outer cup wall
                    d.AddCapsule(cupCenter + new Vector3(-0.030f, 0.044f, 0f), cupCenter + new Vector3(-0.045f, 0.041f, 0f), 0.0042f, 0.0038f, 8, 28);
                    d.AddCapsule(cupCenter + new Vector3(-0.045f, 0.041f, 0f), cupCenter + new Vector3(-0.044f, 0.024f, 0f), 0.0038f, 0.0038f, 8, 28);
                    d.AddCapsule(cupCenter + new Vector3(-0.044f, 0.024f, 0f), cupCenter + new Vector3(-0.026f, 0.021f, 0f), 0.0038f, 0.0042f, 8, 28);
                    break;
                }
                case PropKind.QuiltedBlanket:
                    d.AddBox(new Vector3(0f, -0.02f, 0.04f), new Vector3(0.56f, 0.06f, 0.24f), Quaternion.Euler(14f, 0f, 0f), 24);
                    d.AddBox(new Vector3(0f, 0.012f, -0.04f), new Vector3(0.58f, 0.03f, 0.07f), Quaternion.Euler(14f, 0f, 0f), 28);
                    break;
            }

            var mesh = d.ToMesh($"Mesh_FP_Prop_{kind}");
            s_propMeshes[kind] = mesh;
            return mesh;
        }

        private static Mesh GetOrBuildLeftCompanionMesh(PropKind kind)
        {
            if (s_leftPropMeshes.TryGetValue(kind, out var cached) && cached != null) return cached;
            var d = new SimpleMeshBuilder();
            switch (kind)
            {
                case PropKind.CoffeePour:
                    d.AddCapsule(new Vector3(0f, 0.016f, 0.01f), new Vector3(0f, 0.060f, 0.01f), 0.030f, 0.038f, 12, 28);
                    break;
                case PropKind.WokSpatula:
                    d.AddCapsule(new Vector3(0f, 0f, -0.02f), new Vector3(0f, 0.01f, 0.085f), 0.013f, 0.013f, 8, 12);
                    d.AddCapsule(new Vector3(0f, -0.008f, 0.135f), new Vector3(0f, 0.024f, 0.135f), 0.072f, 0.090f, 14, 12);
                    break;
                case PropKind.SickleWheat:
                    d.AddCapsule(new Vector3(0f, -0.025f, 0.02f), new Vector3(0f, 0.075f, 0.045f), 0.024f, 0.035f, 10, 35);
                    break;
                case PropKind.BerryBasket:
                    d.AddCapsule(new Vector3(0f, -0.015f, 0.025f), new Vector3(0f, 0.042f, 0.025f), 0.045f, 0.055f, 12, 0);
                    d.AddSphere(new Vector3(0f, 0.046f, 0.025f), 0.038f, 10, 6, new Vector3(1.0f, 0.55f, 1.0f), 21);
                    break;
                case PropKind.QuillNotebook:
                    d.AddBox(new Vector3(0f, 0.015f, 0.035f), new Vector3(0.105f, 0.016f, 0.135f), Quaternion.Euler(14f, 0f, 0f), 3);
                    d.AddBox(new Vector3(0f, 0.025f, 0.035f), new Vector3(0.092f, 0.009f, 0.120f), Quaternion.Euler(14f, 0f, 0f), 16);
                    break;
            }
            var mesh = d.ToMesh($"Mesh_FP_PropLeft_{kind}");
            s_leftPropMeshes[kind] = mesh;
            return mesh;
        }

        private sealed class SimpleMeshBuilder
        {
            private readonly List<Vector3> _v = new List<Vector3>(256);
            private readonly List<Vector3> _n = new List<Vector3>(256);
            private readonly List<Vector2> _uv = new List<Vector2>(256);
            private readonly List<int> _t = new List<int>(512);

            private static Vector2 SwatchUV(int swatch)
            {
                if (swatch < 0) return new Vector2(0.5f, 0.5f);
                int idx = Mathf.Clamp(swatch, 0, 63);
                return new Vector2(((idx & 7) + 0.5f) / 8f, 1f - ((idx >> 3) + 0.5f) / 8f);
            }

            private void AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 uv)
            {
                Vector3 n = Vector3.Cross(b - a, c - a);
                if (n.sqrMagnitude < 1e-10f) return;
                n.Normalize();
                int s = _v.Count;
                _v.Add(a); _v.Add(b); _v.Add(c); _v.Add(d);
                _n.Add(n); _n.Add(n); _n.Add(n); _n.Add(n);
                _uv.Add(uv); _uv.Add(uv); _uv.Add(uv); _uv.Add(uv);
                _t.Add(s); _t.Add(s + 1); _t.Add(s + 2);
                _t.Add(s); _t.Add(s + 2); _t.Add(s + 3);
            }

            private void AddTri(Vector3 a, Vector3 b, Vector3 c, Vector2 uv)
            {
                Vector3 n = Vector3.Cross(b - a, c - a);
                if (n.sqrMagnitude < 1e-10f) return;
                n.Normalize();
                int s = _v.Count;
                _v.Add(a); _v.Add(b); _v.Add(c);
                _n.Add(n); _n.Add(n); _n.Add(n);
                _uv.Add(uv); _uv.Add(uv); _uv.Add(uv);
                _t.Add(s); _t.Add(s + 1); _t.Add(s + 2);
            }

            public void AddBox(Vector3 center, Vector3 size, Quaternion rot, int swatch)
            {
                Vector2 uv = SwatchUV(swatch);
                Vector3 h = size * 0.5f;
                Vector3[] p =
                {
                    new Vector3(-h.x, -h.y, -h.z), new Vector3( h.x, -h.y, -h.z),
                    new Vector3( h.x,  h.y, -h.z), new Vector3(-h.x,  h.y, -h.z),
                    new Vector3(-h.x, -h.y,  h.z), new Vector3( h.x, -h.y,  h.z),
                    new Vector3( h.x,  h.y,  h.z), new Vector3(-h.x,  h.y,  h.z)
                };
                for (int i = 0; i < 8; i++) p[i] = center + rot * p[i];
                AddQuad(p[0], p[3], p[2], p[1], uv);
                AddQuad(p[5], p[6], p[7], p[4], uv);
                AddQuad(p[4], p[7], p[3], p[0], uv);
                AddQuad(p[1], p[2], p[6], p[5], uv);
                AddQuad(p[3], p[7], p[6], p[2], uv);
                AddQuad(p[4], p[0], p[1], p[5], uv);
            }

            public void AddCapsule(Vector3 p0, Vector3 p1, float r0, float r1, int segs, int swatch)
            {
                Vector3 axis = p1 - p0;
                float len = axis.magnitude;
                if (len < 1e-4f) return;
                axis /= len;
                Vector3 refUp = Mathf.Abs(Vector3.Dot(axis, Vector3.up)) > 0.92f ? Vector3.right : Vector3.up;
                Vector3 u = Vector3.Cross(refUp, axis).normalized;
                Vector3 v = Vector3.Cross(axis, u).normalized;
                Vector2 uv = SwatchUV(swatch);
                int s = Mathf.Max(6, segs);
                for (int i = 0; i < s; i++)
                {
                    float a0 = i * Mathf.PI * 2f / s;
                    float a1 = (i + 1) * Mathf.PI * 2f / s;
                    Vector3 d0 = u * Mathf.Cos(a0) + v * Mathf.Sin(a0);
                    Vector3 d1 = u * Mathf.Cos(a1) + v * Mathf.Sin(a1);
                    AddQuad(p0 + d0 * r0, p0 + d1 * r0, p1 + d1 * r1, p1 + d0 * r1, uv);
                    if (r1 > 0.002f) AddTri(p1, p1 + d0 * r1, p1 + d1 * r1, uv);
                    if (r0 > 0.002f) AddTri(p0, p0 + d1 * r0, p0 + d0 * r0, uv);
                }
            }

            public void AddDiamondStar(Vector3 center, float armLen, float waist, float depth)
            {
                Vector2 uv = SwatchUV(-1);
                void AddOcta(float sx, float sy, float sz)
                {
                    Vector3 px0 = center + new Vector3(-sx, 0f, 0f);
                    Vector3 px1 = center + new Vector3( sx, 0f, 0f);
                    Vector3 py0 = center + new Vector3(0f, -sy, 0f);
                    Vector3 py1 = center + new Vector3(0f,  sy, 0f);
                    Vector3 pz0 = center + new Vector3(0f, 0f, -sz);
                    Vector3 pz1 = center + new Vector3(0f, 0f,  sz);
                    AddTri(px1, py1, pz1, uv); AddTri(py1, px0, pz1, uv);
                    AddTri(px0, py0, pz1, uv); AddTri(py0, px1, pz1, uv);
                    AddTri(py1, px1, pz0, uv); AddTri(px0, py1, pz0, uv);
                    AddTri(py0, px0, pz0, uv); AddTri(px1, py0, pz0, uv);
                }
                AddOcta(armLen, waist, depth);
                AddOcta(waist, armLen, depth);
            }

            public void AddSphere(Vector3 center, float radius, int segU, int segV, Vector3 scale, int swatch)
            {
                Vector2 uv = SwatchUV(swatch);
                Vector3 P(int iu, int iv)
                {
                    float phi = iv * Mathf.PI / segV;
                    float theta = iu * Mathf.PI * 2f / segU;
                    float sp = Mathf.Sin(phi);
                    return center + Vector3.Scale(new Vector3(Mathf.Cos(theta) * sp * radius, Mathf.Cos(phi) * radius, Mathf.Sin(theta) * sp * radius), scale);
                }
                for (int iv = 0; iv < segV; iv++)
                {
                    for (int iu = 0; iu < segU; iu++)
                    {
                        Vector3 p00 = P(iu, iv), p10 = P(iu + 1, iv), p01 = P(iu, iv + 1), p11 = P(iu + 1, iv + 1);
                        if (iv == 0) AddTri(p00, p11, p01, uv);
                        else if (iv == segV - 1) AddTri(p00, p10, p01, uv);
                        else AddQuad(p00, p10, p11, p01, uv);
                    }
                }
            }

            public void AddDisc(Vector3 center, float radius, int segs, int swatch)
            {
                int s = Mathf.Max(8, segs);
                Vector2 uv = SwatchUV(swatch);
                int cIdx = _v.Count;
                _v.Add(center);
                _n.Add(Vector3.up);
                _uv.Add(uv);

                int ringStart = _v.Count;
                for (int i = 0; i < s; i++)
                {
                    float ang = i * Mathf.PI * 2f / s;
                    _v.Add(center + new Vector3(Mathf.Cos(ang) * radius, 0f, Mathf.Sin(ang) * radius));
                    _n.Add(Vector3.up);
                    _uv.Add(uv);
                }

                for (int i = 0; i < s; i++)
                {
                    int iNext = (i + 1) % s;
                    _t.Add(cIdx);
                    _t.Add(ringStart + iNext);
                    _t.Add(ringStart + i);
                }
            }

            public void AddLathedSurface(Vector3 center, float[] profileRY, int segs, int swatch, bool capBottom, bool capTop)
            {
                if (profileRY == null || profileRY.Length < 4) return;
                int rings = profileRY.Length / 2;
                int s = Mathf.Max(8, segs);
                Vector2 uv = SwatchUV(swatch);
                int baseIdx = _v.Count;

                for (int r = 0; r < rings; r++)
                {
                    float rad = profileRY[r * 2];
                    float y = profileRY[r * 2 + 1];
                    for (int i = 0; i < s; i++)
                    {
                        float ang = i * Mathf.PI * 2f / s;
                        _v.Add(center + new Vector3(Mathf.Cos(ang) * rad, y, Mathf.Sin(ang) * rad));
                        _n.Add(Vector3.zero);
                        _uv.Add(uv);
                    }
                }

                void AccumTri(int ia, int ib, int ic)
                {
                    _t.Add(ia); _t.Add(ib); _t.Add(ic);
                    Vector3 fn = Vector3.Cross(_v[ib] - _v[ia], _v[ic] - _v[ia]);
                    if (fn.sqrMagnitude > 1e-12f)
                    {
                        fn.Normalize();
                        _n[ia] += fn;
                        _n[ib] += fn;
                        _n[ic] += fn;
                    }
                }

                for (int r = 0; r < rings - 1; r++)
                {
                    int row0 = baseIdx + r * s;
                    int row1 = baseIdx + (r + 1) * s;
                    for (int i = 0; i < s; i++)
                    {
                        int iNext = (i + 1) % s;
                        AccumTri(row0 + i, row1 + i, row1 + iNext);
                        AccumTri(row0 + i, row1 + iNext, row0 + iNext);
                    }
                }

                if (capBottom)
                {
                    int botIdx = _v.Count;
                    _v.Add(center + new Vector3(0f, profileRY[1], 0f));
                    _n.Add(Vector3.zero);
                    _uv.Add(uv);
                    int firstRow = baseIdx;
                    for (int i = 0; i < s; i++)
                    {
                        int iNext = (i + 1) % s;
                        AccumTri(botIdx, firstRow + i, firstRow + iNext);
                    }
                }

                if (capTop)
                {
                    int topIdx = _v.Count;
                    _v.Add(center + new Vector3(0f, profileRY[(rings - 1) * 2 + 1], 0f));
                    _n.Add(Vector3.zero);
                    _uv.Add(uv);
                    int lastRow = baseIdx + (rings - 1) * s;
                    for (int i = 0; i < s; i++)
                    {
                        int iNext = (i + 1) % s;
                        AccumTri(topIdx, lastRow + iNext, lastRow + i);
                    }
                }

                for (int k = baseIdx; k < _v.Count; k++)
                {
                    _n[k] = _n[k].sqrMagnitude > 1e-10f ? _n[k].normalized : Vector3.up;
                }
            }

            public void AddSmoothMochiLoft(Vector3[] centers, Vector2[] radii, float[] thumbWeights, float[] palmPadWeights, float thumbSideSign, int segs, int swatch)
            {
                int rings = centers.Length;
                int s = Mathf.Max(8, segs);
                Vector2 uv = SwatchUV(swatch);
                int baseIdx = _v.Count;

                for (int r = 0; r < rings; r++)
                {
                    Vector3 c = centers[r];
                    Vector2 rad = radii[r];
                    float thumb = thumbWeights != null && r < thumbWeights.Length ? thumbWeights[r] : 0f;
                    float palmPad = palmPadWeights != null && r < palmPadWeights.Length ? palmPadWeights[r] : 0f;
                    for (int i = 0; i < s; i++)
                    {
                        float ang = i * Mathf.PI * 2f / s;
                        float cx = Mathf.Cos(ang);
                        float cy = Mathf.Sin(ang);
                        float thumbDot = Mathf.Max(0f, cx * thumbSideSign * 0.85f + cy * 0.42f);
                        float bulge = thumb * thumbDot * thumbDot;
                        float palmDot = Mathf.Max(0f, -cy);
                        float padBulge = palmPad * palmDot * palmDot;
                        Vector3 p = new Vector3(c.x + cx * (rad.x + bulge), c.y + cy * (rad.y + bulge * 0.55f + padBulge), c.z);
                        _v.Add(p);
                        _n.Add(Vector3.zero);
                        _uv.Add(uv);
                    }
                }

                int rearCenterIdx = _v.Count;
                _v.Add(centers[0] + new Vector3(0f, 0f, -0.005f));
                _n.Add(Vector3.zero);
                _uv.Add(uv);

                int frontCenterIdx = _v.Count;
                _v.Add(centers[rings - 1] + new Vector3(0f, 0f, 0.004f));
                _n.Add(Vector3.zero);
                _uv.Add(uv);

                void AccumTri(int ia, int ib, int ic)
                {
                    _t.Add(ia); _t.Add(ib); _t.Add(ic);
                    Vector3 fn = Vector3.Cross(_v[ib] - _v[ia], _v[ic] - _v[ia]);
                    if (fn.sqrMagnitude > 1e-12f)
                    {
                        fn.Normalize();
                        _n[ia] += fn;
                        _n[ib] += fn;
                        _n[ic] += fn;
                    }
                }

                for (int r = 0; r < rings - 1; r++)
                {
                    int row0 = baseIdx + r * s;
                    int row1 = baseIdx + (r + 1) * s;
                    for (int i = 0; i < s; i++)
                    {
                        int iNext = (i + 1) % s;
                        AccumTri(row0 + i, row0 + iNext, row1 + iNext);
                        AccumTri(row0 + i, row1 + iNext, row1 + i);
                    }
                }

                int firstRow = baseIdx;
                int lastRow = baseIdx + (rings - 1) * s;
                for (int i = 0; i < s; i++)
                {
                    int iNext = (i + 1) % s;
                    AccumTri(rearCenterIdx, firstRow + iNext, firstRow + i);
                    AccumTri(frontCenterIdx, lastRow + i, lastRow + iNext);
                }

                for (int k = baseIdx; k < _v.Count; k++)
                {
                    _n[k] = _n[k].sqrMagnitude > 1e-10f ? _n[k].normalized : Vector3.forward;
                }
            }

            public Mesh ToMesh(string meshName)
            {
                var m = new Mesh { name = meshName, hideFlags = HideFlags.DontSave };
                m.SetVertices(_v);
                m.SetNormals(_n);
                m.SetUVs(0, _uv);
                m.SetTriangles(_t, 0, true);
                m.RecalculateBounds();
                return m;
            }
        }
    }
}
