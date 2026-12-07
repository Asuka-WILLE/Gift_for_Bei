using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEngine;

namespace TuanTuanTown.GridBuilding
{
    /// <summary>
    /// Renders the translucent Green/Red ghost mesh preview + ground footprint indicator
    /// when placing or relocating buildings, roads, or sub-grid decorations.
    /// </summary>
    [DisallowMultipleComponent]
    public class PlacementPreviewController : MonoBehaviour
    {
        private static readonly Color ValidBaseColor = new Color(0.20f, 0.94f, 0.56f, 0.45f);
        private static readonly Color ValidRimColor = new Color(0.68f, 1.00f, 0.80f, 0.96f);
        private static readonly Color InvalidBaseColor = new Color(1.00f, 0.28f, 0.30f, 0.52f);
        private static readonly Color InvalidRimColor = new Color(1.00f, 0.65f, 0.65f, 0.98f);

        private GridBuildingConfigSO _config;
        private Material _ghostMat;
        private Material _footprintMat;

        private GameObject _previewRoot;
        private GameObject _ghostVisual;
        private GameObject _footprintQuad;
        private GameObject _frontMarker;
        private GameObject _sourcePrefab;
        private float _meshYawOffset;

        private readonly List<Renderer> _ghostRenderers = new List<Renderer>();
        private Renderer _footprintRenderer;
        private Renderer _frontMarkerRenderer;
        private MaterialPropertyBlock _mpb;

        private Vector3 _targetPos;
        private Quaternion _targetRot = Quaternion.identity;
        private bool _hasTarget;
        private bool _isVisible;
        private bool _lastValid = true;

        public bool IsVisible => _isVisible;
        public bool LastIsValid => _lastValid;

        public void Initialize(GridBuildingConfigSO config)
        {
            _config = config;
            if (_mpb == null) _mpb = new MaterialPropertyBlock();

            if (_config != null && _config.previewGhostMaterial != null)
            {
                _ghostMat = _config.previewGhostMaterial;
            }
            else if (_ghostMat == null)
            {
                var sh = Shader.Find("TuanTuanTown/GridPreviewOverlay") ?? Shader.Find("Universal Render Pipeline/Unlit");
                _ghostMat = new Material(sh);
                _ghostMat.enableInstancing = true;
            }

            if (_config != null && _config.footprintQuadMaterial != null)
            {
                _footprintMat = _config.footprintQuadMaterial;
            }
            else
            {
                _footprintMat = _ghostMat;
            }

            EnsureRoot();
            Hide();
        }

        private void EnsureRoot()
        {
            if (_previewRoot != null) return;

            _previewRoot = new GameObject("PlacementPreviewGhost");
            _previewRoot.transform.SetParent(transform, false);

            var mod = _previewRoot.AddComponent<NavMeshModifier>();
            mod.ignoreFromBuild = true;
            mod.applyToChildren = true;

            _footprintQuad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            _footprintQuad.name = "FootprintQuad";
            _footprintQuad.transform.SetParent(_previewRoot.transform, false);
            _footprintQuad.transform.localPosition = new Vector3(0f, 0.05f, 0f);
            _footprintQuad.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            DestroySafeCollider(_footprintQuad);
            _footprintRenderer = _footprintQuad.GetComponent<Renderer>();
            _footprintRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _footprintRenderer.receiveShadows = false;
            _footprintRenderer.sharedMaterial = _footprintMat;

            _frontMarker = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _frontMarker.name = "FrontDirectionMarker";
            _frontMarker.transform.SetParent(_previewRoot.transform, false);
            _frontMarker.transform.localPosition = new Vector3(0f, 0.08f, -1.0f);
            _frontMarker.transform.localScale = new Vector3(1.2f, 0.06f, 0.24f);
            DestroySafeCollider(_frontMarker);
            _frontMarkerRenderer = _frontMarker.GetComponent<Renderer>();
            _frontMarkerRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _frontMarkerRenderer.receiveShadows = false;
            _frontMarkerRenderer.sharedMaterial = _footprintMat;
        }

        public void Show(GameObject prefab, float meshYawOffset, Vector3 worldCenter, int rotationSteps, Vector2 footprintMeters, bool isValid, bool showFrontArrow)
        {
            EnsureRoot();
            if (prefab != _sourcePrefab || Mathf.Abs(_meshYawOffset - meshYawOffset) > 0.1f)
            {
                RebuildGhostVisual(prefab, meshYawOffset);
            }

            _footprintQuad.transform.localScale = new Vector3(footprintMeters.x, footprintMeters.y, 1f);
            if (_frontMarker != null)
            {
                _frontMarker.SetActive(showFrontArrow);
                if (showFrontArrow)
                {
                    _frontMarker.transform.localPosition = new Vector3(0f, 0.08f, -footprintMeters.y * 0.5f - 0.18f);
                    _frontMarker.transform.localScale = new Vector3(Mathf.Min(1.8f, footprintMeters.x * 0.42f), 0.06f, 0.22f);
                }
            }

            _targetPos = worldCenter;
            _targetRot = Quaternion.Euler(0f, GridMath.StepsToYawDegrees(rotationSteps), 0f);

            if (!_isVisible || !_hasTarget)
            {
                _previewRoot.transform.position = _targetPos;
                _previewRoot.transform.rotation = _targetRot;
                _hasTarget = true;
            }

            _isVisible = true;
            _previewRoot.SetActive(true);
            ApplyValidityTint(isValid);
        }

        public void Hide()
        {
            _isVisible = false;
            _hasTarget = false;
            if (_previewRoot != null) _previewRoot.SetActive(false);
        }

        private void Update()
        {
            if (!_isVisible || !_hasTarget || _previewRoot == null) return;
            float alpha = 1f - Mathf.Exp(-24f * Time.unscaledDeltaTime);
            _previewRoot.transform.position = Vector3.Lerp(_previewRoot.transform.position, _targetPos, alpha);
            _previewRoot.transform.rotation = Quaternion.Slerp(_previewRoot.transform.rotation, _targetRot, alpha);
        }

        private void RebuildGhostVisual(GameObject prefab, float meshYawOffset)
        {
            if (_ghostVisual != null)
            {
                if (Application.isPlaying) Destroy(_ghostVisual);
                else DestroyImmediate(_ghostVisual);
                _ghostVisual = null;
            }
            _ghostRenderers.Clear();
            _sourcePrefab = prefab;
            _meshYawOffset = meshYawOffset;

            if (prefab == null) return;

            _ghostVisual = Instantiate(prefab, _previewRoot.transform, false);
            _ghostVisual.name = "GhostModel";
            _ghostVisual.transform.localPosition = Vector3.zero;
            _ghostVisual.transform.localRotation = Quaternion.Euler(0f, meshYawOffset, 0f);
            _ghostVisual.transform.localScale = Vector3.one;

            var cols = _ghostVisual.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < cols.Length; i++) DestroySafeComponent(cols[i]);

            var navVols = _ghostVisual.GetComponentsInChildren<NavMeshModifierVolume>(true);
            for (int i = 0; i < navVols.Length; i++) DestroySafeComponent(navVols[i]);

            var rends = _ghostVisual.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < rends.Length; i++)
            {
                var r = rends[i];
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
                var mats = r.sharedMaterials;
                for (int m = 0; m < mats.Length; m++) mats[m] = _ghostMat;
                r.sharedMaterials = mats;
                _ghostRenderers.Add(r);
            }
        }

        private void ApplyValidityTint(bool isValid)
        {
            _lastValid = isValid;
            if (_mpb == null) _mpb = new MaterialPropertyBlock();

            Color baseC = isValid ? ValidBaseColor : InvalidBaseColor;
            Color rimC = isValid ? ValidRimColor : InvalidRimColor;
            _mpb.SetColor("_BaseColor", baseC);
            _mpb.SetColor("_RimColor", rimC);

            for (int i = 0; i < _ghostRenderers.Count; i++)
            {
                if (_ghostRenderers[i] != null) _ghostRenderers[i].SetPropertyBlock(_mpb);
            }

            var padMpb = new MaterialPropertyBlock();
            padMpb.SetColor("_BaseColor", new Color(baseC.r, baseC.g, baseC.b, isValid ? 0.34f : 0.44f));
            padMpb.SetColor("_RimColor", rimC);
            if (_footprintRenderer != null) _footprintRenderer.SetPropertyBlock(padMpb);
            if (_frontMarkerRenderer != null) _frontMarkerRenderer.SetPropertyBlock(padMpb);
        }

        private static void DestroySafeCollider(GameObject go)
        {
            var c = go.GetComponent<Collider>();
            DestroySafeComponent(c);
        }

        private static void DestroySafeComponent(Component c)
        {
            if (c == null) return;
            if (Application.isPlaying) Destroy(c);
            else DestroyImmediate(c);
        }
    }
}
