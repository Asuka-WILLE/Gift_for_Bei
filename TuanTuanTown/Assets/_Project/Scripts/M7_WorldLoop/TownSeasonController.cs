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
            if (_particleMat != null)
            {
                if (Application.isPlaying) Destroy(_particleMat);
                else DestroyImmediate(_particleMat);
            }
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

        public void FollowCamera(Camera cam)
        {
            if (_ambientParticles == null || cam == null) return;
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

            var rend = go.GetComponent<ParticleSystemRenderer>();
            if (rend != null)
            {
                Shader sh = Shader.Find("Universal Render Pipeline/Unlit");
                if (sh != null)
                {
                    _particleMat = new Material(sh) { hideFlags = HideFlags.DontSave };
                    _particleMat.SetFloat("_Surface", 1f);
                    _particleMat.SetColor("_BaseColor", Color.white);
                    rend.sharedMaterial = _particleMat;
                }
                rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                rend.receiveShadows = false;
            }
        }

        private void ApplySeasonParticles()
        {
            EnsureParticleSystem();
            if (_ambientParticles == null) return;
            if (_particleSeason == _season && _ambientParticles.isPlaying) return;
            _particleSeason = _season;

            var main = _ambientParticles.main;
            var emission = _ambientParticles.emission;
            switch (_season)
            {
                case TownSeason.Spring:
                    main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.78f, 0.86f, 0.85f), new Color(1f, 0.90f, 0.94f, 0.75f));
                    main.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.25f);
                    emission.rateOverTime = ActiveFestival != TownFestivalType.None ? 16f : 7f;
                    break;
                case TownSeason.Summer:
                    main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.98f, 0.96f, 0.62f, 0.70f), new Color(0.75f, 0.97f, 0.82f, 0.55f));
                    main.startSize = new ParticleSystem.MinMaxCurve(0.09f, 0.16f);
                    emission.rateOverTime = ActiveFestival != TownFestivalType.None ? 10f : 4f;
                    break;
                case TownSeason.Autumn:
                    main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.96f, 0.62f, 0.24f, 0.88f), new Color(0.94f, 0.79f, 0.32f, 0.82f));
                    main.startSize = new ParticleSystem.MinMaxCurve(0.16f, 0.28f);
                    emission.rateOverTime = ActiveFestival != TownFestivalType.None ? 15f : 8f;
                    break;
                case TownSeason.Winter:
                    main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.94f, 0.98f, 1.00f, 0.92f), new Color(0.82f, 0.92f, 1.00f, 0.82f));
                    main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.22f);
                    emission.rateOverTime = ActiveFestival != TownFestivalType.None ? 20f : 12f;
                    break;
            }
            if (!_ambientParticles.isPlaying) _ambientParticles.Play();
        }
    }
}
