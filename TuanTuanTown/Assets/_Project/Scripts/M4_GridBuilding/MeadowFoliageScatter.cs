using System.Collections.Generic;
using TuanTuanTown.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace TuanTuanTown.GridBuilding
{
    /// <summary>
    /// Lightweight GPU-Instanced 3D grass tuft / tiny wildflower accents for the S4 meadow.
    /// <para>
    /// - Builds low-poly fans of leaning leaves and petalled wildflowers.
    /// - Scatters deterministic pseudo-random instances only inside the unlocked area, on grass
    ///   ground material IDs 0/1/2/3/4, and only on 1.0m sub-cells that are still empty.
    /// - Caches instance matrices in reusable batches of up to 1023 and renders them with
    ///   <see cref="Graphics.DrawMeshInstanced"/> (no shadow casting, zero per-frame GC).
    /// - Marks itself dirty from GridBuildingController / EventBus notifications and rebuilds
    ///   incrementally instead of every frame.
    /// </para>
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public class MeadowFoliageScatter : MonoBehaviour
    {
        private const int MaxInstancesPerBatch = 1023;
        private const int MeshVariantCount = 3; // 0 = lush tuft, 1 = small tuft, 2 = flower tuft
        private const string ShaderName = "TuanTuanTown/MeadowFoliageInstanced";

        private static readonly int GroundMapId = Shader.PropertyToID("_GroundMap");
        private static readonly int GridOriginId = Shader.PropertyToID("_GridOrigin");
        private static readonly int UseGroundMapId = Shader.PropertyToID("_UseGroundMap");
        private static readonly int GrassColorAId = Shader.PropertyToID("_GrassColorA");
        private static readonly int GrassColorBId = Shader.PropertyToID("_GrassColorB");
        private static readonly int ShadowColorId = Shader.PropertyToID("_ShadowColor");
        private static readonly int GlobalTintId = Shader.PropertyToID("_GlobalTint");

        [Header("Scatter")]
        [SerializeField] private bool renderFoliage = true;
        [SerializeField, Range(0f, 1f)] private float density = 0.28f;
        [SerializeField] private float minScale = 0.75f;
        [SerializeField] private float maxScale = 1.30f;
        [SerializeField] private int randomSeed = 20261;

        private GridBuildingController _controller;
        private Material _material;
        private MaterialPropertyBlock _mpb;
        private Mesh[] _meshes;

        private readonly List<Matrix4x4[]>[] _batches = new List<Matrix4x4[]>[MeshVariantCount];
        private readonly int[] _counts = new int[MeshVariantCount];

        private readonly FoundationMap _foundations = new FoundationMap();
        private bool _dirty = true;
        private bool _bound;

        public int InstanceCount { get; private set; }
        public bool HasValidResources => _material != null && _meshes != null;

        // -------------------------------------------------------------------
        // Lifecycle
        // -------------------------------------------------------------------
        private void Awake()
        {
            for (int v = 0; v < MeshVariantCount; v++)
            {
                if (_batches[v] == null) _batches[v] = new List<Matrix4x4[]>(2);
            }
        }

        private void OnEnable()
        {
            if (_batches[0] == null)
            {
                for (int v = 0; v < MeshVariantCount; v++) _batches[v] = new List<Matrix4x4[]>(2);
            }
            EnsureResources();
            Bind();
            RenderPipelineManager.beginCameraRendering += OnBeginCameraRendering;
            _dirty = true;
        }

        private void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= OnBeginCameraRendering;
            Unbind();
        }

        private void OnDestroy()
        {
            Unbind();
            _foundations.Release();
            ReleaseResources();
        }

        private void Update()
        {
            if (_controller == null) return;
            if (_dirty) RebuildNow();
            // EditMode submits from OnBeginCameraRendering so each camera render sees the final data.
            if (Application.isPlaying) DrawNow(null);
        }

        private void OnBeginCameraRendering(ScriptableRenderContext context, Camera camera)
        {
            if (Application.isPlaying) return;
            if (_controller == null) return;
            if (_dirty) RebuildNow();
            // Bind the submission to this camera only (otherwise earlier submissions of the same
            // frame would also be re-rendered by every later camera).
            DrawNow(camera);
        }

        /// <summary>Called by GridBuildingController.EnsureInitialized().</summary>
        public void Initialize(GridBuildingController controller)
        {
            bool changed = !ReferenceEquals(_controller, controller);
            _controller = controller;
            EnsureResources();
            Bind();
            if (changed) MarkDirty();
        }

        /// <summary>Unbinds all EventBus handlers and clears cached instances.</summary>
        public void Shutdown()
        {
            Unbind();
            _foundations.Release();
            for (int v = 0; v < MeshVariantCount; v++) _counts[v] = 0;
            InstanceCount = 0;
            _dirty = true;
        }

        // -------------------------------------------------------------------
        // Dirty tracking (incremental rebuild, never per-frame)
        // -------------------------------------------------------------------
        public void MarkDirty()
        {
            _dirty = true;
        }

        private void Bind()
        {
            if (_bound) return;
            _bound = true;
            EventBus.Subscribe<BuildingPlacedEvent>(OnBuildingPlaced);
            EventBus.Subscribe<BuildingDemolishedEvent>(OnBuildingDemolished);
            EventBus.Subscribe<BuildingRelocatedEvent>(OnBuildingRelocated);
            EventBus.Subscribe<RoadNetworkChangedEvent>(OnRoadNetworkChanged);
            EventBus.Subscribe<DecorChangedEvent>(OnDecorChanged);
            EventBus.Subscribe<GroundMaterialChangedEvent>(OnGroundMaterialChanged);
            EventBus.Subscribe<GameRestoredEvent>(OnGameRestored);
            EventBus.Subscribe<MapBoundsChangedEvent>(OnMapBoundsChanged);
        }

        private void Unbind()
        {
            if (!_bound) return;
            _bound = false;
            EventBus.Unsubscribe<BuildingPlacedEvent>(OnBuildingPlaced);
            EventBus.Unsubscribe<BuildingDemolishedEvent>(OnBuildingDemolished);
            EventBus.Unsubscribe<BuildingRelocatedEvent>(OnBuildingRelocated);
            EventBus.Unsubscribe<RoadNetworkChangedEvent>(OnRoadNetworkChanged);
            EventBus.Unsubscribe<DecorChangedEvent>(OnDecorChanged);
            EventBus.Unsubscribe<GroundMaterialChangedEvent>(OnGroundMaterialChanged);
            EventBus.Unsubscribe<GameRestoredEvent>(OnGameRestored);
            EventBus.Unsubscribe<MapBoundsChangedEvent>(OnMapBoundsChanged);
        }

        private void OnBuildingPlaced(BuildingPlacedEvent evt) => MarkDirty();
        private void OnBuildingDemolished(BuildingDemolishedEvent evt) => MarkDirty();
        private void OnBuildingRelocated(BuildingRelocatedEvent evt) => MarkDirty();
        private void OnRoadNetworkChanged(RoadNetworkChangedEvent evt) => MarkDirty();
        private void OnDecorChanged(DecorChangedEvent evt) => MarkDirty();
        private void OnGroundMaterialChanged(GroundMaterialChangedEvent evt) => MarkDirty();
        private void OnGameRestored(GameRestoredEvent evt) => MarkDirty();
        private void OnMapBoundsChanged(MapBoundsChangedEvent evt) => MarkDirty();

        // -------------------------------------------------------------------
        // Resources
        // -------------------------------------------------------------------
        private void EnsureResources()
        {
            if (_meshes == null)
            {
                _meshes = new Mesh[MeshVariantCount];
                _meshes[0] = BuildTuftMesh("Runtime_MeadowTuft_Lush", 7, 0.095f, 0.27f, 0.11f, 0.12f);
                _meshes[1] = BuildTuftMesh("Runtime_MeadowTuft_Small", 5, 0.075f, 0.18f, 0.15f, 0.095f);
                _meshes[2] = BuildFlowerMesh("Runtime_MeadowTuft_Flower", 0.028f, 0.26f, 0.235f);
            }

            if (_material == null)
            {
                var shader = Shader.Find(ShaderName);
                if (shader == null)
                {
                    return;
                }
                _material = new Material(shader)
                {
                    name = "Runtime_M_MeadowFoliage_S4",
                    enableInstancing = true,
                    hideFlags = HideFlags.DontSave
                };
            }

            if (_mpb == null) _mpb = new MaterialPropertyBlock();
        }

        private void ReleaseResources()
        {
            if (_meshes != null)
            {
                for (int i = 0; i < _meshes.Length; i++)
                {
                    if (_meshes[i] == null) continue;
                    if (Application.isPlaying) Destroy(_meshes[i]);
                    else DestroyImmediate(_meshes[i]);
                    _meshes[i] = null;
                }
                _meshes = null;
            }

            if (_material != null)
            {
                if (Application.isPlaying) Destroy(_material);
                else DestroyImmediate(_material);
                _material = null;
            }
        }

        // -------------------------------------------------------------------
        // Procedural ultra-low-poly meshes (2~3 crossed quads = 4~6 triangles)
        // -------------------------------------------------------------------
        private static Mesh BuildTuftMesh(string meshName, int quadCount, float width, float height, float taper, float lean)
        {
            var vertices = new List<Vector3>(quadCount * 4);
            var normals = new List<Vector3>(quadCount * 4);
            var uvs = new List<Vector2>(quadCount * 4);
            var colors = new List<Color32>(quadCount * 4);
            var triangles = new List<int>(quadCount * 6);

            for (int q = 0; q < quadCount; q++)
            {
                float rad = q * 2.39996f;
                var right = new Vector3(Mathf.Cos(rad), 0f, Mathf.Sin(rad));
                var forward = new Vector3(-Mathf.Sin(rad), 0f, Mathf.Cos(rad));
                float spread = (float)q / quadCount;
                Vector3 root = forward * (.02f + spread*.074f);
                Vector3 topCenter = root + forward * lean * (.46f + spread) + Vector3.up * height * (1f - .52f*spread);
                AppendQuad(vertices, normals, uvs, colors, triangles,
                    root - right * (width * 0.5f), root + right * (width * 0.5f),
                    topCenter - right * (width * taper * 0.5f), topCenter + right * (width * taper * 0.5f),
                    kindFlower: false);
            }

            return FinalizeMesh(meshName, vertices, normals, uvs, colors, triangles);
        }

        private static Mesh BuildFlowerMesh(string meshName, float stalkWidth, float stalkHeight, float blossomSize)
        {
            var vertices = new List<Vector3>(8);
            var normals = new List<Vector3>(8);
            var uvs = new List<Vector2>(8);
            var colors = new List<Color32>(8);
            var triangles = new List<int>(12);

            // Quad 0: thin green stalk
            var right0 = new Vector3(1f, 0f, 0f);
            Vector3 topCenter = Vector3.up * stalkHeight;
            AppendQuad(vertices, normals, uvs, colors, triangles,
                -right0 * (stalkWidth * 0.5f), right0 * (stalkWidth * 0.5f),
                topCenter - right0 * (stalkWidth * 0.3f), topCenter + right0 * (stalkWidth * 0.3f),
                kindFlower: false);

            // Tilt toward the sky so petals are visible even in overhead views.
            var right1 = Vector3.right;
            Vector3 petalAxis = new Vector3(0, .59f, .81f);
            Vector3 center = topCenter;
            for (int i = -1; i <= 1; i += 2)
            {
                Vector3 tip = new Vector3(i * .126f, .142f, .06f);
                AppendQuad(vertices, normals, uvs, colors, triangles,
                    Vector3.back*.042f, Vector3.forward*.042f,
                    tip - Vector3.forward*.009f, tip + Vector3.forward*.009f, false);
            }
            AppendQuad(vertices, normals, uvs, colors, triangles,
                center - right1 * (blossomSize * 0.5f) - petalAxis * (blossomSize * 0.5f),
                center + right1 * (blossomSize * 0.5f) - petalAxis * (blossomSize * 0.5f),
                center - right1 * (blossomSize * 0.5f) + petalAxis * (blossomSize * 0.5f),
                center + right1 * (blossomSize * 0.5f) + petalAxis * (blossomSize * 0.5f),
                kindFlower: true);

            return FinalizeMesh(meshName, vertices, normals, uvs, colors, triangles);
        }

        private static void AppendQuad(
            List<Vector3> vertices, List<Vector3> normals, List<Vector2> uvs, List<Color32> colors, List<int> triangles,
            Vector3 bottomLeft, Vector3 bottomRight, Vector3 topLeft, Vector3 topRight, bool kindFlower)
        {
            int baseIndex = vertices.Count;
            vertices.Add(bottomLeft);
            vertices.Add(bottomRight);
            vertices.Add(topLeft);
            vertices.Add(topRight);

            for (int i = 0; i < 4; i++) normals.Add(Vector3.up);

            uvs.Add(new Vector2(0f, 0f));
            uvs.Add(new Vector2(1f, 0f));
            uvs.Add(new Vector2(0f, 1f));
            uvs.Add(new Vector2(1f, 1f));

            // R = kind (0 blade / 1 blossom disc), G = wind sway weight (0 root .. 1 tip)
            byte kind = kindFlower ? (byte)255 : (byte)0;
            colors.Add(new Color32(kind, kindFlower ? (byte)255 : (byte)0, 0, 255));
            colors.Add(new Color32(kind, kindFlower ? (byte)255 : (byte)0, 0, 255));
            colors.Add(new Color32(kind, 255, 0, 255));
            colors.Add(new Color32(kind, 255, 0, 255));

            triangles.Add(baseIndex + 0);
            triangles.Add(baseIndex + 1);
            triangles.Add(baseIndex + 2);
            triangles.Add(baseIndex + 2);
            triangles.Add(baseIndex + 1);
            triangles.Add(baseIndex + 3);
        }

        private static Mesh FinalizeMesh(string meshName, List<Vector3> vertices, List<Vector3> normals,
            List<Vector2> uvs, List<Color32> colors, List<int> triangles)
        {
            var mesh = new Mesh { name = meshName, hideFlags = HideFlags.DontSave };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0, true);
            mesh.RecalculateBounds();
            mesh.UploadMeshData(false);
            return mesh;
        }

        // -------------------------------------------------------------------
        // Deterministic rebuild
        // -------------------------------------------------------------------
        private void RebuildNow()
        {
            _dirty = false;
            for (int v = 0; v < MeshVariantCount; v++)
            {
                if (_batches[v] == null) _batches[v] = new List<Matrix4x4[]>(2);
                _counts[v] = 0;
            }

            if (_controller == null)
            {
                InstanceCount = 0;
                return;
            }

            TownGridData grid = _controller.Grid;
            TownGroundPaintController paint = _controller.GroundPaintController;
            if (grid == null || paint == null)
            {
                InstanceCount = 0;
                return;
            }

            _foundations.Rebuild(_controller);
            RectInt unlocked = grid.UnlockedPrimaryRect;
            int scale = GridConstants.SubCellsPerPrimary;
            int ux0 = unlocked.x * scale;
            int uz0 = unlocked.y * scale;
            int ux1 = (unlocked.x + unlocked.width) * scale;
            int uz1 = (unlocked.y + unlocked.height) * scale;
            int sx0 = 0;
            int sz0 = 0;
            int sx1 = grid.SubWidth;
            int sz1 = grid.SubHeight;

            Vector3 origin = grid.Origin;
            int totalSubCells = grid.SubWidth * grid.SubHeight;
            float baseDens = Mathf.Clamp01(density * 2.65f);
            float unlockedScale = totalSubCells > 40000
                ? 0.46f
                : (totalSubCells > 16000 ? Mathf.Clamp(16000f / totalSubCells, 0.38f, 1f) : 1f);
            float outerScale = totalSubCells > 40000
                ? 0.14f
                : unlockedScale * 0.48f;
            float sMin = Mathf.Max(0.1f, minScale);
            float sMax = Mathf.Max(sMin, maxScale);
            const int MaxTotalFoliageInstances = 14000;

            for (int sz = sz0; sz < sz1; sz++)
            {
                int pz = sz / scale;
                bool inUnlockedZ = sz >= uz0 && sz < uz1;
                for (int sx = sx0; sx < sx1; sx++)
                {
                    if (_counts[0] + _counts[1] + _counts[2] >= MaxTotalFoliageInstances) break;
                    int px = sx / scale;
                    byte groundId = paint.GetCellMaterial(new Vector2Int(px, pz));
                    if (groundId > 4) continue; // Meadow, flowering ground and low moss.

                    TownGridData.SubCellData cell = grid.GetSubCell(sx, sz);
                    if (cell.BaseKind != GridOccupantKind.Empty || cell.RoadOverlayInstanceId != 0) continue;

                    bool inUnlocked = inUnlockedZ && sx >= ux0 && sx < ux1;
                    bool verge = sx > 0 && sz > 0 && sx+1 < grid.SubWidth && sz+1 < grid.SubHeight &&
                        (grid.GetSubCell(sx+1,sz).BaseKind != GridOccupantKind.Empty ||
                         grid.GetSubCell(sx-1,sz).BaseKind != GridOccupantKind.Empty ||
                         grid.GetSubCell(sx,sz+1).BaseKind != GridOccupantKind.Empty ||
                         grid.GetSubCell(sx,sz-1).BaseKind != GridOccupantKind.Empty);
                    float patch = Rand01(sx/3, sz/3, 9);
                    float cellDens = baseDens * (inUnlocked ? unlockedScale : outerScale);
                    if (Rand01(sx, sz, 1) >= cellDens * (verge ? 1.28f : .42f + .83f*patch)) continue;

                    float jx = 0.12f + Rand01(sx, sz, 2) * 0.76f;
                    float jz = 0.12f + Rand01(sx, sz, 3) * 0.76f;
                    float yaw = Rand01(sx, sz, 4) * 360f;
                    float s = Mathf.Lerp(sMin, sMax, Rand01(sx, sz, 5));
                    float pick = Rand01(sx, sz, 6);
                    float flowerChance = groundId == 2 ? .45f : groundId == 1 ? .31f : .125f;
                    int variant = groundId == 4 ? 1 : pick < flowerChance ? 2 : (pick < .58f ? 1 : 0);

                    Vector3 pos = new Vector3(
                        origin.x + (sx + jx) * GridConstants.SubCellSize,
                        origin.y,
                        origin.z + (sz + jz) * GridConstants.SubCellSize);

                    AddInstance(variant, Matrix4x4.TRS(pos, Quaternion.Euler(0f, yaw, 0f), Vector3.one*s));
                    if (variant == 2 || patch > .64f)
                    {
                        // Satellite tufts stay inside their unoccupied cell, even beside a path.
                        var side = new Vector3(jx < .5f ? .26f : -.26f, 0, jz < .5f ? .14f : -.14f);
                        AddInstance(1, Matrix4x4.TRS(pos + side, Quaternion.Euler(0,yaw+76,0), Vector3.one*s*.85f));
                    }
                }
            }

            InstanceCount = _counts[0] + _counts[1] + _counts[2];
        }

        private void AddInstance(int variant, Matrix4x4 matrix)
        {
            List<Matrix4x4[]> batches = _batches[variant];
            int count = _counts[variant];
            int batchIndex = count / MaxInstancesPerBatch;
            if (batchIndex >= batches.Count) batches.Add(new Matrix4x4[MaxInstancesPerBatch]);
            batches[batchIndex][count % MaxInstancesPerBatch] = matrix;
            _counts[variant] = count + 1;
        }

        private float Rand01(int sx, int sz, int salt)
        {
            unchecked
            {
                uint h = (uint)(sx * 73856093) ^ (uint)(sz * 19349663) ^ (uint)((salt + randomSeed) * 83492791);
                h ^= h >> 16;
                h *= 0x7feb352dU;
                h ^= h >> 15;
                h *= 0x846ca68bU;
                h ^= h >> 16;
                return (h & 0xFFFFFF) / 16777216f;
            }
        }

        // -------------------------------------------------------------------
        // Rendering
        // -------------------------------------------------------------------
        private void DrawNow(Camera camera)
        {
            if (!renderFoliage || _material == null || _meshes == null) return;
            if (_controller == null) return;

            SyncGroundProperties();

            int layer = gameObject.layer;
            for (int v = 0; v < MeshVariantCount; v++)
            {
                int count = _counts[v];
                if (count <= 0) continue;
                List<Matrix4x4[]> batches = _batches[v];
                int offset = 0;
                for (int b = 0; b < batches.Count && offset < count; b++)
                {
                    int n = Mathf.Min(MaxInstancesPerBatch, count - offset);
                    Graphics.DrawMeshInstanced(
                        _meshes[v], 0, _material, batches[b], n, _mpb,
                        ShadowCastingMode.Off, true, layer, camera, LightProbeUsage.Off);
                    offset += n;
                }
            }
        }

        private void SyncGroundProperties()
        {
            TownGroundPaintController paint = _controller.GroundPaintController;
            if (paint == null) return;
            if (_mpb == null) _mpb = new MaterialPropertyBlock();

            Texture2D map = paint.GroundMapTexture;
            _mpb.SetFloat(UseGroundMapId, map != null ? 1f : 0f);
            if (map != null) _mpb.SetTexture(GroundMapId, map);
            _mpb.SetVector(GridOriginId, paint.GridOriginVector);

            Material groundMat = paint.GroundRenderer != null ? paint.GroundRenderer.sharedMaterial : null;
            if (groundMat == null) return;
            if (groundMat.HasProperty(GrassColorAId)) _mpb.SetColor(GrassColorAId, groundMat.GetColor(GrassColorAId));
            if (groundMat.HasProperty(GrassColorBId)) _mpb.SetColor(GrassColorBId, groundMat.GetColor(GrassColorBId));
            if (groundMat.HasProperty(ShadowColorId)) _mpb.SetColor(ShadowColorId, groundMat.GetColor(ShadowColorId));
            if (groundMat.HasProperty(GlobalTintId)) _mpb.SetColor(GlobalTintId, groundMat.GetColor(GlobalTintId));
        }
    }
}
