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

        [SerializeField] private Renderer groundRenderer;
        [SerializeField] private int gridWidth = GridConstants.DefaultPrimaryWidth;
        [SerializeField] private int gridHeight = GridConstants.DefaultPrimaryHeight;
        [SerializeField] private Vector3 gridOrigin = new Vector3(-28f, 0f, -28f);
        [SerializeField] private bool showBuildGrid = true;
        [SerializeField] private byte[] cellMaterials;

        private Texture2D _groundMapTex;
        private Color32[] _pixelBuffer;
        private MaterialPropertyBlock _mpb;

        public int GridWidth => gridWidth;
        public int GridHeight => gridHeight;
        public bool ShowBuildGrid => showBuildGrid;

        public void Initialize(Renderer targetGroundRenderer, GridBuildingConfigSO config)
        {
            if (targetGroundRenderer != null)
            {
                groundRenderer = targetGroundRenderer;
            }
            else if (groundRenderer == null)
            {
                var go = GameObject.Find("MeadowGround_S4_56x56");
                if (go != null) groundRenderer = go.GetComponent<Renderer>();
            }

            if (config != null)
            {
                gridWidth = Mathf.Max(1, config.primaryGridWidth);
                gridHeight = Mathf.Max(1, config.primaryGridHeight);
                gridOrigin = config.gridOrigin;
            }

            EnsureBuffers();
            UploadTextureAndApply();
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
            if (!IsInBounds(primaryCell)) return false;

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
            int minX = centerPrimaryCell.x - half;
            int minZ = centerPrimaryCell.y - half;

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
                    if (cx < 0 || cx >= gridWidth || cz < 0 || cz >= gridHeight) continue;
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
            for (int i = 0; i < cellMaterials.Length; i++)
            {
                cellMaterials[i] = shaderIndex;
            }
            UploadTextureAndApply();
        }

        public void ResetToDefault()
        {
            FillAll(0);
        }

        public void SetGridVisible(bool visible)
        {
            showBuildGrid = visible;
            ApplyPropertyBlock();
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
            if (data == null || data.Length == 0)
            {
                ResetToDefault();
                return;
            }

            Array.Clear(cellMaterials, 0, cellMaterials.Length);
            Array.Copy(data, cellMaterials, Mathf.Min(data.Length, cellMaterials.Length));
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
            _mpb.SetFloat(GridVisibleId, showBuildGrid ? 1f : 0f);
            groundRenderer.SetPropertyBlock(_mpb);
        }
    }
}
