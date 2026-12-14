using System;
using System.Collections.Generic;
using TuanTuanTown.Core;
using UnityEngine;

namespace TuanTuanTown.GrabPhysics
{
    /// <summary>
    /// M3_GrabPhysics: The "God Hand" (无情大手) mouse grabber, spring-damper dragger,
    /// flick velocity calculator, live parabolic arc visualizer, and glowing landing-ring reticle.
    /// Zero dependency on M1_Camera (uses UnityEngine.Camera.main / serialized camera reference).
    /// </summary>
    [DisallowMultipleComponent]
    public class GodHandGrabber : MonoBehaviour
    {
        private struct AnchorSample
        {
            public Vector3 Position;
            public float Time;
        }

        [Header("References")]
        [SerializeField] private UnityEngine.Camera raycastCamera = null;
        [SerializeField] private GrabPhysicsConfig config = null;
        [SerializeField] private LineRenderer trajectoryLine = null;
        [SerializeField] private Renderer landingRingRenderer = null;

        [Header("Trajectory Visual Settings")]
        [SerializeField] private int trajectorySteps = 26;
        [SerializeField] private float trajectoryTimeStep = 0.055f;
        [SerializeField] private Color landingNeutralColor = new Color(0.98f, 0.99f, 1.00f, 0.85f);
        [SerializeField] private Color landingAdsorbColor = new Color(1.00f, 0.88f, 0.30f, 0.98f);

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int HighlightAmountId = Shader.PropertyToID("_HighlightAmount");

        // Pending pick state (prevents hijacking M1 double-click)
        private TuanziGrabbable _pendingTarget;
        private float _mouseDownTime;
        private Vector3 _mouseDownScreenPos;

        // Active grab state
        private TuanziGrabbable _grabbedTarget;
        private readonly List<AnchorSample> _samples = new List<AnchorSample>(24);
        private readonly RaycastHit[] _pickHits = new RaycastHit[32];
        private IGrabDropZone _hoveredZone;
        private Vector3 _currentCursorGroundPos;
        private Vector3 _predictedLandingPos;
        private Vector3 _currentThrowVelocity;
        private MaterialPropertyBlock _ringMpb;
        private bool _publishedGrabbingState;

        public bool IsGrabbing => _grabbedTarget != null;
        public bool HasPendingTarget => _pendingTarget != null;
        public TuanziGrabbable GrabbedTarget => _grabbedTarget;
        public IGrabDropZone HoveredZone => GrabDropZoneRegistry.IsAlive(_hoveredZone) ? _hoveredZone : null;
        public Vector3 PredictedLandingPosition => _predictedLandingPos;
        public Vector3 CurrentCalculatedThrowVelocity => _currentThrowVelocity;
        private bool _inputEnabled = true;

        public bool InputEnabled
        {
            get => _inputEnabled;
            set
            {
                if (_inputEnabled == value) return;
                _inputEnabled = value;
                if (!value) CancelGrab();
            }
        }
        public Func<Vector2, bool> PointerOverUIChecker { get; set; }

        private float PickHoldThreshold => config != null ? config.pickHoldThreshold : 0.12f;
        private float PickDragPixelThreshold => config != null ? config.pickDragPixelThreshold : 10f;
        private LayerMask GrabbableMask => config != null ? config.grabbableLayerMask : ~0;
        private float HoverHeight => config != null ? config.hoverHeight : 1.45f;
        private float SampleWindow => config != null ? config.velocitySampleWindow : 0.11f;
        private float ThrowVelMultiplier => config != null ? config.throwVelocityMultiplier : 1.15f;
        private float FlickSpeedThreshold => config != null ? config.flickSpeedThreshold : 2.0f;
        private float ThrowUpwardPopRatio => config != null ? config.throwUpwardPopRatio : 0.34f;
        private float MinThrowUpwardSpeed => config != null ? config.minThrowUpwardSpeed : 2.6f;
        private float MaxHorizThrow => config != null ? config.maxHorizontalThrowSpeed : 14.5f;
        private float MaxVertThrow => config != null ? config.maxVerticalThrowSpeed : 9.2f;
        private float Gravity => config != null ? config.gravity : 25f;
        private Vector2? _boundsMinOverride;
        private Vector2? _boundsMaxOverride;

        public Vector2 BoundsMin => _boundsMinOverride ?? (config != null ? config.meadowBoundsMin : new Vector2(-13.4f, -13.4f));
        public Vector2 BoundsMax => _boundsMaxOverride ?? (config != null ? config.meadowBoundsMax : new Vector2(13.4f, 13.4f));
        private float WallRestitution => config != null ? config.wallBounceRestitution : 0.55f;

        private void Awake()
        {
            if (raycastCamera == null) raycastCamera = UnityEngine.Camera.main;
            SetAimVisualsVisible(false);
        }

        private void OnEnable() => BindEvents();

        private void OnDisable()
        {
            UnbindEvents();
            CancelGrab();
        }

        private void OnDestroy() => UnbindEvents();

        public void BindEvents()
        {
            EventBus.Subscribe<MapBoundsChangedEvent>(OnMapBoundsChanged);
            EventBus.Subscribe<GameWillRestoreEvent>(OnGameWillRestore);
            var zones = TownZoneServiceRegistry.Current;
            if (zones != null) ApplyZoneBounds(zones.CurrentWorldMin, zones.CurrentWorldMax);
        }

        public void UnbindEvents()
        {
            EventBus.Unsubscribe<MapBoundsChangedEvent>(OnMapBoundsChanged);
            EventBus.Unsubscribe<GameWillRestoreEvent>(OnGameWillRestore);
        }

        private void OnGameWillRestore(GameWillRestoreEvent evt) => CancelGrab();

        private void OnMapBoundsChanged(MapBoundsChangedEvent evt) => ApplyZoneBounds(evt.WorldMin, evt.WorldMax);

        private void ApplyZoneBounds(Vector2 min, Vector2 max)
        {
            Vector2 inset = Vector2.Min(Vector2.one * 0.6f, (max - min) * 0.5f);
            _boundsMinOverride = min + inset;
            _boundsMaxOverride = max - inset;
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused) CancelGrab();
        }

        public void CancelGrab()
        {
            _pendingTarget = null;
            if (_grabbedTarget != null) ReleaseGrabProgrammatic(Vector3.zero);
            else
            {
                _samples.Clear();
                ClearHoverZone();
                SetAimVisualsVisible(false);
            }
        }

        private void Update()
        {
            if (!InputEnabled) return;
            if (raycastCamera == null) raycastCamera = UnityEngine.Camera.main;
            if (raycastCamera == null) return;

            HandleMouseGrabInput();
        }

        private void HandleMouseGrabInput()
        {
            // 1. Left mouse down -> detect grabbable Tuanzi into pending state (won't block double-click or HUD clicks!)
            if (Input.GetMouseButtonDown(0) && _grabbedTarget == null)
            {
                if (PointerOverUIChecker != null && PointerOverUIChecker(Input.mousePosition))
                {
                    _pendingTarget = null;
                }
                else if (TryPickGrabbableAtScreenPoint(Input.mousePosition, out TuanziGrabbable grabbable))
                {
                    _pendingTarget = grabbable;
                    _mouseDownTime = Time.unscaledTime;
                    _mouseDownScreenPos = Input.mousePosition;
                }
            }

            // 2. Promote pending target to active Grab once held or dragged past threshold
            if (_pendingTarget != null && _grabbedTarget == null && Input.GetMouseButton(0))
            {
                float held = Time.unscaledTime - _mouseDownTime;
                float movedPx = Vector3.Distance(Input.mousePosition, _mouseDownScreenPos);
                if (held >= PickHoldThreshold || movedPx >= PickDragPixelThreshold)
                {
                    Vector3 anchor = ProjectMouseToHoverPlane(Input.mousePosition);
                    BeginGrabProgrammatic(_pendingTarget, anchor);
                    _pendingTarget = null;
                }
            }

            // 3. While actively grabbing -> update spring anchor, velocity ring buffer, & trajectory preview
            if (_grabbedTarget != null && Input.GetMouseButton(0))
            {
                Vector3 anchor = ProjectMouseToHoverPlane(Input.mousePosition);
                UpdateGrabProgrammatic(anchor, Time.unscaledTime);
            }

            // 4. Left mouse up -> release / toss!
            if (Input.GetMouseButtonUp(0))
            {
                _pendingTarget = null;
                if (_grabbedTarget != null)
                {
                    ReleaseGrabProgrammatic();
                }
            }
        }

        /// <summary>
        /// Picks a Tuanzi at the given screen point, penetrating building/decor pick colliders so
        /// working Tuanzis standing at doorways, under awnings, or beside walls can always be grabbed.
        /// </summary>
        public bool TryPickGrabbableAtScreenPoint(Vector2 screenPos, out TuanziGrabbable picked)
        {
            picked = null;
            UnityEngine.Camera cam = raycastCamera != null ? raycastCamera : UnityEngine.Camera.main;
            if (cam == null) return false;

            Ray ray = cam.ScreenPointToRay(screenPos);

            // Pass 1: Direct raycast through all overlapping colliders (building boxes, fences, decor).
            int hitCount = Physics.RaycastNonAlloc(ray, _pickHits, 200f, GrabbableMask, QueryTriggerInteraction.Collide);
            float bestDist = float.MaxValue;
            for (int i = 0; i < hitCount; i++)
            {
                Collider col = _pickHits[i].collider;
                if (col == null) continue;
                var candidate = col.GetComponentInParent<TuanziGrabbable>();
                if (candidate != null && candidate.isActiveAndEnabled && _pickHits[i].distance < bestDist)
                {
                    bestDist = _pickHits[i].distance;
                    picked = candidate;
                }
            }
            if (picked != null) return true;

            // Pass 2: Forgiving sphere-cast around the ray for zoomed-out clicks on hats/shoulders.
            int sphereCount = Physics.SphereCastNonAlloc(ray, 0.36f, _pickHits, 200f, GrabbableMask, QueryTriggerInteraction.Collide);
            float bestPerp = 0.65f;
            for (int i = 0; i < sphereCount; i++)
            {
                Collider col = _pickHits[i].collider;
                if (col == null) continue;
                var candidate = col.GetComponentInParent<TuanziGrabbable>();
                if (candidate == null || !candidate.isActiveAndEnabled) continue;

                Vector3 center = candidate.transform.position + Vector3.up * 0.52f;
                Vector3 toCenter = center - ray.origin;
                float along = Vector3.Dot(toCenter, ray.direction);
                if (along <= 0f) continue;
                float perp = (toCenter - ray.direction * along).magnitude;
                if (perp < bestPerp)
                {
                    bestPerp = perp;
                    picked = candidate;
                }
            }
            return picked != null;
        }

        // -------------------------------------------------------------------
        // Public Programmatic API (Used by Sandbox Demos & Automated S2 Review)
        // -------------------------------------------------------------------
        public void BeginGrabProgrammatic(TuanziGrabbable target, Vector3 initialAnchor)
        {
            if (target == null) return;
            _grabbedTarget = target;
            _samples.Clear();
            _samples.Add(new AnchorSample { Position = initialAnchor, Time = Time.unscaledTime });
            _currentCursorGroundPos = new Vector3(initialAnchor.x, 0f, initialAnchor.z);
            _currentThrowVelocity = Vector3.zero;

            _grabbedTarget.BeginGrab(initialAnchor);
            UpdateAimPreview(_grabbedTarget.transform.position, Vector3.zero);
            SetAimVisualsVisible(true);

            if (!_publishedGrabbingState)
            {
                _publishedGrabbingState = true;
                EventBus.Publish(new TuanziGrabStateChangedEvent(target.gameObject, true));
            }
        }

        public void UpdateGrabProgrammatic(Vector3 anchorWorld, float sampleTime)
        {
            if (_grabbedTarget == null) return;

            _currentCursorGroundPos = new Vector3(anchorWorld.x, 0f, anchorWorld.z);
            _grabbedTarget.UpdateGrabAnchor(anchorWorld);
            RecordSample(anchorWorld, sampleTime);
            _currentThrowVelocity = ComputeFlickVelocity(sampleTime);
            UpdateAimPreview(_grabbedTarget.transform.position, _currentThrowVelocity);
        }

        public void ReleaseGrabProgrammatic(Vector3? explicitLaunchVelocity = null)
        {
            if (_grabbedTarget == null) return;

            Vector3 launchVel = explicitLaunchVelocity ?? _currentThrowVelocity;

            // Gentle drop inside a highlighted drop zone: guide cleanly onto the hovered zone center
            float releaseHorizSpeed = new Vector2(launchVel.x, launchVel.z).magnitude;
            if (explicitLaunchVelocity == null &&
                GrabDropZoneRegistry.IsAlive(_hoveredZone) &&
                _hoveredZone.CanAccept(_grabbedTarget.gameObject) &&
                releaseHorizSpeed < 5.0f)
            {
                Vector3 curPos = _grabbedTarget.transform.position;
                Vector3 toZone = _hoveredZone.CenterPosition - curPos;
                float horizDist = new Vector2(toZone.x, toZone.z).magnitude;
                float fallTime = Mathf.Sqrt(Mathf.Max(0.08f, 2f * Mathf.Max(0.15f, curPos.y) / Mathf.Max(1f, Gravity)));
                float maxGuidedHoriz = Mathf.Min(MaxHorizThrow, 11.5f);
                float flightTime = Mathf.Clamp(Mathf.Max(fallTime, horizDist / Mathf.Max(1f, maxGuidedHoriz)), 0.14f, 0.65f);
                float vy = Mathf.Clamp((-curPos.y + 0.5f * Gravity * flightTime * flightTime) / flightTime, 0f, MaxVertThrow);
                launchVel = new Vector3(toZone.x / flightTime, vy, toZone.z / flightTime);
            }

            GameObject releasedObj = _grabbedTarget.gameObject;
            _grabbedTarget.ReleaseAndThrow(launchVel);
            _grabbedTarget = null;
            _samples.Clear();
            ClearHoverZone();
            SetAimVisualsVisible(false);

            if (_publishedGrabbingState)
            {
                _publishedGrabbingState = false;
                EventBus.Publish(new TuanziGrabStateChangedEvent(releasedObj, false));
            }
        }

        public void ShowPreviewForVelocity(Vector3 startPos, Vector3 launchVelocity, GameObject grabbableObj)
        {
            UpdateAimPreviewInternal(startPos, launchVelocity, grabbableObj);
            SetAimVisualsVisible(true);
        }

        public Vector3 PredictLandingPosition(Vector3 startPos, Vector3 launchVelocity, List<Vector3> outArcPoints = null)
        {
            outArcPoints?.Clear();
            Vector3 p = startPos;
            Vector3 v = launchVelocity;
            outArcPoints?.Add(p);

            for (int i = 0; i < trajectorySteps; i++)
            {
                float dt = trajectoryTimeStep;
                v.y -= Gravity * dt;
                Vector3 nextP = p + v * dt;

                // Mirror soft wall rebounds in trajectory preview
                if (nextP.x < BoundsMin.x) { nextP.x = BoundsMin.x; v.x = Mathf.Abs(v.x) * WallRestitution; }
                else if (nextP.x > BoundsMax.x) { nextP.x = BoundsMax.x; v.x = -Mathf.Abs(v.x) * WallRestitution; }
                if (nextP.z < BoundsMin.y) { nextP.z = BoundsMin.y; v.z = Mathf.Abs(v.z) * WallRestitution; }
                else if (nextP.z > BoundsMax.y) { nextP.z = BoundsMax.y; v.z = -Mathf.Abs(v.z) * WallRestitution; }

                if (nextP.y <= 0f)
                {
                    float frac = p.y / Mathf.Max(0.0001f, p.y - nextP.y);
                    Vector3 land = Vector3.Lerp(p, nextP, Mathf.Clamp01(frac));
                    land.y = 0f;
                    outArcPoints?.Add(land);
                    return land;
                }

                p = nextP;
                outArcPoints?.Add(p);
            }

            Vector3 fallback = p;
            fallback.y = 0f;
            return fallback;
        }

        private void RecordSample(Vector3 pos, float now)
        {
            _samples.Add(new AnchorSample { Position = pos, Time = now });
            float cutoff = now - SampleWindow;
            while (_samples.Count > 2 && _samples[0].Time < cutoff)
            {
                _samples.RemoveAt(0);
            }
        }

        private Vector3 ComputeFlickVelocity(float now)
        {
            if (_samples.Count < 2) return Vector3.zero;

            var oldest = _samples[0];
            var newest = _samples[_samples.Count - 1];
            float span = newest.Time - oldest.Time;
            if (span < 0.008f) return Vector3.zero;

            // Blend full window with most recent impulse for crisp, responsive flick feel
            Vector3 avgVel = (newest.Position - oldest.Position) / span;
            var prev = _samples[_samples.Count - 2];
            float recentSpan = newest.Time - prev.Time;
            Vector3 recentVel = recentSpan > 0.004f ? (newest.Position - prev.Position) / recentSpan : avgVel;
            Vector3 blended = Vector3.Lerp(avgVel, recentVel, 0.45f) * ThrowVelMultiplier;

            Vector2 horiz = new Vector2(blended.x, blended.z);
            float hSpeed = horiz.magnitude;
            if (hSpeed > MaxHorizThrow)
            {
                horiz = horiz.normalized * MaxHorizThrow;
                hSpeed = MaxHorizThrow;
            }

            // Gentle drop when nearly still; joyful upward pop arc when flicked!
            float vy = 0f;
            if (hSpeed >= FlickSpeedThreshold)
            {
                vy = Mathf.Clamp(Mathf.Max(MinThrowUpwardSpeed, hSpeed * ThrowUpwardPopRatio), 0f, MaxVertThrow);
            }

            return new Vector3(horiz.x, vy, horiz.y);
        }

        private void UpdateAimPreview(Vector3 startPos, Vector3 launchVelocity)
        {
            UpdateAimPreviewInternal(startPos, launchVelocity, _grabbedTarget != null ? _grabbedTarget.gameObject : null);
        }

        private readonly List<Vector3> _arcBuffer = new List<Vector3>(32);

        private void UpdateAimPreviewInternal(Vector3 startPos, Vector3 launchVelocity, GameObject grabbableObj)
        {
            _predictedLandingPos = PredictLandingPosition(startPos, launchVelocity, _arcBuffer);

            float horizSpeed = new Vector2(launchVelocity.x, launchVelocity.z).magnitude;
            bool isStrongFlick = horizSpeed >= 5.0f;

            // WYSIWYG zone detection (Zero 35-deg parallax confusion!):
            // - Unless doing a strong trick-shot flick (>= 5 m/s), if your mouse cursor is inside a ring
            //   on the ground, THAT ring highlights immediately and releasing drops straight into it!
            // - During a strong flick, the predicted parabolic landing zone highlights so cross-map tosses work too!
            IGrabDropZone cursorZone = GrabDropZoneRegistry.FindBestZoneAt(_currentCursorGroundPos, grabbableObj);
            IGrabDropZone landingZone = GrabDropZoneRegistry.FindBestZoneAt(_predictedLandingPos, grabbableObj);
            IGrabDropZone zone = isStrongFlick ? (landingZone ?? cursorZone) : (cursorZone ?? landingZone);

            if (!ReferenceEquals(_hoveredZone, zone))
            {
                if (GrabDropZoneRegistry.IsAlive(_hoveredZone)) _hoveredZone.SetHoverHighlight(false);
                _hoveredZone = zone;
                if (GrabDropZoneRegistry.IsAlive(_hoveredZone)) _hoveredZone.SetHoverHighlight(true);
            }

            bool hasAliveHover = GrabDropZoneRegistry.IsAlive(_hoveredZone);

            // When cursor is aiming inside a zone (not strong cross-map flick), keep arc & reticle locked onto that zone
            if (!isStrongFlick && hasAliveHover && _arcBuffer.Count >= 2)
            {
                Vector3 endPt = new Vector3(_hoveredZone.CenterPosition.x, 0f, _hoveredZone.CenterPosition.z);
                _arcBuffer[_arcBuffer.Count - 1] = endPt;
            }

            if (trajectoryLine != null)
            {
                trajectoryLine.positionCount = _arcBuffer.Count;
                for (int i = 0; i < _arcBuffer.Count; i++)
                {
                    trajectoryLine.SetPosition(i, _arcBuffer[i]);
                }
            }

            if (landingRingRenderer != null)
            {
                Vector3 ringPos = hasAliveHover
                    ? _hoveredZone.CenterPosition
                    : (horizSpeed >= FlickSpeedThreshold ? _predictedLandingPos : _currentCursorGroundPos);
                landingRingRenderer.transform.position = new Vector3(ringPos.x, 0.03f, ringPos.z);

                _ringMpb ??= new MaterialPropertyBlock();
                landingRingRenderer.GetPropertyBlock(_ringMpb);
                _ringMpb.SetColor(BaseColorId, hasAliveHover ? landingAdsorbColor : landingNeutralColor);
                _ringMpb.SetFloat(HighlightAmountId, hasAliveHover ? 1f : 0f);
                landingRingRenderer.SetPropertyBlock(_ringMpb);
            }

            if (trajectoryLine != null)
            {
                Color arcCol = hasAliveHover ? landingAdsorbColor : landingNeutralColor;
                trajectoryLine.startColor = new Color(arcCol.r, arcCol.g, arcCol.b, 0.35f);
                trajectoryLine.endColor = arcCol;
            }
        }

        private void ClearHoverZone()
        {
            if (GrabDropZoneRegistry.IsAlive(_hoveredZone))
            {
                _hoveredZone.SetHoverHighlight(false);
            }
            _hoveredZone = null;
        }

        private void SetAimVisualsVisible(bool visible)
        {
            if (trajectoryLine != null) trajectoryLine.enabled = visible;
            if (landingRingRenderer != null) landingRingRenderer.enabled = visible;
        }

        /// <summary>
        /// Projects mouse ray onto the GROUND plane (y = 0) so the lifted Tuanzi hovers
        /// directly above the exact ground spot / drop zone under the user's cursor (ZERO 35-deg parallax!).
        /// </summary>
        public Vector3 ProjectMouseToHoverPlane(Vector3 screenPos)
        {
            if (raycastCamera == null) raycastCamera = UnityEngine.Camera.main;
            if (raycastCamera == null) return new Vector3(0f, HoverHeight, 0f);

            Plane groundPlane = new Plane(Vector3.up, Vector3.zero);
            Ray ray = raycastCamera.ScreenPointToRay(screenPos);
            if (groundPlane.Raycast(ray, out float enter) && enter > 0f)
            {
                Vector3 pt = ray.GetPoint(enter);
                pt.x = Mathf.Clamp(pt.x, BoundsMin.x, BoundsMax.x);
                pt.z = Mathf.Clamp(pt.z, BoundsMin.y, BoundsMax.y);
                pt.y = HoverHeight;
                return pt;
            }
            return new Vector3(0f, HoverHeight, 0f);
        }
    }
}
