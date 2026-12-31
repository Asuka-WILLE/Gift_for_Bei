using Unity.AI.Navigation;
using UnityEngine;

namespace TuanTuanTown.GridBuilding
{
    /// <summary>
    /// Runtime instance of a Pack1 environment decoration (1.0m sub-grid or 2m+ prop).
    /// Supports Q-bounce placement pop, 90 deg rotation, and optional NavMesh blocking.
    /// </summary>
    [DisallowMultipleComponent]
    public class PlacedDecorInstance : MonoBehaviour
    {
        [SerializeField, HideInInspector] private int instanceId;
        [SerializeField, HideInInspector] private DecorDefinitionSO definition;
        [SerializeField, HideInInspector] private Vector2Int subOrigin;
        [SerializeField, HideInInspector] private int rotationSteps;
        [SerializeField, HideInInspector] private GameObject _visualGo;
        [SerializeField, HideInInspector] private BoxCollider _pickCollider;
        [SerializeField, HideInInspector] private NavMeshModifierVolume _navObstacle;

        public int InstanceId { get => instanceId; private set => instanceId = value; }
        public DecorDefinitionSO Definition { get => definition; private set => definition = value; }
        public Vector2Int SubOrigin { get => subOrigin; private set => subOrigin = value; }
        public int RotationSteps { get => rotationSteps; private set => rotationSteps = value; }

        private float _bounceElapsed = 99f;
        private const float BounceDuration = 0.35f;

        public void RehydrateRuntime(int assignedId)
        {
            InstanceId = assignedId;
            if (_pickCollider == null) _pickCollider = GetComponent<BoxCollider>();
            if (_navObstacle == null) _navObstacle = GetComponent<NavMeshModifierVolume>();
            if (_visualGo == null)
            {
                for (int i = 0; i < transform.childCount; i++)
                {
                    var child = transform.GetChild(i);
                    if (!child.name.StartsWith("NavPier_", System.StringComparison.Ordinal))
                    {
                        _visualGo = child.gameObject;
                        break;
                    }
                }
            }
            if (_visualGo != null)
            {
                _visualGo.transform.localScale = Vector3.one;
                var childCols = _visualGo.GetComponentsInChildren<Collider>(true);
                for (int i = 0; i < childCols.Length; i++) childCols[i].enabled = false;
            }
            if(Definition!=null) LeisureModels.Furnish(_visualGo,Definition.decorId);
            ConfigureNavigationAndColliders();
        }

        public bool BlocksNavigation => (Definition != null && Definition.blocksNavigation) ||
            (_navObstacle != null && _navObstacle.enabled) || transform.Find("NavPier_L") != null;

        public Vector2Int RotatedSubSize =>
            Definition != null
                ? GridMath.GetRotatedSize(Definition.subFootprint, RotationSteps)
                : Vector2Int.one;

        public void Initialize(int instanceId, DecorDefinitionSO definition, Vector2Int subOrigin, int rotationSteps, Vector3 worldCenter)
        {
            InstanceId = instanceId;
            Definition = definition;
            SubOrigin = subOrigin;
            RotationSteps = GridMath.NormalizeRotationSteps(rotationSteps);

            transform.position = worldCenter;
            transform.rotation = Quaternion.Euler(0f, GridMath.StepsToYawDegrees(RotationSteps), 0f);

            var mod = gameObject.GetComponent<NavMeshModifier>();
            if (mod == null) mod = gameObject.AddComponent<NavMeshModifier>();
            mod.ignoreFromBuild = true;
            mod.applyToChildren = true;

            _pickCollider = gameObject.GetComponent<BoxCollider>();
            if (_pickCollider == null) _pickCollider = gameObject.AddComponent<BoxCollider>();
            float sx = Mathf.Max(0.85f, definition.subFootprint.x * GridConstants.SubCellSize - 0.1f);
            float sz = Mathf.Max(0.85f, definition.subFootprint.y * GridConstants.SubCellSize - 0.1f);
            _pickCollider.center = new Vector3(0f, 0.9f, 0f);
            _pickCollider.size = new Vector3(sx, 1.8f, sz);

            if (definition.prefab != null)
            {
                _visualGo = Instantiate(definition.prefab, transform, false);
                _visualGo.name = definition.decorId;
                _visualGo.transform.localPosition = Vector3.zero;
                _visualGo.transform.localRotation = Quaternion.Euler(0f, definition.meshYawOffset, 0f);
                _visualGo.transform.localScale = Vector3.one;

                var childCols = _visualGo.GetComponentsInChildren<Collider>(true);
                for (int i = 0; i < childCols.Length; i++) childCols[i].enabled = false;
            }

            if(Definition!=null) LeisureModels.Furnish(_visualGo,Definition.decorId);
            ConfigureNavigationAndColliders();
            _bounceElapsed = 0f;
        }

        private void ConfigureNavigationAndColliders()
        {
            if (definition == null) return;

            ClearExistingPierHelpers();

            if (_pickCollider == null) _pickCollider = gameObject.AddComponent<BoxCollider>();
            float defaultSx = Mathf.Max(0.85f, definition.subFootprint.x * GridConstants.SubCellSize - 0.1f);
            float defaultSz = Mathf.Max(0.85f, definition.subFootprint.y * GridConstants.SubCellSize - 0.1f);

            bool hasBounds = TryComputeLocalVisualBounds(out Bounds localBounds);
            string id = definition.decorId ?? string.Empty;

            bool isBridge = id == "E_Terrain_BrookBridge";
            bool isArch =
                id == "E_Lamp_FestivalArch" ||
                id == "E_Flower_Archway" ||
                id == "E_Lamp_CommercialString";

            bool isCritter =
                id.StartsWith("N_", System.StringComparison.Ordinal) ||
                definition.critterMotion != CritterMotionStyle.None;

            if (isBridge)
            {
                if (_navObstacle != null) _navObstacle.enabled = false;
                // Keep a thin walkable deck slab on root (top <= 0.10m) so clicking works in diorama mode
                // WITHOUT blocking First-Person camera/hands (y >= 0.35m) walking across the bridge (P1-11).
                _pickCollider.enabled = true;
                float bx = hasBounds ? localBounds.size.x : defaultSx;
                float bz = hasBounds ? localBounds.size.z : defaultSz;
                float by = hasBounds ? Mathf.Max(0.45f, localBounds.size.y) : 0.85f;
                float cx = hasBounds ? localBounds.center.x : 0f;
                float cz = hasBounds ? localBounds.center.z : 0f;
                float deckTopY = hasBounds ? Mathf.Clamp(localBounds.min.y + 0.08f, 0.02f, 0.10f) : 0.06f;
                const float deckThickness = 0.12f;
                _pickCollider.center = new Vector3(cx, deckTopY - deckThickness * 0.5f, cz);
                _pickCollider.size = new Vector3(bx, deckThickness, bz);

                // Side parapet blockers along the shorter width axis so the bridge deck stays walkable end-to-end
                // while providing accurate railing collision & NavMesh carving on both sides (P1-11).
                bool spanAlongZ = bz >= bx;
                float deckW = spanAlongZ ? bx : bz;
                float deckL = spanAlongZ ? bz : bx;
                float halfOffset = Mathf.Max(0.78f, deckW * 0.5f - 0.16f);
                float railH = Mathf.Clamp(by, 0.85f, 1.45f);
                if (spanAlongZ)
                {
                    CreateNavPier("NavPier_L", new Vector3(cx - halfOffset, 0f, cz), 0.32f, Mathf.Max(2.2f, by + 0.8f), deckL, railH);
                    CreateNavPier("NavPier_R", new Vector3(cx + halfOffset, 0f, cz), 0.32f, Mathf.Max(2.2f, by + 0.8f), deckL, railH);
                }
                else
                {
                    CreateNavPier("NavPier_L", new Vector3(cx, 0f, cz - halfOffset), deckL, Mathf.Max(2.2f, by + 0.8f), 0.32f, railH);
                    CreateNavPier("NavPier_R", new Vector3(cx, 0f, cz + halfOffset), deckL, Mathf.Max(2.2f, by + 0.8f), 0.32f, railH);
                }
                return;
            }

            if (isArch)
            {
                if (_navObstacle != null) _navObstacle.enabled = false;

                // Keep central roadway walkable; anchor piers symmetrically from post geometry (~0.45m from edges)
                float halfSpanX = hasBounds
                    ? Mathf.Clamp(localBounds.extents.x - 0.24f, 0.92f, 2.50f)
                    : Mathf.Clamp(definition.subFootprint.x * GridConstants.SubCellSize * 0.42f, 0.92f, 2.50f);
                float pierDepth = hasBounds
                    ? Mathf.Clamp(Mathf.Min(localBounds.size.z, 0.95f) + 0.08f, 0.44f, definition.subFootprint.y * GridConstants.SubCellSize + 0.20f)
                    : Mathf.Clamp(defaultSz, 0.48f, 2.00f);
                float pierHeight = hasBounds ? Mathf.Max(2.20f, localBounds.size.y) : 2.60f;
                float pierCenterZ = hasBounds ? localBounds.center.z : 0f;

                _pickCollider.enabled = false;
                CreateNavPier("NavPier_L", new Vector3(-halfSpanX, 0f, pierCenterZ), 0.48f, pierHeight, pierDepth);
                CreateNavPier("NavPier_R", new Vector3(halfSpanX, 0f, pierCenterZ), 0.48f, pierHeight, pierDepth);

                // Overhead lintel collision proxy (high clearance >= 2.20m so Tuanzi/NavMesh pass underneath freely while FP camera/hands respect overhead beam)
                float beamY = hasBounds ? Mathf.Max(2.35f, localBounds.max.y - 0.22f) : 2.50f;
                CreateOverheadCamProxy("CamProxy_ArchBeam", new Vector3(0f, beamY, pierCenterZ), new Vector3(halfSpanX * 2f + 0.48f, 0.34f, Mathf.Max(0.36f, pierDepth * 0.72f)));
                return;
            }

            if (isCritter)
            {
                _pickCollider.enabled = true;
                float px = hasBounds ? Mathf.Clamp(localBounds.size.x + 0.14f, 0.54f, 1.50f) : 0.65f;
                float py = hasBounds ? Mathf.Clamp(localBounds.size.y + 0.10f, 0.70f, 1.90f) : 0.95f;
                float pz = hasBounds ? Mathf.Clamp(localBounds.size.z + 0.14f, 0.54f, 1.50f) : 0.65f;
                float ccx = hasBounds ? localBounds.center.x : 0f;
                float ccz = hasBounds ? localBounds.center.z : 0f;
                _pickCollider.center = new Vector3(ccx, py * 0.5f, ccz);
                _pickCollider.size = new Vector3(px, py, pz);

                // Fit NavMesh obstruction to actual animal trunk bounds + generous wobble/graze/hop motion margin (P1-11)
                float navPx = hasBounds ? Mathf.Clamp(localBounds.size.x + 0.30f, 0.68f, 1.75f) : 0.72f;
                float navPz = hasBounds ? Mathf.Clamp(localBounds.size.z + 0.30f, 0.68f, 1.75f) : 0.72f;
                if (_navObstacle == null) _navObstacle = gameObject.AddComponent<NavMeshModifierVolume>();
                _navObstacle.enabled = true;
                _navObstacle.area = GridConstants.NotWalkableAreaIndex;
                _navObstacle.center = new Vector3(ccx, 0.90f, ccz);
                _navObstacle.size = new Vector3(navPx, 3.00f, navPz); // minY = -0.60f
                return;
            }

            _pickCollider.enabled = true;
            float colW = hasBounds ? Mathf.Clamp(localBounds.size.x + 0.06f, 0.45f, Mathf.Max(defaultSx, localBounds.size.x + 0.12f)) : defaultSx;
            float colH = hasBounds ? Mathf.Clamp(localBounds.size.y, 0.70f, 6.0f) : 1.80f;
            float colD = hasBounds ? Mathf.Clamp(localBounds.size.z + 0.06f, 0.45f, Mathf.Max(defaultSz, localBounds.size.z + 0.12f)) : defaultSz;
            float colCx = hasBounds ? localBounds.center.x : 0f;
            float colCz = hasBounds ? localBounds.center.z : 0f;
            _pickCollider.center = new Vector3(colCx, colH * 0.5f, colCz);
            _pickCollider.size = new Vector3(colW, colH, colD);

            bool isLadder = id.Contains("Ladder");
            bool isSolidProp = isLadder || IsSolidNavObstacleId(id);
            bool isCanopyFoliage = id.Contains("Tree") || id.Contains("Bush") || id.Contains("Flower");
            bool shouldBlockNav = definition.blocksNavigation || isSolidProp;
            if (shouldBlockNav)
            {
                if (_navObstacle == null) _navObstacle = gameObject.AddComponent<NavMeshModifierVolume>();
                _navObstacle.enabled = true;
                _navObstacle.area = GridConstants.NotWalkableAreaIndex;

                float footX = definition.subFootprint.x * GridConstants.SubCellSize;
                float footZ = definition.subFootprint.y * GridConstants.SubCellSize;
                // Solid props & ladders expand NavMesh carve to full visual bounds (so overhanging geometry never pokes out),
                // while canopy trees stay tight around their trunk footprint (P1-11).
                float maxFootX = (!isCanopyFoliage && hasBounds)
                    ? Mathf.Min(Mathf.Max(footX + 0.24f, localBounds.size.x + 0.18f), footX + 1.20f)
                    : footX + 0.20f;
                float maxFootZ = (!isCanopyFoliage && hasBounds)
                    ? Mathf.Min(Mathf.Max(footZ + 0.24f, localBounds.size.z + 0.18f), footZ + 1.20f)
                    : footZ + 0.20f;
                float navPad = isLadder ? 0.16f : 0.12f;
                float navW = (hasBounds && !isCanopyFoliage)
                    ? Mathf.Max(definition.navBlockSize.x, localBounds.size.x + navPad)
                    : Mathf.Max(0.45f, definition.navBlockSize.x);
                float navD = (hasBounds && !isCanopyFoliage)
                    ? Mathf.Max(definition.navBlockSize.z, localBounds.size.z + navPad)
                    : Mathf.Max(0.45f, definition.navBlockSize.z);
                navW = Mathf.Clamp(navW, 0.45f, maxFootX);
                navD = Mathf.Clamp(navD, 0.45f, maxFootZ);

                float topH = Mathf.Max(2.20f, definition.navBlockSize.y, hasBounds ? localBounds.max.y : 1.80f);
                const float minY = -0.60f;
                float totalH = topH - minY;
                _navObstacle.center = new Vector3(colCx, minY + totalH * 0.5f, colCz);
                _navObstacle.size = new Vector3(navW, totalH, navD);
            }
            else if (_navObstacle != null)
            {
                _navObstacle.enabled = false;
            }
        }

        private static bool IsSolidNavObstacleId(string decorId)
        {
            if (string.IsNullOrEmpty(decorId)) return false;
            return decorId.Contains("Ladder") ||
                   decorId.Contains("Fence") ||
                   decorId.Contains("Bench") ||
                   decorId.Contains("Stall") ||
                   decorId.Contains("Cart") ||
                   decorId.Contains("Well") ||
                   decorId.Contains("Gazebo") ||
                   decorId.Contains("Barrel") ||
                   decorId.Contains("Crate") ||
                   decorId.Contains("Lamp") ||
                   decorId.Contains("Sign") ||
                   decorId.Contains("Fountain") ||
                   decorId.Contains("Statue") ||
                   decorId.Contains("Planter");
        }

        private void ClearExistingPierHelpers()
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                var child = transform.GetChild(i);
                if (child.name.StartsWith("NavPier_", System.StringComparison.Ordinal) ||
                    child.name.StartsWith("CamProxy_", System.StringComparison.Ordinal))
                {
                    if (Application.isPlaying) Destroy(child.gameObject);
                    else DestroyImmediate(child.gameObject);
                }
            }
        }

        private void CreateNavPier(string pierName, Vector3 localPos, float width, float height, float depth, float colliderHeightOverride = -1f)
        {
            var go = new GameObject(pierName);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(localPos.x, 0f, localPos.z);

            var vol = go.AddComponent<NavMeshModifierVolume>();
            vol.area = GridConstants.NotWalkableAreaIndex;
            const float minY = -0.60f;
            float totalH = Mathf.Max(2.40f, height) - minY;
            vol.center = new Vector3(0f, minY + totalH * 0.5f, 0f);
            vol.size = new Vector3(width, totalH, depth);

            float colH = colliderHeightOverride > 0.1f ? colliderHeightOverride : Mathf.Max(1.80f, height);
            var col = go.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, colH * 0.5f, 0f);
            col.size = new Vector3(width, colH, depth);
        }

        private void CreateOverheadCamProxy(string proxyName, Vector3 localCenter, Vector3 size)
        {
            var go = new GameObject(proxyName);
            go.layer = 2; // Ignore Raycast (ignored by diorama click-pick, hit by FP camera/hand collision)
            go.transform.SetParent(transform, false);
            go.transform.localPosition = Vector3.zero;
            var col = go.AddComponent<BoxCollider>();
            col.center = localCenter;
            col.size = size;
        }

        private bool TryComputeLocalVisualBounds(out Bounds localBounds)
        {
            localBounds = default;
            if (_visualGo == null) return false;
            var filters = _visualGo.GetComponentsInChildren<MeshFilter>(true);
            bool any = false;
            Matrix4x4 rootInv = transform.worldToLocalMatrix;

            for (int i = 0; i < filters.Length; i++)
            {
                var mf = filters[i];
                if (mf == null || mf.sharedMesh == null) continue;
                var r = mf.GetComponent<Renderer>();
                if (r != null && !r.enabled) continue;

                Bounds b = mf.sharedMesh.bounds;
                Matrix4x4 toRoot = rootInv * mf.transform.localToWorldMatrix;
                for (int cx = -1; cx <= 1; cx += 2)
                for (int cy = -1; cy <= 1; cy += 2)
                for (int cz = -1; cz <= 1; cz += 2)
                {
                    Vector3 corner = b.center + Vector3.Scale(b.extents, new Vector3(cx, cy, cz));
                    Vector3 localPt = toRoot.MultiplyPoint3x4(corner);
                    if (!any)
                    {
                        localBounds = new Bounds(localPt, Vector3.zero);
                        any = true;
                    }
                    else
                    {
                        localBounds.Encapsulate(localPt);
                    }
                }
            }
            return any;
        }

        private void Update()
        {
            if (_visualGo == null) return;

            if (_bounceElapsed < BounceDuration)
            {
                _bounceElapsed += Time.deltaTime;
                float t = Mathf.Clamp01(_bounceElapsed / BounceDuration);
                _visualGo.transform.localScale = PlacedBuildingInstance.EvaluateQBounceScale(t, 1.12f);
                if (t >= 1f) _visualGo.transform.localScale = Vector3.one;
                return;
            }

            if (!Application.isPlaying || definition == null || definition.critterMotion == CritterMotionStyle.None)
            {
                return;
            }

            float phase = (instanceId * 1.73f) + Time.time;
            float baseYaw = definition.meshYawOffset;

            switch (definition.critterMotion)
            {
                case CritterMotionStyle.BirdHop:
                {
                    float cycle = Mathf.Repeat(phase * 0.42f, 1f);
                    float hop = cycle < 0.22f ? Mathf.Sin((cycle / 0.22f) * Mathf.PI) : 0f;
                    float y = hop * 0.14f;
                    float stretch = 1f + hop * 0.08f;
                    float squash = 1f / Mathf.Sqrt(stretch);
                    float peck = Mathf.Sin(phase * 3.1f) * 4.5f;
                    _visualGo.transform.localPosition = new Vector3(0f, y, 0f);
                    _visualGo.transform.localRotation = Quaternion.Euler(peck, baseYaw + Mathf.Sin(phase * 0.9f) * 7f, 0f);
                    _visualGo.transform.localScale = new Vector3(squash, stretch, squash);
                    break;
                }
                case CritterMotionStyle.PetBreatheAndWiggle:
                {
                    float breathe = Mathf.Sin(phase * 2.4f) * 0.032f;
                    float cycle = Mathf.Repeat(phase * 0.28f, 1f);
                    float hop = cycle < 0.16f ? Mathf.Sin((cycle / 0.16f) * Mathf.PI) : 0f;
                    float wag = Mathf.Sin(phase * 5.2f) * (hop > 0.01f ? 6.5f : 2.2f);
                    _visualGo.transform.localPosition = new Vector3(0f, hop * 0.09f, 0f);
                    _visualGo.transform.localRotation = Quaternion.Euler(0f, baseYaw + wag, Mathf.Sin(phase * 2.4f) * 1.8f);
                    _visualGo.transform.localScale = new Vector3(1f - breathe * 0.5f, 1f + breathe + hop * 0.06f, 1f - breathe * 0.5f);
                    break;
                }
                case CritterMotionStyle.FarmGentleGraze:
                {
                    float breathe = Mathf.Sin(phase * 1.7f) * 0.024f;
                    float graze = Mathf.Max(0f, Mathf.Sin(phase * 0.65f)) * 7.5f;
                    _visualGo.transform.localPosition = Vector3.zero;
                    _visualGo.transform.localRotation = Quaternion.Euler(graze, baseYaw + Mathf.Sin(phase * 0.45f) * 3.5f, 0f);
                    _visualGo.transform.localScale = new Vector3(1f - breathe * 0.5f, 1f + breathe, 1f - breathe * 0.5f);
                    break;
                }
            }
        }
    }
}
