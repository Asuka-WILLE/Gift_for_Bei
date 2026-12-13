using System;
using UnityEngine;

namespace TuanTuanTown.GridBuilding
{
    /// <summary>
    /// Manages the 28x28 primary-cell GPU terrain ground material map (12 cozy procedural URP styles).
    /// Uses a lightweight RGBA32 Texture2D + MaterialPropertyBlock so ground painting runs in a single
    /// draw call with smooth organic edge transitions and never dirties shared material assets on disk.
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public class TownGroundPaintController : MonoBehaviour
    {
        private static readonly int GroundMapId = Shader.PropertyToID("_GroundMap");
        private static readonly int GridOriginId = Shader.PropertyToID("_GridOrigin");
        private static readonly int UseGroundMapId = Shader.PropertyToID("_UseGroundMap");
        private static readonly int GridVisibleId = Shader.PropertyToID("_GridVisible");
        private static readonly int CursorWorldPosId = Shader.PropertyToID("_CursorWorldPos");
        private static readonly int GridFadeRadiusId = Shader.PropertyToID("_GridFadeRadius");
        private static readonly int BoundsRectId = Shader.PropertyToID("_PlayableBoundsMinMax");
        private static readonly int UseBoundsRectId = Shader.PropertyToID("_UseBoundsRect");

        [SerializeField] private Renderer groundRenderer;
        [SerializeField] private int gridWidth = GridConstants.DefaultPrimaryWidth;
        [SerializeField] private int gridHeight = GridConstants.DefaultPrimaryHeight;
        [SerializeField] private Vector3 gridOrigin = new Vector3(-28f, 0f, -28f);
        [SerializeField] private bool showBuildGrid = false;
        [SerializeField] private float gridFadeDuration = 0.15f;
        [SerializeField] private float gridFadeRadius = 8.5f;
        [SerializeField] private byte[] cellMaterials;

        private Texture2D _groundMapTex;
        private Color32[] _pixelBuffer;
        private MaterialPropertyBlock _mpb;
        private GridBuildingConfigSO _config;
        private RectInt? _unlockedRect;
        private Vector4 _worldBounds;
        private Vector3 _cursorWorldPos;
        private float _gridAlpha;
        private float _gridAlphaTarget;
        private bool _gridPropsDirty = true;
        private bool _gridStateInitialized;

        public int GridWidth => gridWidth;
        public int GridHeight => gridHeight;
        public bool ShowBuildGrid => showBuildGrid;
        public int PaintRevision { get; private set; }
        public Renderer GroundRenderer => groundRenderer;
        public Texture2D GroundMapTexture => _groundMapTex;
        public Vector4 GridOriginVector => new Vector4(gridOrigin.x, gridOrigin.z, gridWidth, gridHeight);
        public float GridOpacity => _gridAlpha;
        public Vector3 CursorWorldPos => _cursorWorldPos;

        public void Initialize(Renderer targetGroundRenderer, GridBuildingConfigSO config)
        {
            var previousRenderer = groundRenderer;
            if (targetGroundRenderer != null)
            {
                groundRenderer = targetGroundRenderer;
            }
            else if (groundRenderer == null)
            {
                var go = GameObject.Find("MeadowGround_S4_56x56");
                if (go != null) groundRenderer = go.GetComponent<Renderer>();
            }

            if (config != _config || _groundMapTex == null)
            {
                _config = config;
                if (config != null)
                {
                    gridWidth = Mathf.Max(1, config.primaryGridWidth);
                    gridHeight = Mathf.Max(1, config.primaryGridHeight);
                    gridOrigin = config.gridOrigin;
                }
                _unlockedRect = null;
                if (config != null && config.HasZoneTiers)
                {
                    RectInt core = config.zoneTiers[0].PrimaryRect;
                    var origin = new Vector2(gridOrigin.x, gridOrigin.z);
                    SetUnlockedWorldBounds(origin + (Vector2)core.min * GridConstants.PrimaryCellSize,
                        origin + (Vector2)core.max * GridConstants.PrimaryCellSize);
                }
                UploadTextureAndApply();
            }
            else if (groundRenderer != previousRenderer)
            {
                ApplyPropertyBlock();
            }

            // Keep the serialized target in sync with the live fade state (never re-uploads the map).
            if (!_gridStateInitialized)
            {
                _gridStateInitialized = true;
                _gridAlphaTarget = showBuildGrid ? 1f : 0f;
                _gridAlpha = _gridAlphaTarget;
            }
            ApplyGridProperties();
        }

        public void SetUnlockedWorldBounds(Vector2 min, Vector2 max)
        {
            _worldBounds = new Vector4(min.x, min.y, max.x, max.y);
            var origin = new Vector2(gridOrigin.x, gridOrigin.z);
            Vector2Int first = Vector2Int.RoundToInt((min - origin) / GridConstants.PrimaryCellSize);
            Vector2Int end = Vector2Int.RoundToInt((max - origin) / GridConstants.PrimaryCellSize);
            _unlockedRect = new RectInt(first, end - first);
            ApplyPropertyBlock();
        }

        private bool CanPaint(Vector2Int cell)
        {
            return IsInBounds(cell) && (!_unlockedRect.HasValue || _unlockedRect.Value.Contains(cell));
        }

        private void OnEnable()
        {
            if (groundRenderer == null)
            {
                var go = GameObject.Find("MeadowGround_S4_56x56");
                if (go != null) groundRenderer = go.GetComponent<Renderer>();
            }
            EnsureBuffers();
            UploadTextureAndApply();
        }

        private void OnDestroy()
        {
            if (_groundMapTex != null)
            {
                if (Application.isPlaying) Destroy(_groundMapTex);
                else DestroyImmediate(_groundMapTex);
                _groundMapTex = null;
            }
        }

        private void EnsureBuffers()
        {
            int count = Mathf.Max(1, gridWidth) * Mathf.Max(1, gridHeight);
            if (cellMaterials == null || cellMaterials.Length != count)
            {
                var next = new byte[count];
                if (cellMaterials != null)
                {
                    Array.Copy(cellMaterials, next, Mathf.Min(cellMaterials.Length, count));
                }
                cellMaterials = next;
            }

            if (_pixelBuffer == null || _pixelBuffer.Length != count)
            {
                _pixelBuffer = new Color32[count];
            }

            if (_groundMapTex == null || _groundMapTex.width != gridWidth || _groundMapTex.height != gridHeight)
            {
                if (_groundMapTex != null)
                {
                    if (Application.isPlaying) Destroy(_groundMapTex);
                    else DestroyImmediate(_groundMapTex);
                }

                _groundMapTex = new Texture2D(gridWidth, gridHeight, TextureFormat.RGBA32, false, true);
                _groundMapTex.name = "Runtime_GroundMaterialIndexMap";
                _groundMapTex.filterMode = FilterMode.Point;
                _groundMapTex.wrapMode = TextureWrapMode.Clamp;
                _groundMapTex.hideFlags = HideFlags.DontSave;
            }

            if (_mpb == null) _mpb = new MaterialPropertyBlock();
        }

        public bool IsInBounds(Vector2Int primaryCell)
        {
            return primaryCell.x >= 0 && primaryCell.x < gridWidth &&
                   primaryCell.y >= 0 && primaryCell.y < gridHeight;
        }

        public byte GetCellMaterial(Vector2Int primaryCell)
        {
            EnsureBuffers();
            if (!IsInBounds(primaryCell)) return 0;
            return cellMaterials[primaryCell.y * gridWidth + primaryCell.x];
        }

        public bool PaintCell(Vector2Int primaryCell, byte shaderIndex)
        {
            EnsureBuffers();
            if (!CanPaint(primaryCell)) return false;

            int idx = primaryCell.y * gridWidth + primaryCell.x;
            if (cellMaterials[idx] == shaderIndex) return false;

            cellMaterials[idx] = shaderIndex;
            UploadTextureAndApply();
            return true;
        }

        public int PaintBrush(Vector2Int centerPrimaryCell, int brushSize, byte shaderIndex)
        {
            EnsureBuffers();
            int size = Mathf.Clamp(brushSize, 1, 3);
            int half = size / 2;
            Vector2Int origin = centerPrimaryCell - new Vector2Int(half, half);
            if (_unlockedRect.HasValue && !TownGridData.ContainsRect(_unlockedRect.Value, origin, new Vector2Int(size, size)))
                return 0;
            int minX = origin.x;
            int minZ = origin.y;

            int changed = 0;
            for (int dz = 0; dz < size; dz++)
            {
                for (int dx = 0; dx < size; dx++)
                {
                    int cx = minX + dx;
                    int cz = minZ + dz;
                    if (cx < 0 || cx >= gridWidth || cz < 0 || cz >= gridHeight) continue;

                    int idx = cz * gridWidth + cx;
                    if (cellMaterials[idx] != shaderIndex)
                    {
                        cellMaterials[idx] = shaderIndex;
                        changed++;
                    }
                }
            }

            if (changed > 0)
            {
                UploadTextureAndApply();
            }
            return changed;
        }

        public void FillRect(Vector2Int origin, Vector2Int size, byte shaderIndex)
        {
            EnsureBuffers();
            bool any = false;
            for (int dz = 0; dz < size.y; dz++)
            {
                for (int dx = 0; dx < size.x; dx++)
                {
                    int cx = origin.x + dx;
                    int cz = origin.y + dz;
                    if (!CanPaint(new Vector2Int(cx, cz))) continue;
                    int idx = cz * gridWidth + cx;
                    if (cellMaterials[idx] != shaderIndex)
                    {
                        cellMaterials[idx] = shaderIndex;
                        any = true;
                    }
                }
            }
            if (any) UploadTextureAndApply();
        }

        public void FillAll(byte shaderIndex)
        {
            EnsureBuffers();
            RectInt rect = _unlockedRect ?? new RectInt(0, 0, gridWidth, gridHeight);
            FillRect(rect.position, rect.size, shaderIndex);
        }

        public void ResetToDefault()
        {
            FillAll(0);
        }

        public void SetGridVisible(bool visible)
        {
            showBuildGrid = visible;
            _gridAlphaTarget = visible ? 1f : 0f;
            if (!Application.isPlaying)
            {
                // EditMode (e.g. S4AutomatedReview captures) must apply immediately.
                _gridAlpha = _gridAlphaTarget;
                ApplyGridProperties();
            }
            else
            {
                _gridPropsDirty = true;
            }
        }

        /// <summary>Immediate build-grid opacity (0 = hidden, 1 = fully visible).</summary>
        public void SetGridOpacity(float alpha)
        {
            _gridAlpha = Mathf.Clamp01(alpha);
            _gridAlphaTarget = _gridAlpha;
            showBuildGrid = _gridAlphaTarget > 0.001f;
            ApplyGridProperties();
        }

        /// <summary>Radial build-grid center (world space). Lightweight MPB-only update.</summary>
        public void SetCursorWorldPos(Vector3 worldPos)
        {
            _cursorWorldPos = worldPos;
            ApplyGridProperties();
        }

        private void Update()
        {
            if (!Application.isPlaying) return;
            if (!Mathf.Approximately(_gridAlpha, _gridAlphaTarget))
            {
                float duration = Mathf.Max(0.01f, gridFadeDuration);
                _gridAlpha = Mathf.MoveTowards(_gridAlpha, _gridAlphaTarget, Time.unscaledDeltaTime / duration);
                _gridPropsDirty = true;
            }

            if (_gridPropsDirty)
            {
                _gridPropsDirty = false;
                ApplyGridProperties();
            }
        }

        public byte[] ExportCells()
        {
            EnsureBuffers();
            var copy = new byte[cellMaterials.Length];
            Array.Copy(cellMaterials, copy, cellMaterials.Length);
            return copy;
        }

        public void ImportCells(byte[] data)
        {
            EnsureBuffers();
            Array.Clear(cellMaterials, 0, cellMaterials.Length);
            if (data != null) Array.Copy(data, cellMaterials, Mathf.Min(data.Length, cellMaterials.Length));
            UploadTextureAndApply();
        }

        public void UploadTextureAndApply()
        {
            EnsureBuffers();
            for (int i = 0; i < cellMaterials.Length; i++)
            {
                _pixelBuffer[i] = new Color32(cellMaterials[i], 0, 0, 255);
            }
            _groundMapTex.SetPixels32(_pixelBuffer);
            _groundMapTex.Apply(false, false);
            PaintRevision++;
            ApplyPropertyBlock();
        }

        private void ApplyPropertyBlock()
        {
            if (groundRenderer == null || _groundMapTex == null) return;
            if (_mpb == null) _mpb = new MaterialPropertyBlock();

            groundRenderer.GetPropertyBlock(_mpb);
            _mpb.SetTexture(GroundMapId, _groundMapTex);
            _mpb.SetVector(GridOriginId, new Vector4(gridOrigin.x, gridOrigin.z, gridWidth, gridHeight));
            _mpb.SetFloat(UseGroundMapId, 1f);
            _mpb.SetFloat(GridVisibleId, _gridAlpha);
            _mpb.SetVector(CursorWorldPosId, new Vector4(_cursorWorldPos.x, _cursorWorldPos.y, _cursorWorldPos.z, 0f));
            _mpb.SetFloat(GridFadeRadiusId, Mathf.Max(0.5f, gridFadeRadius));
            _mpb.SetFloat(UseBoundsRectId, _unlockedRect.HasValue ? 1f : 0f);
            if (_unlockedRect.HasValue) _mpb.SetVector(BoundsRectId, _worldBounds);
            groundRenderer.SetPropertyBlock(_mpb);
            _gridPropsDirty = false;
        }

        /// <summary>
        /// Lightweight path used by cursor tracking / grid fade: writes ONLY the two dynamic
        /// properties into the existing property block (never re-uploads the ground index map).
        /// </summary>
        private void ApplyGridProperties()
        {
            if (groundRenderer == null) return;
            if (_mpb == null) _mpb = new MaterialPropertyBlock();

            groundRenderer.GetPropertyBlock(_mpb);
            _mpb.SetFloat(GridVisibleId, _gridAlpha);
            _mpb.SetVector(CursorWorldPosId, new Vector4(_cursorWorldPos.x, _cursorWorldPos.y, _cursorWorldPos.z, 0f));
            groundRenderer.SetPropertyBlock(_mpb);
            _gridPropsDirty = false;
        }
    }
}
