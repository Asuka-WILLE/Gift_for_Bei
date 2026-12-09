using TuanTuanTown.Core;
using TuanTuanTown.TuanziVisual;
using UnityEngine;

namespace TuanTuanTown.GrabPhysics
{
    /// <summary>
    /// Per-Tuanzi Q-bounce grab, spring-drag, parabolic throw, squash-bounce,
    /// dizzy wobble (@_@), GetUp recovery, and drop-zone adsorption controller.
    /// Guarantees zero floor clipping (y >= 0) and soft map boundary rebounds.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(TuanziVisualFacade))]
    public class TuanziGrabbable : MonoBehaviour
    {
        public enum GrabState
        {
            Grounded = 0,
            Grabbed = 1,
            Thrown = 2,
            Bouncing = 3,
            Dizzy = 4,
            Recovering = 5
        }

        [Header("References")]
        [SerializeField] private GrabPhysicsConfig config = null;
        [SerializeField] private TuanziVisualFacade visualFacade = null;

        private GrabState _state = GrabState.Grounded;
        private Vector3 _velocity;
        private Vector3 _grabAnchorTarget;
        private Vector3 _smoothedDragAccel;
        private Vector3 _lastAnchorPos;
        private float _baseYaw;
        private float _stateTimer;
        private int _bounceCount;
        private float _firstImpactSpeed;

        // Smooth Q-bounce BlendShape weights
        private float _currentSquash;
        private float _currentStretch;

        // Restoring original personality after recovery (or zone reaction)
        private TuanziExpressionController.TuanziExpression _restExpression =
            TuanziExpressionController.TuanziExpression.Default;
        private TuanziVisualFacade.TuanziAnimState _restAnimState =
            TuanziVisualFacade.TuanziAnimState.Idle;
        private bool _savedRestAppearance;

        // Drop zone adsorption tracking
        private IGrabDropZone _adsorbedZone;
        private bool _zoneTriggeredThisFlight;

        public GrabState State => _state;
        public Vector3 Velocity => _velocity;
        public float CurrentSquash => _currentSquash;
        public float CurrentStretch => _currentStretch;
        public float LastImpactSpeed => _firstImpactSpeed;
        public TuanziVisualFacade VisualFacade => visualFacade;
        public IGrabDropZone AdsorbedZone => _adsorbedZone;

        private float HoverHeight => config != null ? config.hoverHeight : 1.45f;
        private float SpringStiffness => config != null ? config.springStiffness : 220f;
        private float SpringDamping => config != null ? config.springDamping : 17f;
        private float PendulumTiltFactor => config != null ? config.pendulumTiltFactor : 3.1f;
        private float MaxPendulumTiltDeg => config != null ? config.maxPendulumTiltDeg : 38f;
        private float Gravity => config != null ? config.gravity : 25f;
        private float BounceRestitution => config != null ? config.bounceRestitution : 0.44f;
        private float GroundFriction => config != null ? config.groundFriction : 0.62f;
        private float MinBounceSpeed => config != null ? config.minBounceSpeed : 1.8f;
        private int MaxBounces => config != null ? config.maxBounces : 2;
        private Vector2? _boundsMinOverride;
        private Vector2? _boundsMaxOverride;

        public Vector2 BoundsMin => _boundsMinOverride ?? (config != null ? config.meadowBoundsMin : new Vector2(-13.4f, -13.4f));
        public Vector2 BoundsMax => _boundsMaxOverride ?? (config != null ? config.meadowBoundsMax : new Vector2(13.4f, 13.4f));
        private float WallRestitution => config != null ? config.wallBounceRestitution : 0.55f;
        private float GrabStretchBase => config != null ? config.grabStretchBase : 32f;
        private float GrabStretchSpeedBonus => config != null ? config.grabStretchSpeedBonus : 4.2f;
        private float ImpactSquashPerSpeed => config != null ? config.impactSquashPerSpeed : 10.5f;
        private float BlendReturnSpeed => config != null ? config.blendShapeReturnSpeed : 11f;
        private float DizzyDuration => config != null ? config.dizzyDuration : 1.5f;
        private float GetUpDuration => config != null ? config.getUpDuration : 0.82f;
        private float ZoneSnapSpeed => config != null ? config.zoneSnapSpeed : 8.5f;

        private void Awake()
        {
            AutoBind();
            _baseYaw = transform.eulerAngles.y;
        }

        private void OnEnable() => BindEvents();
        private void OnDisable() => UnbindEvents();
        private void OnDestroy() => UnbindEvents();

        public void BindEvents()
        {
            EventBus.Subscribe<MapBoundsChangedEvent>(OnMapBoundsChanged);
            EventBus.Subscribe<TuanziRecoveredEvent>(OnTuanziRecovered);
            var zones = TownZoneServiceRegistry.Current;
            if (zones != null) ApplyZoneBounds(zones.CurrentWorldMin, zones.CurrentWorldMax);
        }

        public void UnbindEvents()
        {
            EventBus.Unsubscribe<MapBoundsChangedEvent>(OnMapBoundsChanged);
            EventBus.Unsubscribe<TuanziRecoveredEvent>(OnTuanziRecovered);
        }

        private void OnTuanziRecovered(TuanziRecoveredEvent evt)
        {
            if (!evt.FromSaveRestore || evt.TuanziObject != gameObject) return;
            AutoBind();
            ResetMotion(transform.eulerAngles.y);
            ApplyDeform();
        }

        private void OnMapBoundsChanged(MapBoundsChangedEvent evt) => ApplyZoneBounds(evt.WorldMin, evt.WorldMax);

        private void ApplyZoneBounds(Vector2 min, Vector2 max)
        {
            Vector2 inset = Vector2.Min(Vector2.one * 0.6f, (max - min) * 0.5f);
            _boundsMinOverride = min + inset;
            _boundsMaxOverride = max - inset;
        }

        private void OnValidate()
        {
            AutoBind();
        }

        public void AutoBind()
        {
            if (visualFacade == null) visualFacade = GetComponent<TuanziVisualFacade>();
        }

        public void SetConfig(GrabPhysicsConfig newConfig)
        {
            config = newConfig;
        }

        private void Update()
        {
            StepSimulation(Time.deltaTime);
        }

        public void BeginGrab(Vector3 initialAnchorWorld)
        {
            AutoBind();
            if ((_state == GrabState.Grounded || !_savedRestAppearance) && visualFacade != null && visualFacade.ExpressionController != null)
            {
                _restExpression = visualFacade.ExpressionController.CurrentExpression;
                _savedRestAppearance = true;
            }

            _state = GrabState.Grabbed;
            _stateTimer = 0f;
            _bounceCount = 0;
            _firstImpactSpeed = 0f;
            _adsorbedZone = null;
            _zoneTriggeredThisFlight = false;
            _velocity = Vector3.zero;
            _smoothedDragAccel = Vector3.zero;
            _baseYaw = transform.eulerAngles.y;

            _grabAnchorTarget = ClampAnchorXZ(initialAnchorWorld);
            _grabAnchorTarget.y = Mathf.Max(HoverHeight, _grabAnchorTarget.y);
            _lastAnchorPos = _grabAnchorTarget;

            // Immediate panic face + smooth crossfade into waving struggle animation + Q-elastic stretch
            if (visualFacade != null)
            {
                if (visualFacade.ExpressionController != null)
                {
                    visualFacade.ExpressionController.SetExpression(TuanziExpressionController.TuanziExpression.GrabbedPanic);
                }
                visualFacade.PlayAnimation(TuanziVisualFacade.TuanziAnimState.Grabbed_Struggle, 0f, 0.15f);
            }

            _currentSquash = 0f;
            _currentStretch = GrabStretchBase;
            ApplyDeform();

            EventBus.Publish(new TuanziGrabbedEvent(gameObject));
        }

        public void UpdateGrabAnchor(Vector3 anchorWorld)
        {
            if (_state != GrabState.Grabbed) return;
            _grabAnchorTarget = ClampAnchorXZ(anchorWorld);
            _grabAnchorTarget.y = Mathf.Max(HoverHeight, _grabAnchorTarget.y);
        }

        public void ReleaseAndThrow(Vector3 launchVelocity)
        {
            if (_state != GrabState.Grabbed) return;

            _state = GrabState.Thrown;
            _stateTimer = 0f;
            _bounceCount = 0;
            _zoneTriggeredThisFlight = false;

            // Clamp velocity strictly to keep throws playful and safe inside the diorama
            Vector2 horiz = new Vector2(launchVelocity.x, launchVelocity.z);
            float maxH = config != null ? config.maxHorizontalThrowSpeed : 14.5f;
            if (horiz.magnitude > maxH)
            {
                horiz = horiz.normalized * maxH;
            }
            float maxV = config != null ? config.maxVerticalThrowSpeed : 9.2f;
            float vy = Mathf.Clamp(launchVelocity.y, -maxV, maxV);
            _velocity = new Vector3(horiz.x, vy, horiz.y);

            if (horiz.sqrMagnitude > 0.5f)
            {
                _baseYaw = Mathf.Atan2(horiz.x, horiz.y) * Mathf.Rad2Deg;
            }

            EventBus.Publish(new TuanziReleasedEvent(gameObject, _velocity));
        }

        public void ResetToSpot(Vector3 worldPosition, float yawDegrees)
        {
            AutoBind();
            ResetMotion(yawDegrees);
            worldPosition.y = 0f;
            transform.position = worldPosition;
            transform.rotation = Quaternion.Euler(0f, yawDegrees, 0f);

            if (visualFacade != null)
            {
                if (visualFacade.ExpressionController != null)
                {
                    visualFacade.ExpressionController.SetExpression(_restExpression);
                    visualFacade.ExpressionController.SetDeform(0f, 0f, _restExpression == TuanziExpressionController.TuanziExpression.Pout ? 100f : 0f);
                }
                visualFacade.PlayAnimation(_restAnimState, 0f, 0f);
            }
        }

        private void ResetMotion(float yawDegrees)
        {
            _state = GrabState.Grounded;
            _stateTimer = 0f;
            _velocity = Vector3.zero;
            _bounceCount = 0;
            _adsorbedZone = null;
            _zoneTriggeredThisFlight = false;
            _currentSquash = 0f;
            _currentStretch = 0f;
            _baseYaw = yawDegrees;
        }

        /// <summary>
        /// Advances physics, Q-bounce deformation, dizzy timer, and zone adsorption cleanly.
        /// Public for deterministic unit/integration testing in S2AutomatedReview.
        /// </summary>
        public void StepSimulation(float dt)
        {
            if (dt <= 0f) return;
            // Sub-step large frame spikes so spring-damper & floor sweep never overshoot or explode
            float clampedDt = Mathf.Min(dt, 0.05f);
            _stateTimer += clampedDt;

            switch (_state)
            {
                case GrabState.Grabbed:
                    StepGrabbed(clampedDt);
                    break;
                case GrabState.Thrown:
                case GrabState.Bouncing:
                    StepAirborneAndBounce(clampedDt);
                    break;
                case GrabState.Dizzy:
                    StepDizzy(clampedDt);
                    break;
                case GrabState.Recovering:
                    StepRecovering(clampedDt);
                    break;
                case GrabState.Grounded:
                default:
                    StepGroundedSettle(clampedDt);
                    break;
            }

            ApplyDeform();
        }

        private void StepGrabbed(float dt)
        {
            // Spring-damper toward grab anchor (feet hang below Socket_Grab offset)
            Vector3 desiredPos = _grabAnchorTarget;
            desiredPos.y = Mathf.Max(0.35f, _grabAnchorTarget.y - 0.92f);

            Vector3 displacement = desiredPos - transform.position;
            Vector3 springAccel = displacement * SpringStiffness - _velocity * SpringDamping;
            _velocity += springAccel * dt;

            // Clamp velocity magnitude to keep spring rock-solid
            if (_velocity.magnitude > 28f)
            {
                _velocity = _velocity.normalized * 28f;
            }

            Vector3 nextPos = transform.position + _velocity * dt;
            nextPos.y = Mathf.Max(0.12f, nextPos.y);
            transform.position = ClampPosXZ(nextPos);

            // Compute playful pendulum swing tilt from horizontal velocity/drag
            Vector3 anchorDelta = (_grabAnchorTarget - _lastAnchorPos) / Mathf.Max(dt, 0.005f);
            _lastAnchorPos = _grabAnchorTarget;
            Vector3 targetSwing = new Vector3(anchorDelta.x + _velocity.x * 0.55f, 0f, anchorDelta.z + _velocity.z * 0.55f);
            _smoothedDragAccel = Vector3.Lerp(_smoothedDragAccel, targetSwing, 1f - Mathf.Exp(-14f * dt));

            // Swing bottom of Tuanzi opposite to drag direction like a plush keychain!
            float tiltX = Mathf.Clamp(_smoothedDragAccel.z * PendulumTiltFactor, -MaxPendulumTiltDeg, MaxPendulumTiltDeg);
            float tiltZ = Mathf.Clamp(-_smoothedDragAccel.x * PendulumTiltFactor, -MaxPendulumTiltDeg, MaxPendulumTiltDeg);
            float wobbleYaw = _baseYaw + Mathf.Sin(_stateTimer * 12f) * 8f;
            Quaternion targetRot = Quaternion.Euler(tiltX, wobbleYaw, tiltZ);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, 1f - Mathf.Exp(-16f * dt));

            // Dynamic Stretch BlendShape pulses with dangling speed
            float speedBonus = Mathf.Min(45f, _velocity.magnitude * GrabStretchSpeedBonus);
            float pulse = Mathf.Sin(_stateTimer * 16f) * 5f;
            float targetStretch = Mathf.Clamp(GrabStretchBase + speedBonus + pulse, 15f, 88f);
            _currentStretch = Mathf.Lerp(_currentStretch, targetStretch, 1f - Mathf.Exp(-14f * dt));
            _currentSquash = Mathf.Lerp(_currentSquash, 0f, 1f - Mathf.Exp(-16f * dt));
        }

        private void StepAirborneAndBounce(float dt)
        {
            _velocity.y -= Gravity * dt;
            Vector3 pos = transform.position + _velocity * dt;

            // Soft meadow boundary walls (bounce playfully back inside, NEVER escape map!)
            if (pos.x < BoundsMin.x)
            {
                pos.x = BoundsMin.x;
                _velocity.x = Mathf.Abs(_velocity.x) * WallRestitution;
            }
            else if (pos.x > BoundsMax.x)
            {
                pos.x = BoundsMax.x;
                _velocity.x = -Mathf.Abs(_velocity.x) * WallRestitution;
            }

            if (pos.z < BoundsMin.y)
            {
                pos.z = BoundsMin.y;
                _velocity.z = Mathf.Abs(_velocity.z) * WallRestitution;
            }
            else if (pos.z > BoundsMax.y)
            {
                pos.z = BoundsMax.y;
                _velocity.z = -Mathf.Abs(_velocity.z) * WallRestitution;
            }

            // Continuous floor sweep at y = 0 -> ZERO ground penetration guaranteed!
            if (pos.y <= 0f)
            {
                pos.y = 0f;
                float impactSpeed = Mathf.Abs(_velocity.y);
                transform.position = pos;
                HandleGroundImpact(impactSpeed);
                return;
            }

            transform.position = pos;

            // Cute mid-air tumble tilt along velocity arc
            float airPitch = Mathf.Clamp(_velocity.y * -4.2f, -35f, 40f);
            float airRoll = Mathf.Sin(_stateTimer * 10f) * 14f;
            Quaternion airRot = Quaternion.Euler(airPitch, _baseYaw, airRoll);
            transform.rotation = Quaternion.Slerp(transform.rotation, airRot, 1f - Mathf.Exp(-10f * dt));

            // Stretch along airborne speed, decay squash
            float targetStretch = Mathf.Clamp(18f + _velocity.magnitude * 3.8f, 0f, 70f);
            _currentStretch = Mathf.Lerp(_currentStretch, targetStretch, 1f - Mathf.Exp(-12f * dt));
            _currentSquash = Mathf.Lerp(_currentSquash, 0f, 1f - Mathf.Exp(-12f * dt));
        }

        private void HandleGroundImpact(float impactSpeed)
        {
            _bounceCount++;

            // Trigger Q-elastic Squash burst proportional to impact speed (minimum 55 for joyful feel!)
            float squashBurst = Mathf.Clamp(48f + impactSpeed * ImpactSquashPerSpeed, 55f, 100f);
            _currentSquash = Mathf.Max(_currentSquash, squashBurst);
            _currentStretch = 0f;

            if (_bounceCount == 1)
            {
                _firstImpactSpeed = impactSpeed;
                // Switch immediately to Dizzy (@_@) face on landing!
                if (visualFacade != null && visualFacade.ExpressionController != null)
                {
                    visualFacade.ExpressionController.SetExpression(TuanziExpressionController.TuanziExpression.Dizzy);
                }
                EventBus.Publish(new TuanziLandedEvent(gameObject, transform.position, impactSpeed));
            }

            // Check drop zone adsorption right on ground touch
            TryTriggerDropZoneAtCurrentPosition();

            float reboundY = impactSpeed * BounceRestitution;
            _velocity.x *= GroundFriction;
            _velocity.z *= GroundFriction;

            if (_bounceCount <= MaxBounces && reboundY >= MinBounceSpeed)
            {
                _state = GrabState.Bouncing;
                _velocity.y = reboundY;
            }
            else
            {
                // Settled on ground -> Enter Dizzy (@_@) wobble before GetUp!
                _velocity = Vector3.zero;
                _state = GrabState.Dizzy;
                _stateTimer = 0f;
                if (visualFacade != null)
                {
                    if (visualFacade.ExpressionController != null)
                    {
                        visualFacade.ExpressionController.SetExpression(TuanziExpressionController.TuanziExpression.Dizzy);
                    }
                    visualFacade.PlayAnimation(TuanziVisualFacade.TuanziAnimState.Idle, 0f, 0.22f);
                }
            }
        }

        private void StepDizzy(float dt)
        {
            // Keep feet solidly on ground y = 0
            Vector3 p = transform.position;
            p.y = 0f;

            // Smoothly snap gently toward adsorbed drop zone center if caught in a ring
            if (GrabDropZoneRegistry.IsAlive(_adsorbedZone))
            {
                Vector3 targetCenter = _adsorbedZone.CenterPosition;
                targetCenter.y = 0f;
                p = Vector3.Lerp(p, targetCenter, 1f - Mathf.Exp(-ZoneSnapSpeed * dt));
            }
            transform.position = p;

            // Damped Q-bounce wobble for Squash -> tiny rebound Stretch -> 0
            float decay = 1f - Mathf.Exp(-BlendReturnSpeed * 0.7f * dt);
            _currentSquash = Mathf.Lerp(_currentSquash, 0f, decay);
            _currentStretch = Mathf.Lerp(_currentStretch, 0f, decay);

            // Hilarious circular dizzy sway wobble while (@_@)
            float wobbleFade = Mathf.Clamp01(1f - _stateTimer / Mathf.Max(0.1f, DizzyDuration));
            float swayX = Mathf.Sin(_stateTimer * 11f) * 14f * wobbleFade;
            float swayZ = Mathf.Cos(_stateTimer * 11f) * 14f * wobbleFade;
            transform.rotation = Quaternion.Euler(swayX, _baseYaw, swayZ);

            // Shorter dizzy if adsorbed into a target zone so player gets snappy joyful job feedback
            float targetDizzyTime = GrabDropZoneRegistry.IsAlive(_adsorbedZone) ? Mathf.Min(0.65f, DizzyDuration) : DizzyDuration;
            if (_stateTimer >= targetDizzyTime)
            {
                BeginGetUpRecovery();
            }
        }

        private void BeginGetUpRecovery()
        {
            _state = GrabState.Recovering;
            _stateTimer = 0f;

            if (visualFacade != null)
            {
                if (visualFacade.ExpressionController != null)
                {
                    bool zoneAlive = GrabDropZoneRegistry.IsAlive(_adsorbedZone);
                    var expr = zoneAlive && _adsorbedZone is GrabDropZoneTrigger triggerZone
                        ? triggerZone.AcceptedExpression
                        : TuanziExpressionController.TuanziExpression.Happy;
                    visualFacade.ExpressionController.SetExpression(expr);
                }
                visualFacade.PlayAnimation(TuanziVisualFacade.TuanziAnimState.GetUp, 0f, 0.14f);
            }
        }

        private void StepRecovering(float dt)
        {
            Vector3 p = transform.position;
            p.y = 0f;
            if (GrabDropZoneRegistry.IsAlive(_adsorbedZone))
            {
                Vector3 targetCenter = _adsorbedZone.CenterPosition;
                targetCenter.y = 0f;
                p = Vector3.Lerp(p, targetCenter, 1f - Mathf.Exp(-ZoneSnapSpeed * dt));
            }
            transform.position = p;

            // Smooth upright restoration
            Quaternion upright = Quaternion.Euler(0f, _baseYaw, 0f);
            transform.rotation = Quaternion.Slerp(transform.rotation, upright, 1f - Mathf.Exp(-12f * dt));

            // Cute celebratory hop-stretch bump near mid GetUp
            float t = Mathf.Clamp01(_stateTimer / Mathf.Max(0.1f, GetUpDuration));
            float hopStretch = Mathf.Sin(t * Mathf.PI) * 16f;
            _currentSquash = Mathf.Lerp(_currentSquash, 0f, 1f - Mathf.Exp(-14f * dt));
            _currentStretch = Mathf.Lerp(_currentStretch, hopStretch, 1f - Mathf.Exp(-14f * dt));

            if (_stateTimer >= GetUpDuration)
            {
                FinishRecovery();
            }
        }

        private void FinishRecovery()
        {
            _state = GrabState.Grounded;
            _stateTimer = 0f;
            _currentSquash = 0f;
            _currentStretch = 0f;
            transform.rotation = Quaternion.Euler(0f, _baseYaw, 0f);

            if (visualFacade != null)
            {
                var finalExpr = _restExpression;
                var finalAnim = _restAnimState;
                if (GrabDropZoneRegistry.IsAlive(_adsorbedZone))
                {
                    if (_adsorbedZone is GrabDropZoneTrigger triggerZone)
                    {
                        finalExpr = triggerZone.AcceptedExpression;
                        finalAnim = triggerZone.AcceptedAnimState;
                    }
                    else
                    {
                        finalExpr = TuanziExpressionController.TuanziExpression.Happy;
                        finalAnim = TuanziVisualFacade.TuanziAnimState.Idle;
                    }
                }

                if (visualFacade.ExpressionController != null)
                {
                    visualFacade.ExpressionController.SetExpression(finalExpr);
                }
                visualFacade.PlayAnimation(finalAnim, 0f, 0.22f);
            }

            EventBus.Publish(new TuanziRecoveredEvent(gameObject));
        }

        private void StepGroundedSettle(float dt)
        {
            if (_currentSquash > 0.05f || _currentStretch > 0.05f)
            {
                float alpha = 1f - Mathf.Exp(-BlendReturnSpeed * dt);
                _currentSquash = Mathf.Lerp(_currentSquash, 0f, alpha);
                _currentStretch = Mathf.Lerp(_currentStretch, 0f, alpha);
            }
        }

        private void TryTriggerDropZoneAtCurrentPosition()
        {
            if (_zoneTriggeredThisFlight) return;
            var zone = GrabDropZoneRegistry.FindBestZoneAt(transform.position, gameObject);
            if (GrabDropZoneRegistry.IsAlive(zone))
            {
                _zoneTriggeredThisFlight = true;
                _adsorbedZone = zone;
                zone.OnTuanziDropped(gameObject);
            }
        }

        private Vector3 ClampAnchorXZ(Vector3 p)
        {
            p.x = Mathf.Clamp(p.x, BoundsMin.x, BoundsMax.x);
            p.z = Mathf.Clamp(p.z, BoundsMin.y, BoundsMax.y);
            return p;
        }

        private Vector3 ClampPosXZ(Vector3 p)
        {
            p.x = Mathf.Clamp(p.x, BoundsMin.x, BoundsMax.x);
            p.z = Mathf.Clamp(p.z, BoundsMin.y, BoundsMax.y);
            return p;
        }

        private void ApplyDeform()
        {
            if (visualFacade == null || visualFacade.ExpressionController == null) return;
            visualFacade.ExpressionController.SetDeform(_currentSquash, _currentStretch);
        }
    }
}
