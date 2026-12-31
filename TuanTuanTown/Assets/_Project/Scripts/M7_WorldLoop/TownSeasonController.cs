using System;
using TuanTuanTown.Core;
using UnityEngine;

namespace TuanTuanTown.WorldLoop
{
    /// <summary>
    /// Lightweight 4-season & festival cycle layered smoothly atop DayNightCycleController.
    /// Every 2 in-game days advances a season (Spring -> Summer -> Autumn -> Winter),
    /// with seasonal lighting tint hints, gentle ambient particles (petals / snowflakes / autumn leaves),
    /// and joyful festival days (CherryBlossomPicnic / SummerShavedIce / AutumnBreadFest / WinterWarmOnsen).
    /// Zero mutation of Pack1-3 shared assets.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TownSeasonController : MonoBehaviour, ITownSeasonService
    {
        public const int DaysPerSeason = 2;

        private TownSeason _season = TownSeason.Spring;
        private int _dayInSeason = 1;
        private TownFestivalType _festival = TownFestivalType.None;
        private TownFestivalType _forcedFestival = TownFestivalType.None;
        private bool _hasForcedFestival;
        private int _lastObservedDay = -1;
        private bool _initialized;

        private ParticleSystem _ambientParticles;
        private Material _particleMat;
        private Texture2D _petalTex;
        private Texture2D _snowTex;
        private Texture2D _leafTex;
        private Texture2D _glowTex;
        private TownSeason _particleSeason = (TownSeason)(-1);

        public TownSeason CurrentSeason => _season;
        public int DayInSeason => _dayInSeason;
        public TownFestivalType ActiveFestival => _hasForcedFestival ? _forcedFestival : _festival;
        public string CurrentSeasonName => GetSeasonDisplayName(_season);
        public string ActiveFestivalName => GetFestivalDisplayName(ActiveFestival);

        public float RestRecoveryMultiplier
        {
            get
            {
                switch (ActiveFestival)
                {
                    case TownFestivalType.WinterWarmOnsen: return 1.40f;
                    case TownFestivalType.SummerShavedIce: return 1.25f;
                    default: return 1.0f;
                }
            }
        }

        public float MoodDrainMultiplier
        {
            get
            {
                switch (ActiveFestival)
                {
                    case TownFestivalType.CherryBlossomPicnic: return 0.70f;
                    case TownFestivalType.WinterWarmOnsen: return 0.80f;
                    default: return 1.0f;
                }
            }
        }

        public Color LightingTintOffset
        {
            get
            {
                switch (_season)
                {
                    case TownSeason.Spring: return new Color(1.02f, 0.99f, 1.01f, 1f);
                    case TownSeason.Summer: return new Color(1.00f, 1.03f, 0.98f, 1f);
                    case TownSeason.Autumn: return new Color(1.05f, 0.97f, 0.88f, 1f);
                    case TownSeason.Winter: return new Color(0.92f, 0.97f, 1.06f, 1f);
                    default: return Color.white;
                }
            }
        }

        public static string GetSeasonDisplayName(TownSeason s)
        {
            switch (s)
            {
                case TownSeason.Spring: return "春";
                case TownSeason.Summer: return "夏";
                case TownSeason.Autumn: return "秋";
                case TownSeason.Winter: return "冬";
                default: return "春";
            }
        }

        public static string GetFestivalDisplayName(TownFestivalType f)
        {
            switch (f)
            {
                case TownFestivalType.CherryBlossomPicnic: return "樱花春游节";
                case TownFestivalType.SummerShavedIce: return "夏日刨冰祭";
                case TownFestivalType.AutumnBreadFest: return "秋收面包节";
                case TownFestivalType.WinterWarmOnsen: return "冬日暖汤夜";
                default: return string.Empty;
            }
        }

        public static string GetFestivalDescription(TownFestivalType f)
        {
            switch (f)
            {
                case TownFestivalType.CherryBlossomPicnic: return "樱花瓣漫天飘落，全镇心情更舒畅，草莓果园产出 +25%！";
                case TownFestivalType.SummerShavedIce: return "清凉刨冰祭开摊，咖啡馆与奶茶店提速 +35%，体力恢复 +25%！";
                case TownFestivalType.AutumnBreadFest: return "金黄丰收烘焙日，麦田/面包房/甜点屋全线产出 +35%！";
                case TownFestivalType.WinterWarmOnsen: return "冬日飘雪配暖汤，温泉与食堂恢复 +40%，夜晚灯火更温暖！";
                default: return string.Empty;
            }
        }

        public void Initialize()
        {
            if (!_initialized)
            {
                _initialized = true;
                TownSeasonServiceRegistry.Register(this);
                SyncWithDay(1, publish: false);
            }
            EnsureParticleSystem();
        }

        private void OnEnable()
        {
            TownSeasonServiceRegistry.Register(this);
        }

        private void OnDisable()
        {
            TownSeasonServiceRegistry.Unregister(this);
            if (_ambientParticles != null) _ambientParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        private void OnDestroy()
        {
            TownSeasonServiceRegistry.Unregister(this);
            DestroyAssetSafe(_particleMat);
            DestroyAssetSafe(_petalTex);
            DestroyAssetSafe(_snowTex);
            DestroyAssetSafe(_leafTex);
            DestroyAssetSafe(_glowTex);
        }

        private static void DestroyAssetSafe(UnityEngine.Object asset)
        {
            if (asset == null) return;
            if (Application.isPlaying) Destroy(asset);
            else DestroyImmediate(asset);
        }

        public void SyncWithDay(int dayIndex, bool publish = true)
        {
            int safeDay = Mathf.Max(1, dayIndex);
            if (safeDay == _lastObservedDay) return;
            _lastObservedDay = safeDay;

            TownSeason oldSeason = _season;
            TownFestivalType oldFestival = _festival;

            int zeroDay = safeDay - 1;
            int seasonIndex = (zeroDay / DaysPerSeason) % 4;
            _season = (TownSeason)seasonIndex;
            _dayInSeason = (zeroDay % DaysPerSeason) + 1;
            _hasForcedFestival = false;
            _festival = (_dayInSeason == DaysPerSeason) ? MapSeasonFestival(_season) : TownFestivalType.None;

            ApplySeasonParticles();

            if (publish && oldSeason != _season)
            {
                EventBus.Publish(new SeasonChangedEvent(oldSeason, _season, CurrentSeasonName, safeDay));
            }
            if (publish && _festival != TownFestivalType.None && _festival != oldFestival)
            {
                EventBus.Publish(new FestivalStartedEvent(_festival, GetFestivalDisplayName(_festival), GetFestivalDescription(_festival), _season));
            }
        }

        public void ForceSeasonForPreview(TownSeason season, bool triggerFestival = true)
        {
            TownSeason oldSeason = _season;
            _season = season;
            _dayInSeason = triggerFestival ? DaysPerSeason : 1;
            _hasForcedFestival = true;
            _forcedFestival = triggerFestival ? MapSeasonFestival(season) : TownFestivalType.None;
            ApplySeasonParticles();

            if (oldSeason != _season)
            {
                EventBus.Publish(new SeasonChangedEvent(oldSeason, _season, CurrentSeasonName, Mathf.Max(1, _lastObservedDay)));
            }
            if (triggerFestival)
            {
                EventBus.Publish(new FestivalStartedEvent(_forcedFestival, GetFestivalDisplayName(_forcedFestival), GetFestivalDescription(_forcedFestival), _season));
            }
        }

        public float GetFestivalSpeedMultiplier(string buildingId)
        {
            if (string.IsNullOrEmpty(buildingId)) return 1f;
            switch (ActiveFestival)
            {
                case TownFestivalType.CherryBlossomPicnic:
                    return buildingId == "B_StrawberryOrchard" ? 1.25f : 1.0f;
                case TownFestivalType.SummerShavedIce:
                    return (buildingId == "B_CornerCafe" || buildingId == "B_MilkTeaShop") ? 1.35f : 1.0f;
                case TownFestivalType.AutumnBreadFest:
                    return (buildingId == "B_WheatFarm" || buildingId == "B_CozyBakery" || buildingId == "B_BerryKitchen") ? 1.35f : 1.0f;
                case TownFestivalType.WinterWarmOnsen:
                    return (buildingId == "B_OnsenBathhouse" || buildingId == "B_WarmCanteen") ? 1.35f : 1.0f;
                default:
                    return 1f;
            }
        }

        public void FollowCamera(Camera cam, WorldWeatherType weather = WorldWeatherType.Sunny)
        {
            if (_ambientParticles == null || cam == null) return;
            // Let emitted petals fade naturally. Winter snowfall belongs to the weather field.
            var emission = _ambientParticles.emission;
            emission.enabled = _season != TownSeason.Winter && weather != WorldWeatherType.Snowfall &&
                               weather != WorldWeatherType.SunShower;
            Vector3 fwd = cam.transform.forward;
            float dist = cam.transform.position.y / Mathf.Max(0.25f, -fwd.y);
            Vector3 target = cam.transform.position + fwd * Mathf.Clamp(dist, 4f, 65f);
            _ambientParticles.transform.position = new Vector3(target.x, 12f, target.z);
        }

        public void SeedAmbientParticlesImmediate()
        {
            ApplySeasonParticles();
            if (_ambientParticles != null && _ambientParticles.gameObject.activeInHierarchy)
            {
                _ambientParticles.Simulate(1.5f, true, false);
                _ambientParticles.Play();
            }
        }

        private static TownFestivalType MapSeasonFestival(TownSeason s)
        {
            switch (s)
            {
                case TownSeason.Spring: return TownFestivalType.CherryBlossomPicnic;
                case TownSeason.Summer: return TownFestivalType.SummerShavedIce;
                case TownSeason.Autumn: return TownFestivalType.AutumnBreadFest;
                case TownSeason.Winter: return TownFestivalType.WinterWarmOnsen;
                default: return TownFestivalType.None;
            }
        }

        private void EnsureParticleSystem()
        {
            if (_ambientParticles != null) return;
            var go = new GameObject("_SeasonAmbientParticles");
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(0f, 12f, 0f);
            _ambientParticles = go.AddComponent<ParticleSystem>();

            var main = _ambientParticles.main;
            main.loop = true;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 90;
            main.startLifetime = new ParticleSystem.MinMaxCurve(4.5f, 7.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.28f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1.2f);
            main.gravityModifier = 0.04f;

            var emission = _ambientParticles.emission;
            emission.enabled = true;
            emission.rateOverTime = 8f;

            var shape = _ambientParticles.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(36f, 4f, 36f);

            var vel = _ambientParticles.velocityOverLifetime;
            vel.enabled = true;
            vel.x = new ParticleSystem.MinMaxCurve(-0.8f, 1.6f);
            vel.y = new ParticleSystem.MinMaxCurve(-1.2f, -0.5f);
            vel.z = new ParticleSystem.MinMaxCurve(-0.6f, 0.6f);

            var rotOverLife = _ambientParticles.rotationOverLifetime;
            rotOverLife.enabled = true;
            rotOverLife.z = new ParticleSystem.MinMaxCurve(-1.4f, 1.4f);

            var colorOverLife = _ambientParticles.colorOverLifetime;
            colorOverLife.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[]
                {
                    new GradientAlphaKey(0f, 0f),
                    new GradientAlphaKey(1f, 0.14f),
                    new GradientAlphaKey(1f, 0.78f),
                    new GradientAlphaKey(0f, 1f)
                });
            colorOverLife.color = new ParticleSystem.MinMaxGradient(grad);

            var rend = go.GetComponent<ParticleSystemRenderer>();
            if (rend != null)
            {
                Shader sh = Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Unlit");
                if (sh != null)
                {
                    _particleMat = new Material(sh) { hideFlags = HideFlags.DontSave };
                    _particleMat.color = Color.white;
                    rend.sharedMaterial = _particleMat;
                }
                rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                rend.receiveShadows = false;
            }
        }

        private void EnsureSeasonTextures()
        {
            if (_petalTex == null) _petalTex = BuildPetalTexture();
            if (_snowTex == null) _snowTex = BuildSnowflakeTexture();
            if (_leafTex == null) _leafTex = BuildLeafTexture();
            if (_glowTex == null) _glowTex = BuildGlowDotTexture();
        }

        private static Texture2D CreateParticleTex(string name, Func<float, float, float> alphaFn)
        {
            const int sz = 48;
            var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false)
            {
                name = name,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.DontSave
            };
            var px = new Color32[sz * sz];
            for (int y = 0; y < sz; y++)
            {
                float v = (y + 0.5f) / sz * 2f - 1f;
                for (int x = 0; x < sz; x++)
                {
                    float u = (x + 0.5f) / sz * 2f - 1f;
                    float a = Mathf.Clamp01(alphaFn(u, v));
                    byte ab = (byte)Mathf.RoundToInt(a * 255f);
                    px[y * sz + x] = new Color32(255, 255, 255, ab);
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return tex;
        }

        private static Texture2D BuildPetalTexture()
        {
            return CreateParticleTex("_SeasonPetalTex", (u, v) =>
            {
                // Soft sakura petal heart-oval with subtle top notch
                float x = u * 1.25f;
                float y = v * 0.95f - 0.05f;
                float notch = v > 0.35f ? Mathf.Exp(-x * x * 18f) * (v - 0.35f) * 0.65f : 0f;
                float d = Mathf.Sqrt(x * x + (y + notch) * (y + notch));
                return 1f - Mathf.SmoothStep(0.58f, 0.86f, d);
            });
        }

        private static Texture2D BuildSnowflakeTexture()
        {
            return CreateParticleTex("_SeasonSnowTex", (u, v) =>
            {
                float r = Mathf.Sqrt(u * u + v * v);
                if (r > 0.96f) return 0f;
                float softCore = 1f - Mathf.SmoothStep(0.15f, 0.78f, r);
                float angle = Mathf.Atan2(v, u);
                float rays = Mathf.Pow(Mathf.Abs(Mathf.Cos(angle * 3f)), 10f) * (1f - Mathf.SmoothStep(0.25f, 0.92f, r));
                return Mathf.Clamp01(softCore * 0.88f + rays * 0.55f);
            });
        }

        private static Texture2D BuildLeafTexture()
        {
            return CreateParticleTex("_SeasonLeafTex", (u, v) =>
            {
                float d = Mathf.Abs(u) * 1.45f + Mathf.Abs(v) * 0.88f + u * u * 0.25f;
                return 1f - Mathf.SmoothStep(0.62f, 0.92f, d);
            });
        }

        private static Texture2D BuildGlowDotTexture()
        {
            return CreateParticleTex("_SeasonGlowTex", (u, v) =>
            {
                float r = Mathf.Sqrt(u * u + v * v);
                float a = 1f - Mathf.SmoothStep(0.05f, 0.95f, r);
                return a * a;
            });
        }

        private void ApplySeasonParticles()
        {
            EnsureParticleSystem();
            EnsureSeasonTextures();
            if (_ambientParticles == null) return;
            if (_particleSeason == _season && _ambientParticles.isPlaying) return;
            _particleSeason = _season;

            var main = _ambientParticles.main;
            var emission = _ambientParticles.emission;
            switch (_season)
            {
                case TownSeason.Spring:
                    if (_particleMat != null) _particleMat.mainTexture = _petalTex;
                    main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.72f, 0.84f, 0.92f), new Color(1f, 0.88f, 0.94f, 0.82f));
                    main.startSize = new ParticleSystem.MinMaxCurve(0.20f, 0.34f);
                    emission.rateOverTime = ActiveFestival != TownFestivalType.None ? 20f : 11f;
                    break;
                case TownSeason.Summer:
                    if (_particleMat != null) _particleMat.mainTexture = _glowTex;
                    main.startColor = new ParticleSystem.MinMaxGradient(new Color(1.00f, 0.96f, 0.58f, 0.82f), new Color(0.75f, 0.98f, 0.80f, 0.65f));
                    main.startSize = new ParticleSystem.MinMaxCurve(0.16f, 0.28f);
                    emission.rateOverTime = ActiveFestival != TownFestivalType.None ? 14f : 7f;
                    break;
                case TownSeason.Autumn:
                    if (_particleMat != null) _particleMat.mainTexture = _leafTex;
                    main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.98f, 0.58f, 0.22f, 0.92f), new Color(0.98f, 0.80f, 0.30f, 0.86f));
                    main.startSize = new ParticleSystem.MinMaxCurve(0.22f, 0.36f);
                    emission.rateOverTime = ActiveFestival != TownFestivalType.None ? 18f : 10f;
                    break;
                case TownSeason.Winter:
                    if (_particleMat != null) _particleMat.mainTexture = _snowTex;
                    main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.96f, 0.99f, 1.00f, 0.94f), new Color(0.84f, 0.93f, 1.00f, 0.82f));
                    main.startSize = new ParticleSystem.MinMaxCurve(0.18f, 0.32f);
                    emission.rateOverTime = ActiveFestival != TownFestivalType.None ? 24f : 15f;
                    break;
            }
            if (!_ambientParticles.isPlaying) _ambientParticles.Play();
        }
    }
}
