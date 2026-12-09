using System.Collections.Generic;
using TuanTuanTown.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace TuanTuanTown.WorldLoop
{
    /// <summary>
    /// URP-native procedural VFX helper for S9:
    ///   1) Multi-color HDR Fireworks Celebration shells + double-ring chrysanthemum star bursts (blooms cleanly in URP!).
    ///   2) Warm billowing Open-Air Onsen hot-spring steam puffs rising over every constructed B_OnsenBathhouse pool.
    /// All generated meshes/materials use HideFlags.DontSave and clean up completely on disposal (zero leaks).
    /// </summary>
    public sealed class WonderFireworksVfx
    {
        private sealed class FireworkSpark
        {
            public Transform Transform;
            public MeshRenderer Renderer;
            public Vector3 Velocity;
            public float Age;
            public float Lifetime;
            public float BaseScale;
            public Color BaseColor;
            public bool IsTrail;
        }

        private sealed class FireworkRocket
        {
            public Transform Transform;
            public Vector3 Velocity;
            public float FuseRemaining;
            public Color BurstColor;
            public Color SecondaryColor;
            public float TrailTimer;
        }

        private sealed class SteamPuff
        {
            public Transform Transform;
            public MeshRenderer Renderer;
            public Vector3 Origin;
            public Vector3 Drift;
            public float Age;
            public float Lifetime;
            public float BaseScale;
        }

        private static readonly Color[] FireworkPalette =
        {
            new Color(4.2f, 1.15f, 2.05f, 1f), // HDR Sakura Pink
            new Color(4.4f, 3.25f, 0.72f, 1f), // HDR Festival Gold
            new Color(0.85f, 3.85f, 3.10f, 1f), // HDR Fairy Mint Aqua
            new Color(1.05f, 2.55f, 4.40f, 1f), // HDR Dreamy Sky Blue
            new Color(3.05f, 1.45f, 4.40f, 1f), // HDR Starlight Lavender
            new Color(4.35f, 1.40f, 0.95f, 1f)  // HDR Coral Peach
        };

        private static Mesh _unitSphereMesh;
        private static Material _fireworkSparkMat;
        private static Material _steamPuffMat;

        private readonly Transform _vfxRoot;
        private readonly List<FireworkRocket> _rockets = new List<FireworkRocket>(12);
        private readonly List<FireworkSpark> _sparks = new List<FireworkSpark>(256);
        private readonly List<SteamPuff> _steamPuffs = new List<SteamPuff>(48);
        private readonly MaterialPropertyBlock _mpb = new MaterialPropertyBlock();

        private Light _flashLight;
        private float _flashIntensity;
        private float _launchTimer;
        private float _steamSpawnTimer;
        private int _paletteCursor;
        private bool _celebrationActive;
        private Vector3 _celebrationOrigin;

        public int ActiveSparkCount => _sparks.Count;
        public int ActiveRocketCount => _rockets.Count;
        public int ActiveSteamPuffCount => _steamPuffs.Count;
        public int TotalBurstsLaunched { get; private set; }

        public WonderFireworksVfx(Transform parent)
        {
            EnsureSharedAssets();
            var go = new GameObject("_S9_WonderFireworksVfx");
            if (parent != null) go.transform.SetParent(parent, false);
            _vfxRoot = go.transform;

            var lightGo = new GameObject("CelebrationSkyFlash");
            lightGo.transform.SetParent(_vfxRoot, false);
            _flashLight = lightGo.AddComponent<Light>();
            _flashLight.type = LightType.Point;
            _flashLight.range = 48f;
            _flashLight.intensity = 0f;
            _flashLight.shadows = LightShadows.None;
            _flashLight.enabled = false;
        }

        public void BeginFireworksShow(Vector3 wonderCenter, bool spawnImmediateSalvo = true)
        {
            _celebrationActive = true;
            _celebrationOrigin = wonderCenter;
            _launchTimer = 0.25f;
            if (spawnImmediateSalvo)
            {
                // Immediate majestic 4-cluster chrysanthemum salvo flanking the Ferris Wheel & Bell Tower!
                SpawnBurst(wonderCenter + new Vector3(-9.2f, 12.6f, 2.2f), FireworkPalette[0], FireworkPalette[1]);
                SpawnBurst(wonderCenter + new Vector3(-4.2f, 15.8f, 3.2f), FireworkPalette[1], FireworkPalette[5]);
                SpawnBurst(wonderCenter + new Vector3( 3.2f, 15.4f, 2.8f), FireworkPalette[3], FireworkPalette[2]);
                SpawnBurst(wonderCenter + new Vector3( 9.4f, 12.2f, 2.0f), FireworkPalette[4], FireworkPalette[0]);
                LaunchRocket(wonderCenter + new Vector3(-6.2f, 2.2f, 0.5f));
                LaunchRocket(wonderCenter + new Vector3( 6.4f, 2.2f, 0.5f));
            }
        }

        public void EndFireworksShow(bool clearImmediate = false)
        {
            _celebrationActive = false;
            if (clearImmediate)
            {
                ClearFireworksObjects();
            }
        }

        public void Step(float dt)
        {
            if (dt <= 0f || _vfxRoot == null) return;

            if (_celebrationActive)
            {
                _launchTimer -= dt;
                if (_launchTimer <= 0f)
                {
                    _launchTimer = 0.58f;
                    float ox = Mathf.Sin((TotalBurstsLaunched + 1) * 1.9f) * 7.5f;
                    float oz = Mathf.Cos((TotalBurstsLaunched + 1) * 1.3f) * 3.2f + 1.2f;
                    LaunchRocket(_celebrationOrigin + new Vector3(ox, 1.6f, oz));
                }
            }

            StepRockets(dt);
            StepSparks(dt);
            StepOnsenSteam(dt);

            if (_flashLight != null)
            {
                _flashIntensity = Mathf.Max(0f, _flashIntensity - dt * 11f);
                _flashLight.intensity = _flashIntensity;
                _flashLight.enabled = _flashIntensity > 0.05f;
            }
        }

        public void SeedOnsenSteamImmediate()
        {
            _steamSpawnTimer = 0f;
            for (int wave = 0; wave < 4; wave++)
            {
                SpawnOnsenSteamWave();
                StepOnsenSteamPuffsOnly(0.45f);
            }
        }

        public void Cleanup()
        {
            _celebrationActive = false;
            ClearFireworksObjects();
            for (int i = _steamPuffs.Count - 1; i >= 0; i--)
            {
                if (_steamPuffs[i].Transform != null) DestroySafe(_steamPuffs[i].Transform.gameObject);
            }
            _steamPuffs.Clear();
            if (_vfxRoot != null) DestroySafe(_vfxRoot.gameObject);
        }

        private void ClearFireworksObjects()
        {
            for (int i = _rockets.Count - 1; i >= 0; i--)
            {
                if (_rockets[i].Transform != null) DestroySafe(_rockets[i].Transform.gameObject);
            }
            _rockets.Clear();
            for (int i = _sparks.Count - 1; i >= 0; i--)
            {
                if (_sparks[i].Transform != null) DestroySafe(_sparks[i].Transform.gameObject);
            }
            _sparks.Clear();
            _flashIntensity = 0f;
            if (_flashLight != null)
            {
                _flashLight.intensity = 0f;
                _flashLight.enabled = false;
            }
        }

        private void LaunchRocket(Vector3 launchPos)
        {
            if (_rockets.Count >= 10) return;
            Color primary = FireworkPalette[_paletteCursor % FireworkPalette.Length];
            Color secondary = FireworkPalette[(_paletteCursor + 2) % FireworkPalette.Length];
            _paletteCursor++;

            var go = CreateGlowSphere("FW_Rocket", launchPos, 0.22f, _fireworkSparkMat, out var mr);
            ApplyColor(mr, new Color(3.0f, 2.4f, 1.0f, 1f));
            _rockets.Add(new FireworkRocket
            {
                Transform = go.transform,
                Velocity = new Vector3(Mathf.Sin(_paletteCursor * 2.1f) * 1.6f, 15.5f + (_paletteCursor % 3) * 1.8f, Mathf.Cos(_paletteCursor * 1.7f) * 1.1f),
                FuseRemaining = 0.88f + (_paletteCursor % 3) * 0.14f,
                BurstColor = primary,
                SecondaryColor = secondary,
                TrailTimer = 0f
            });
            EventBus.Publish(new FireworkLaunchAudioEvent(launchPos));
        }

        private void StepRockets(float dt)
        {
            for (int i = _rockets.Count - 1; i >= 0; i--)
            {
                var r = _rockets[i];
                if (r.Transform == null)
                {
                    _rockets.RemoveAt(i);
                    continue;
                }
                r.Velocity.y -= 4.2f * dt;
                r.Transform.position += r.Velocity * dt;
                r.FuseRemaining -= dt;
                r.TrailTimer -= dt;
                if (r.TrailTimer <= 0f && _sparks.Count < 240)
                {
                    r.TrailTimer = 0.06f;
                    SpawnSpark(r.Transform.position, -r.Velocity * 0.12f, 0.14f, 0.35f, new Color(2.6f, 2.0f, 0.9f, 1f), isTrail: true);
                }

                if (r.FuseRemaining <= 0f)
                {
                    Vector3 burstPos = r.Transform.position;
                    Color c1 = r.BurstColor;
                    Color c2 = r.SecondaryColor;
                    DestroySafe(r.Transform.gameObject);
                    _rockets.RemoveAt(i);
                    SpawnBurst(burstPos, c1, c2);
                }
            }
        }

        private void SpawnBurst(Vector3 center, Color primary, Color secondary)
        {
            TotalBurstsLaunched++;
            EventBus.Publish(new FireworkBurstAudioEvent(center));
            // Radiant central starburst flash core
            if (_sparks.Count < 380)
            {
                SpawnSpark(center, Vector3.up * 0.4f, 1.25f, 0.72f, new Color(4.6f, 4.2f, 3.2f, 1f), isTrail: true);
            }
            // Outer spherical chrysanthemum burst (28 luminous streaking sparks) + inner contrasting star ring (16 sparks)
            const int outerCount = 28;
            float goldenAngle = 2.3999632f;
            for (int i = 0; i < outerCount && _sparks.Count < 380; i++)
            {
                float y = 1f - (i / (float)(outerCount - 1)) * 2f;
                float r = Mathf.Sqrt(Mathf.Max(0f, 1f - y * y));
                float theta = goldenAngle * i;
                Vector3 dir = new Vector3(Mathf.Cos(theta) * r, y, Mathf.Sin(theta) * r);
                float spd = 5.6f + (i % 3) * 1.1f;
                SpawnSpark(center, dir * spd, 0.46f, 1.65f + (i % 3) * 0.18f, primary, isTrail: false);
            }

            const int innerCount = 16;
            for (int i = 0; i < innerCount && _sparks.Count < 380; i++)
            {
                float a = (Mathf.PI * 2f * i) / innerCount;
                Vector3 dir = new Vector3(Mathf.Cos(a), Mathf.Sin(a) * 0.92f, Mathf.Sin(a * 2f) * 0.35f).normalized;
                SpawnSpark(center, dir * 3.4f, 0.38f, 1.30f, secondary, isTrail: false);
            }

            if (_flashLight != null)
            {
                _flashLight.transform.position = center;
                _flashLight.color = new Color(
                    Mathf.Clamp01(primary.r * 0.45f),
                    Mathf.Clamp01(primary.g * 0.45f),
                    Mathf.Clamp01(primary.b * 0.45f), 1f);
                _flashIntensity = 9.5f;
                _flashLight.intensity = _flashIntensity;
                _flashLight.enabled = true;
            }
        }

        private void SpawnSpark(Vector3 pos, Vector3 vel, float scale, float life, Color color, bool isTrail)
        {
            var go = CreateGlowSphere(isTrail ? "FW_Trail" : "FW_Spark", pos, scale, _fireworkSparkMat, out var mr);
            ApplyColor(mr, color);
            _sparks.Add(new FireworkSpark
            {
                Transform = go.transform,
                Renderer = mr,
                Velocity = vel,
                Age = 0f,
                Lifetime = life,
                BaseScale = scale,
                BaseColor = color,
                IsTrail = isTrail
            });
        }

        private void StepSparks(float dt)
        {
            for (int i = _sparks.Count - 1; i >= 0; i--)
            {
                var s = _sparks[i];
                if (s.Transform == null)
                {
                    _sparks.RemoveAt(i);
                    continue;
                }
                s.Age += dt;
                if (s.Age >= s.Lifetime)
                {
                    DestroySafe(s.Transform.gameObject);
                    _sparks.RemoveAt(i);
                    continue;
                }

                float t = s.Age / s.Lifetime;
                float drag = s.IsTrail ? 2.5f : 1.35f;
                s.Velocity *= Mathf.Max(0.1f, 1f - drag * dt);
                s.Velocity.y -= (s.IsTrail ? 1.2f : 3.4f) * dt;
                s.Transform.position += s.Velocity * dt;

                float twinkle = 0.84f + 0.26f * Mathf.Sin(s.Age * 26f + i);
                float scale = s.BaseScale * Mathf.Lerp(1.18f, 0.18f, t * t) * twinkle;
                if (!s.IsTrail && s.Velocity.sqrMagnitude > 0.25f)
                {
                    // Stretch firework petal smoothly along its trajectory for dazzling chrysanthemum streaks!
                    s.Transform.rotation = Quaternion.LookRotation(s.Velocity.normalized, Vector3.up);
                    s.Transform.localScale = new Vector3(scale * 0.72f, scale * 0.72f, scale * 2.35f);
                }
                else
                {
                    s.Transform.localScale = Vector3.one * scale;
                }

                Color c = s.BaseColor * Mathf.Lerp(1.1f, 0.18f, t);
                c.a = Mathf.Clamp01(1f - t * t);
                ApplyColor(s.Renderer, c);
            }
        }

        // -------------------------------------------------------------------
        // Open-Air Onsen Hot-Spring Rising Steam Puffs
        // -------------------------------------------------------------------

        private void StepOnsenSteam(float dt)
        {
            _steamSpawnTimer -= dt;
            if (_steamSpawnTimer <= 0f)
            {
                _steamSpawnTimer = 0.42f;
                SpawnOnsenSteamWave();
            }
            StepOnsenSteamPuffsOnly(dt);
        }

        private void SpawnOnsenSteamWave()
        {
            var buildings = TownBuildingRegistry.Buildings;
            for (int i = 0; i < buildings.Count && _steamPuffs.Count < 44; i++)
            {
                var b = buildings[i];
                if (!TownBuildingRegistry.IsAlive(b) || !b.IsConstructed || b.IsHiddenForRelocation || b.BuildingId != "B_OnsenBathhouse")
                    continue;
                Transform bt = b.GameObject != null ? b.GameObject.transform : null;
                float rx = 2.30f + Mathf.Sin((_steamPuffs.Count + i * 3) * 1.7f) * 1.15f;
                float rz = -0.35f + Mathf.Cos((_steamPuffs.Count + i * 5) * 2.1f) * 1.15f;
                Vector3 localOrigin = new Vector3(rx, 0.78f, rz);
                Vector3 worldPos = bt != null ? bt.TransformPoint(localOrigin) : b.WorldCenter + localOrigin;

                var go = CreateGlowSphere("OnsenSteamPuff", worldPos, 0.30f, _steamPuffMat, out var mr);
                ApplyColor(mr, new Color(0.98f, 0.99f, 1.0f, 0.34f));
                _steamPuffs.Add(new SteamPuff
                {
                    Transform = go.transform,
                    Renderer = mr,
                    Origin = worldPos,
                    Drift = new Vector3(Mathf.Sin(_steamPuffs.Count * 1.3f) * 0.18f, 0.72f, Mathf.Cos(_steamPuffs.Count * 1.1f) * 0.14f),
                    Age = 0f,
                    Lifetime = 2.6f,
                    BaseScale = 0.30f + (_steamPuffs.Count % 3) * 0.08f
                });
            }
        }

        private void StepOnsenSteamPuffsOnly(float dt)
        {
            for (int i = _steamPuffs.Count - 1; i >= 0; i--)
            {
                var p = _steamPuffs[i];
                if (p.Transform == null)
                {
                    _steamPuffs.RemoveAt(i);
                    continue;
                }
                p.Age += dt;
                if (p.Age >= p.Lifetime)
                {
                    DestroySafe(p.Transform.gameObject);
                    _steamPuffs.RemoveAt(i);
                    continue;
                }
                float t = p.Age / p.Lifetime;
                p.Transform.position = p.Origin + p.Drift * p.Age + new Vector3(Mathf.Sin(p.Age * 2.2f + i) * 0.12f, 0f, 0f);
                float sc = p.BaseScale * Mathf.Lerp(0.75f, 2.15f, t);
                p.Transform.localScale = new Vector3(sc * 1.18f, sc * 0.85f, sc * 1.18f);
                float alpha = Mathf.Sin(t * Mathf.PI) * 0.34f;
                ApplyColor(p.Renderer, new Color(0.98f, 0.99f, 1.0f, alpha));
            }
        }

        // -------------------------------------------------------------------
        // Cached Shared Meshes & URP-Safe Materials (HideFlags.DontSave)
        // -------------------------------------------------------------------

        private GameObject CreateGlowSphere(string name, Vector3 worldPos, float scale, Material mat, out MeshRenderer renderer)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_vfxRoot, false);
            go.transform.position = worldPos;
            go.transform.localScale = Vector3.one * scale;
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = _unitSphereMesh;
            renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = mat;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return go;
        }

        private void ApplyColor(MeshRenderer mr, Color col)
        {
            if (mr == null) return;
            _mpb.Clear();
            _mpb.SetColor("_BaseColor", col);
            _mpb.SetColor("_Color", col);
            mr.SetPropertyBlock(_mpb);
        }

        private static void EnsureSharedAssets()
        {
            if (_unitSphereMesh == null)
            {
                var temp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                _unitSphereMesh = Object.Instantiate(temp.GetComponent<MeshFilter>().sharedMesh);
                _unitSphereMesh.name = "S9_ProceduralVfxSphere";
                _unitSphereMesh.hideFlags = HideFlags.DontSave;
                DestroySafe(temp);
            }
            if (_fireworkSparkMat == null)
            {
                Shader sh = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
                _fireworkSparkMat = new Material(sh)
                {
                    name = "S9_FireworkSparkMat",
                    hideFlags = HideFlags.DontSave,
                    enableInstancing = true
                };
                if (_fireworkSparkMat.HasProperty("_Surface")) _fireworkSparkMat.SetFloat("_Surface", 1f);
                if (_fireworkSparkMat.HasProperty("_SrcBlend")) _fireworkSparkMat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                if (_fireworkSparkMat.HasProperty("_DstBlend")) _fireworkSparkMat.SetFloat("_DstBlend", (float)BlendMode.One);
                if (_fireworkSparkMat.HasProperty("_ZWrite")) _fireworkSparkMat.SetFloat("_ZWrite", 0f);
                _fireworkSparkMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                _fireworkSparkMat.renderQueue = (int)RenderQueue.Transparent + 10;
            }
            if (_steamPuffMat == null)
            {
                Shader sh = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
                _steamPuffMat = new Material(sh)
                {
                    name = "S9_OnsenSteamPuffMat",
                    hideFlags = HideFlags.DontSave,
                    enableInstancing = true
                };
                if (_steamPuffMat.HasProperty("_Surface")) _steamPuffMat.SetFloat("_Surface", 1f);
                if (_steamPuffMat.HasProperty("_SrcBlend")) _steamPuffMat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                if (_steamPuffMat.HasProperty("_DstBlend")) _steamPuffMat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                if (_steamPuffMat.HasProperty("_ZWrite")) _steamPuffMat.SetFloat("_ZWrite", 0f);
                _steamPuffMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                _steamPuffMat.renderQueue = (int)RenderQueue.Transparent + 2;
            }
        }

        private static void DestroySafe(GameObject go)
        {
            if (go == null) return;
            if (Application.isPlaying) Object.Destroy(go);
            else Object.DestroyImmediate(go);
        }
    }
}
