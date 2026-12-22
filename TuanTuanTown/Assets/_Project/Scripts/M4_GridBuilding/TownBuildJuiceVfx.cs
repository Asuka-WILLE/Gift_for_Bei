using System;
using TuanTuanTown.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace TuanTuanTown.GridBuilding
{
    /// <summary>
    /// Lightweight, zero-GC pooled juice VFX for cozy build interactions:
    /// 36 pre-allocated quad particles sharing ONE runtime URP Unlit transparent material and a
    /// procedural 64x64 soft glow texture, tinted per particle via MaterialPropertyBlock.
    /// Listens on the M0 EventBus for place / upgrade / demolish / decor / landing moments and
    /// exposes ActiveParticleCount + TotalBurstsSpawned for automated verification.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TownBuildJuiceVfx : MonoBehaviour
    {
        private const int PoolSize = 36;
        private const int TextureSize = 64;
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private struct JuiceParticle
        {
            public GameObject gameObject;
            public Transform transform;
            public Renderer renderer;
            public MaterialPropertyBlock propertyBlock;
            public Vector3 velocity;
            public float age;
            public float duration;
            public float baseScale;
            public float gravity;
            public Color color;
            public bool active;
        }

        private static readonly Color CreamDust = CozyTint("#F6EAD2");
        private static readonly Color GoldenSparkle = CozyTint("#FFC960");
        private static readonly Color HoneySparkle = CozyTint("#F2A94E");
        private static readonly Color PastelPink = CozyTint("#F7C8D8");
        private static readonly Color PastelMint = CozyTint("#BFE6D2");
        private static readonly Color PastelLavender = CozyTint("#D8CDF2");
        private static readonly Color SoftDust = CozyTint("#EFE6D6");

        private readonly JuiceParticle[] _particles = new JuiceParticle[PoolSize];
        private Material _sharedMaterial;
        private Texture2D _puffTexture;
        private int _nextPoolIndex;
        private int _totalBurstsSpawned;
        private bool _poolCreationFailed;

        /// <summary>Resolver mapping a primary grid cell to its world-space footprint center (set by GridBuildingController).</summary>
        public Func<Vector2Int, Vector3> CellCenterResolver { get; set; }

        public int ActiveParticleCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < PoolSize; i++)
                {
                    if (_particles[i].active) count++;
                }
                return count;
            }
        }

        public int TotalBurstsSpawned => _totalBurstsSpawned;

        private static Color CozyTint(string hex) => ColorFromHex(hex);

        private static Color ColorFromHex(string hex)
        {
            if (ColorUtility.TryParseHtmlString(hex, out Color parsed)) return parsed;
            return Color.white;
        }

        private void OnEnable()
        {
            EventBus.Subscribe<BuildingPlacedEvent>(OnBuildingPlaced);
            EventBus.Subscribe<BuildingUpgradedEvent>(OnBuildingUpgraded);
            EventBus.Subscribe<BuildingDemolishedEvent>(OnBuildingDemolished);
            EventBus.Subscribe<DecorChangedEvent>(OnDecorChanged);
            EventBus.Subscribe<TuanziLandedEvent>(OnTuanziLanded);
            if (Application.isPlaying) EnsurePool();
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<BuildingPlacedEvent>(OnBuildingPlaced);
            EventBus.Unsubscribe<BuildingUpgradedEvent>(OnBuildingUpgraded);
            EventBus.Unsubscribe<BuildingDemolishedEvent>(OnBuildingDemolished);
            EventBus.Unsubscribe<DecorChangedEvent>(OnDecorChanged);
            EventBus.Unsubscribe<TuanziLandedEvent>(OnTuanziLanded);
        }

        private void OnDestroy()
        {
            if (_puffTexture != null)
            {
                if (Application.isPlaying) Destroy(_puffTexture);
                else DestroyImmediate(_puffTexture);
                _puffTexture = null;
            }
            if (_sharedMaterial != null)
            {
                if (Application.isPlaying) Destroy(_sharedMaterial);
                else DestroyImmediate(_sharedMaterial);
                _sharedMaterial = null;
            }
        }

        private void Update()
        {
            // Pool is only materialized in play mode so EditMode review runs never dirty the scene.
            if (Application.isPlaying && !_poolCreationFailed && _particles[0].gameObject == null) EnsurePool();
        }

        // -------------------------------------------------------------------
        // Pool & shared resources
        // -------------------------------------------------------------------
        private void EnsurePool()
        {
            if (_puffTexture == null) _puffTexture = CreatePuffTexture();
            if (_sharedMaterial == null)
            {
                _sharedMaterial = CreateSharedMaterial();
                if (_sharedMaterial == null)
                {
                    _poolCreationFailed = true;
                    return;
                }
            }

            for (int i = 0; i < PoolSize; i++)
            {
                if (_particles[i].gameObject != null) continue;
                var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
                go.name = "BuildJuicePuff_" + i;
                go.transform.SetParent(transform, false);

                // Never create colliders: strips the Quad collider CreatePrimitive adds.
                var collider = go.GetComponent<Collider>();
                if (collider != null)
                {
                    if (Application.isPlaying) Destroy(collider);
                    else DestroyImmediate(collider);
                }

                var renderer = go.GetComponent<Renderer>();
                if (renderer != null)
                {
                    renderer.sharedMaterial = _sharedMaterial;
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                    renderer.receiveShadows = false;
                    renderer.lightProbeUsage = LightProbeUsage.Off;
                    renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
                }

                go.SetActive(false);
                _particles[i] = new JuiceParticle
                {
                    gameObject = go,
                    transform = go.transform,
                    renderer = renderer,
                    propertyBlock = new MaterialPropertyBlock(),
                    active = false
                };
            }
        }

        private Material CreateSharedMaterial()
        {
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            if (shader == null) shader = Shader.Find("Unlit/Color");
            if (shader == null)
            {
                Debug.LogWarning("[TownBuildJuiceVfx] No unlit shader available; juice VFX disabled.");
                return null;
            }

            var material = new Material(shader)
            {
                name = "Runtime_TownBuildJuiceVfx_Mat",
                hideFlags = HideFlags.DontSave,
                renderQueue = 3000
            };
            if (material.HasProperty("_Surface")) material.SetFloat("_Surface", 1f);
            if (material.HasProperty("_Blend")) material.SetFloat("_Blend", 0f);
            if (material.HasProperty("_SrcBlend")) material.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            if (material.HasProperty("_DstBlend")) material.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            if (material.HasProperty("_ZWrite")) material.SetFloat("_ZWrite", 0f);
            if (material.HasProperty("_Cull")) material.SetFloat("_Cull", (float)CullMode.Off);
            material.mainTexture = _puffTexture;
            return material;
        }

        private Texture2D CreatePuffTexture()
        {
            var texture = new Texture2D(TextureSize, TextureSize, TextureFormat.RGBA32, false, true)
            {
                name = "Runtime_TownBuildJuiceVfx_Puff",
                hideFlags = HideFlags.DontSave,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };

            var pixels = new Color32[TextureSize * TextureSize];
            float center = (TextureSize - 1) * 0.5f;
            for (int y = 0; y < TextureSize; y++)
            {
                for (int x = 0; x < TextureSize; x++)
                {
                    float dx = (x - center) / center;
                    float dy = (y - center) / center;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    // Soft glowing circle: bright core with a smooth fluffy falloff to zero.
                    float core = Mathf.Clamp01(1f - dist * 1.15f);
                    core = core * core * (3f - 2f * core);
                    float halo = Mathf.Clamp01(1f - dist);
                    float alpha = Mathf.Clamp01(core * 0.85f + halo * halo * 0.35f);
                    pixels[y * TextureSize + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, false);
            return texture;
        }

        // -------------------------------------------------------------------
        // Burst spawning (zero allocation: reuses the fixed pool)
        // -------------------------------------------------------------------
        private int RentParticleIndex()
        {
            for (int offset = 0; offset < PoolSize; offset++)
            {
                int index = (_nextPoolIndex + offset) % PoolSize;
                if (!_particles[index].active)
                {
                    _nextPoolIndex = (index + 1) % PoolSize;
                    return index;
                }
            }
            return -1;
        }

        private void Launch(int index, Vector3 position, Vector3 velocity, float duration,
            float baseScale, float gravity, Color color)
        {
            if (index < 0) return;
            var particle = _particles[index];
            if (particle.gameObject == null) return;
            particle.active = true;
            particle.age = 0f;
            particle.velocity = velocity;
            particle.duration = Mathf.Max(0.05f, duration);
            particle.baseScale = baseScale;
            particle.gravity = gravity;
            particle.color = color;
            particle.transform.position = position;
            particle.transform.localScale = Vector3.one * baseScale;
            particle.propertyBlock.Clear();
            particle.propertyBlock.SetColor(BaseColorId, color);
            if (particle.renderer != null) particle.renderer.SetPropertyBlock(particle.propertyBlock);
            particle.gameObject.SetActive(true);
            _particles[index] = particle;
        }

        private void SpawnPlacementBurst(Vector3 center)
        {
            _totalBurstsSpawned++;
            // Cozy ring of 10 warm cream dust puffs around the footprint.
            for (int i = 0; i < 10; i++)
            {
                float angle = i / 10f * Mathf.PI * 2f;
                Vector3 dir = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                Launch(RentParticleIndex(),
                    center + dir * 1.9f + Vector3.up * 0.18f,
                    dir * 1.1f + Vector3.up * 1.35f,
                    0.55f, 0.62f, 2.4f, CreamDust);
            }
            // 5 golden sparkle stars floating up through the dust.
            for (int i = 0; i < 5; i++)
            {
                float angle = (i + 0.5f) / 5f * Mathf.PI * 2f;
                Vector3 dir = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                Launch(RentParticleIndex(),
                    center + dir * 1.2f + Vector3.up * 0.5f,
                    dir * 0.5f + Vector3.up * 2.3f,
                    0.72f, 0.3f, 0.6f, GoldenSparkle);
            }
        }

        private void SpawnUpgradeBurst(Vector3 center)
        {
            _totalBurstsSpawned++;
            for (int i = 0; i < 14; i++)
            {
                float angle = i / 14f * Mathf.PI * 2f + 0.35f;
                float radius = 0.8f + (i % 3) * 0.5f;
                Vector3 dir = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                Launch(RentParticleIndex(),
                    center + dir * radius + Vector3.up * (0.3f + (i % 4) * 0.25f),
                    dir * 0.35f + Vector3.up * (2.0f + (i % 3) * 0.4f),
                    0.9f, 0.26f, -0.4f, i % 2 == 0 ? GoldenSparkle : HoneySparkle);
            }
        }

        private void SpawnDemolishBurst(Vector3 center)
        {
            _totalBurstsSpawned++;
            for (int i = 0; i < 10; i++)
            {
                float angle = i / 10f * Mathf.PI * 2f + 0.2f;
                Vector3 dir = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                Launch(RentParticleIndex(),
                    center + dir * 1.1f + Vector3.up * 0.35f,
                    dir * 1.6f + Vector3.up * 0.9f,
                    0.5f, 0.7f, 2.8f, SoftDust);
            }
        }

        private void SpawnDecorBurst(Vector3 center)
        {
            _totalBurstsSpawned++;
            for (int i = 0; i < 6; i++)
            {
                float angle = i / 6f * Mathf.PI * 2f;
                Vector3 dir = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                Color pastel = i % 3 == 0 ? PastelPink : (i % 3 == 1 ? PastelMint : PastelLavender);
                Launch(RentParticleIndex(),
                    center + Vector3.up * 0.4f,
                    dir * 0.9f + Vector3.up * 1.6f,
                    0.45f, 0.22f, 1.2f, pastel);
            }
        }

        private void SpawnLandingBurst(Vector3 center)
        {
            _totalBurstsSpawned++;
            for (int i = 0; i < 5; i++)
            {
                float angle = i / 5f * Mathf.PI * 2f + 0.6f;
                Vector3 dir = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                Launch(RentParticleIndex(),
                    center + Vector3.up * 0.08f,
                    dir * 1.2f + Vector3.up * 0.7f,
                    0.32f, 0.2f, 2.6f, SoftDust);
            }
        }

        // -------------------------------------------------------------------
        // EventBus reactions
        // -------------------------------------------------------------------
        private void OnBuildingPlaced(BuildingPlacedEvent evt)
        {
            if (!Application.isPlaying) return;
            Vector3 center = evt.BuildingObject != null
                ? evt.BuildingObject.transform.position
                : (CellCenterResolver != null ? CellCenterResolver(evt.PrimaryCell) : Vector3.zero);
            SpawnPlacementBurst(center);
        }

        private void OnBuildingUpgraded(BuildingUpgradedEvent evt)
        {
            if (!Application.isPlaying) return;
            Vector3 center = evt.BuildingObject != null
                ? evt.BuildingObject.transform.position
                : Vector3.zero;
            SpawnUpgradeBurst(center);
        }

        private void OnBuildingDemolished(BuildingDemolishedEvent evt)
        {
            if (!Application.isPlaying) return;
            Vector3 center = CellCenterResolver != null
                ? CellCenterResolver(evt.PrimaryCell)
                : Vector3.zero;
            SpawnDemolishBurst(center);
        }

        private void OnDecorChanged(DecorChangedEvent evt)
        {
            if (!Application.isPlaying || !evt.Added || evt.DecorObject == null) return;
            SpawnDecorBurst(evt.DecorObject.transform.position);
        }

        private void OnTuanziLanded(TuanziLandedEvent evt)
        {
            if (!Application.isPlaying || evt.ImpactSpeed <= 1.8f) return;
            SpawnLandingBurst(evt.LandingPosition);
        }

        // -------------------------------------------------------------------
        // Smooth per-frame update: billboard + gravity + ease-out scale & alpha fade
        // -------------------------------------------------------------------
        private void LateUpdate()
        {
            if (!Application.isPlaying) return;
            var camera = Camera.main;
            float deltaTime = Time.deltaTime;

            for (int i = 0; i < PoolSize; i++)
            {
                var particle = _particles[i];
                if (!particle.active || particle.gameObject == null) continue;

                particle.age += deltaTime;
                float t = particle.age / particle.duration;
                if (t >= 1f)
                {
                    particle.active = false;
                    particle.gameObject.SetActive(false);
                    _particles[i] = particle;
                    continue;
                }

                particle.velocity.y -= particle.gravity * deltaTime;
                particle.transform.position += particle.velocity * deltaTime;
                if (camera != null) particle.transform.rotation = camera.transform.rotation;

                // Ease-out pop: quick grow then gentle shrink.
                float grow = t < 0.22f ? Mathf.Lerp(0.45f, 1f, t / 0.22f) : 1f;
                float shrink = t < 0.22f ? 1f : Mathf.Lerp(1f, 0.55f, (t - 0.22f) / 0.78f);
                particle.transform.localScale = Vector3.one * (particle.baseScale * grow * shrink);

                float alpha = 1f - t * t;
                var tint = particle.color;
                tint.a *= alpha;
                particle.propertyBlock.SetColor(BaseColorId, tint);
                if (particle.renderer != null) particle.renderer.SetPropertyBlock(particle.propertyBlock);

                _particles[i] = particle;
            }
        }
    }
}