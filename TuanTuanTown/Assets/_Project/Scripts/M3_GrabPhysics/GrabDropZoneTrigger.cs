using System;
using System.Collections.Generic;
using TuanTuanTown.Core;
using TuanTuanTown.TuanziVisual;
using UnityEngine;

namespace TuanTuanTown.GrabPhysics
{
    /// <summary>
    /// Target drop-zone ring on the ground that highlights when a grabbed/thrown Tuanzi aims at it
    /// and invokes adsorption callbacks + M0_Core.EventBus notifications on landing.
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public class GrabDropZoneTrigger : MonoBehaviour, IGrabDropZone
    {
        private static readonly List<GrabDropZoneTrigger> ActiveRegistry = new List<GrabDropZoneTrigger>();
        public static IReadOnlyList<GrabDropZoneTrigger> ActiveZones => ActiveRegistry;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int HighlightColorId = Shader.PropertyToID("_HighlightColor");
        private static readonly int HighlightAmountId = Shader.PropertyToID("_HighlightAmount");

        [Header("Zone Identity")]
        [SerializeField] private string zoneId = "zone_default";
        [SerializeField] private string displayName = "测试落点光圈";
        [SerializeField] private float captureRadius = 1.45f;

        [Header("Visual Feedback")]
        [SerializeField] private Renderer ringRenderer = null;
        [SerializeField] private Color idleColor = new Color(0.32f, 0.90f, 0.72f, 0.82f);
        [SerializeField] private Color highlightColor = new Color(1.00f, 0.86f, 0.28f, 0.96f);
        [SerializeField] private TuanziExpressionController.TuanziExpression acceptedExpression =
            TuanziExpressionController.TuanziExpression.Happy;
        [SerializeField] private TuanziVisualFacade.TuanziAnimState acceptedAnimState =
            TuanziVisualFacade.TuanziAnimState.Idle;

        private MaterialPropertyBlock _mpb;
        private bool _isHovered;
        private float _highlightBlend;
        private float _acceptFlashTimer;
        private Vector3 _baseRingScale = Vector3.one;
        private bool _scaleCached;

        public string ZoneId => zoneId;
        public string DisplayName => displayName;
        public Vector3 CenterPosition => transform.position;
        public float CaptureRadius => captureRadius;
        public int AcceptedCount { get; private set; }
        public string LastAcceptedTuanziName { get; private set; } = string.Empty;
        public TuanziExpressionController.TuanziExpression AcceptedExpression => acceptedExpression;
        public TuanziVisualFacade.TuanziAnimState AcceptedAnimState => acceptedAnimState;

        public event Action<GrabDropZoneTrigger, GameObject> OnTuanziAccepted;

        private void OnEnable()
        {
            if (!ActiveRegistry.Contains(this))
            {
                ActiveRegistry.Add(this);
            }
            GrabDropZoneRegistry.Register(this);
            CacheRingScale();
            ApplyVisuals(0f);
        }

        private void OnDisable()
        {
            ActiveRegistry.Remove(this);
            GrabDropZoneRegistry.Unregister(this);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (_acceptFlashTimer > 0f)
            {
                _acceptFlashTimer = Mathf.Max(0f, _acceptFlashTimer - dt);
            }

            float targetHi = (_isHovered || _acceptFlashTimer > 0f) ? 1f : 0f;
            _highlightBlend = Mathf.MoveTowards(_highlightBlend, targetHi, dt * 7f);
            ApplyVisuals(_highlightBlend);
        }

        public void Configure(
            string id,
            string label,
            float radius,
            Color baseCol,
            Color hiCol,
            TuanziExpressionController.TuanziExpression reactionExpr,
            TuanziVisualFacade.TuanziAnimState reactionAnim,
            Renderer ringRend)
        {
            zoneId = id;
            displayName = label;
            captureRadius = Mathf.Max(0.5f, radius);
            idleColor = baseCol;
            highlightColor = hiCol;
            acceptedExpression = reactionExpr;
            acceptedAnimState = reactionAnim;
            ringRenderer = ringRend;

            if (ringRenderer != null)
            {
                float diameter = captureRadius * 2.15f;
                ringRenderer.transform.localScale = new Vector3(diameter, diameter, 1f);
                _baseRingScale = ringRenderer.transform.localScale;
                _scaleCached = true;
            }
            ApplyVisuals(0f);
        }

        public bool CanAccept(GameObject grabbable)
        {
            return isActiveAndEnabled && grabbable != null;
        }

        public void SetHoverHighlight(bool highlighted)
        {
            _isHovered = highlighted;
            if (!Application.isPlaying)
            {
                _highlightBlend = highlighted ? 1f : 0f;
                ApplyVisuals(_highlightBlend);
            }
        }

        public void OnTuanziDropped(GameObject grabbable)
        {
            if (!CanAccept(grabbable)) return;

            AcceptedCount++;
            var facade = grabbable.GetComponent<TuanziVisualFacade>();
            LastAcceptedTuanziName = facade != null ? facade.DisplayName : grabbable.name;
            _acceptFlashTimer = 0.85f;
            _highlightBlend = 1f;
            ApplyVisuals(1f);

            OnTuanziAccepted?.Invoke(this, grabbable);
            EventBus.Publish(new TuanziDroppedInZoneEvent(grabbable, this));
        }

        public void ResetStats()
        {
            AcceptedCount = 0;
            LastAcceptedTuanziName = string.Empty;
            _isHovered = false;
            _acceptFlashTimer = 0f;
            _highlightBlend = 0f;
            ApplyVisuals(0f);
        }

        public bool ContainsPointXZ(Vector3 worldPos)
        {
            Vector2 d = new Vector2(worldPos.x - transform.position.x, worldPos.z - transform.position.z);
            return d.sqrMagnitude <= captureRadius * captureRadius;
        }

        public static GrabDropZoneTrigger FindBestZoneAt(Vector3 worldPos, GameObject grabbable)
        {
            const float edgeForgiveness = 0.20f;
            GrabDropZoneTrigger best = null;
            float bestDistSq = float.MaxValue;

            for (int i = 0; i < ActiveRegistry.Count; i++)
            {
                var z = ActiveRegistry[i];
                if (z == null || !z.CanAccept(grabbable)) continue;
                float effectiveR = z.captureRadius + edgeForgiveness;
                Vector2 d = new Vector2(worldPos.x - z.transform.position.x, worldPos.z - z.transform.position.z);
                float distSq = d.sqrMagnitude;
                if (distSq <= effectiveR * effectiveR && distSq < bestDistSq)
                {
                    bestDistSq = distSq;
                    best = z;
                }
            }
            return best;
        }

        public static void EnsureAllRegisteredInScene()
        {
            var found = FindObjectsOfType<GrabDropZoneTrigger>();
            for (int i = 0; i < found.Length; i++)
            {
                if (found[i] != null)
                {
                    if (!ActiveRegistry.Contains(found[i]))
                    {
                        ActiveRegistry.Add(found[i]);
                    }
                    GrabDropZoneRegistry.Register(found[i]);
                }
            }
        }

        private void CacheRingScale()
        {
            if (!_scaleCached && ringRenderer != null)
            {
                _baseRingScale = ringRenderer.transform.localScale;
                _scaleCached = true;
            }
        }

        private void ApplyVisuals(float highlight)
        {
            if (ringRenderer == null) return;
            CacheRingScale();

            _mpb ??= new MaterialPropertyBlock();
            ringRenderer.GetPropertyBlock(_mpb);
            _mpb.SetColor(BaseColorId, idleColor);
            _mpb.SetColor(HighlightColorId, highlightColor);
            _mpb.SetFloat(HighlightAmountId, highlight);
            ringRenderer.SetPropertyBlock(_mpb);

            float pop = 1f + highlight * 0.06f + (_acceptFlashTimer > 0f ? Mathf.Sin(_acceptFlashTimer * 18f) * 0.04f : 0f);
            ringRenderer.transform.localScale = new Vector3(_baseRingScale.x * pop, _baseRingScale.y * pop, _baseRingScale.z);
        }
    }
}
