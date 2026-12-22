using TuanTuanTown.Core;
using TuanTuanTown.TuanziVisual;
using UnityEngine;

namespace TuanTuanTown.TuanziAI
{
    /// <summary>
    /// Gameplay Depth partial for TuanziAIController:
    /// - 10 Personality Traits (deterministic fallback on legacy saves, persisted inside TuanziSavePayload)
    /// - Real gameplay modifiers: work speed, day/night affinity, drain rates, slack probability, voice pitch/tempo
    /// - Special Drop buffs (Cafe 2x lightning wake-up / Onsen 2x steam bubble soak)
    /// - Wind Mid-Air Rescue state tracking
    /// - First-Person Wave & Heart friendly reaction
    /// </summary>
    public partial class TuanziAIController : ITuanziTraitProvider
    {
        private TuanziTraitId _primaryTrait = TuanziTraitId.None;
        private TuanziTraitId _secondaryTrait = TuanziTraitId.None;
        private bool _traitsAssigned;
        private float _specialCareBoostTimer;
        private string _specialCareKind = string.Empty;
        private bool _wasWindAirborne;
        private bool _justRescuedFromWind;
        private bool _pendingSpecialCafeDrop;
        private bool _pendingSpecialOnsenDrop;

        public TuanziTraitId PrimaryTrait { get { EnsureTraitsAssigned(); return _primaryTrait; } }
        public TuanziTraitId SecondaryTrait { get { EnsureTraitsAssigned(); return _secondaryTrait; } }
        public string TraitsDisplayText { get { EnsureTraitsAssigned(); return TuanziTraitLibrary.FormatTraits(_primaryTrait, _secondaryTrait); } }
        public bool WasWindAirborne => _wasWindAirborne;
        public bool HasSpecialCareBoost => _specialCareBoostTimer > 0f;
        public string SpecialCareKind => _specialCareKind;

        public void EnsureTraitsAssigned()
        {
            if (_traitsAssigned && _primaryTrait != TuanziTraitId.None) return;
            EnsurePersistentIdentity();
            TuanziTraitLibrary.DeterministicPickTraits(_persistentId, out _primaryTrait, out _secondaryTrait);
            _traitsAssigned = true;
        }

        public void SetTraits(TuanziTraitId primary, TuanziTraitId secondary)
        {
            _primaryTrait = primary != TuanziTraitId.None ? primary : TuanziTraitId.Cheerful;
            _secondaryTrait = secondary == _primaryTrait ? TuanziTraitId.None : secondary;
            _traitsAssigned = true;
        }

        public void MarkWindRescued()
        {
            _wasWindAirborne = false;
            _justRescuedFromWind = true;
            if (_windTumbleTimer > 0f) EndWindTumble(snapToNav: false);
        }

        public bool ConsumeJustRescuedFromWind()
        {
            if (!_justRescuedFromWind) return false;
            _justRescuedFromWind = false;
            return true;
        }

        public float ComputeTraitWorkMultiplier()
        {
            EnsureTraitsAssigned();
            float mul = 1f;
            var wl = GetWorldLoopModifiers();
            bool isNight = wl != null && wl.IsNightTime;
            string bId = TownBuildingRegistry.IsAlive(_assignedBuilding) ? _assignedBuilding.BuildingId : string.Empty;

            mul *= EvalSingleTraitWorkMul(_primaryTrait, isNight, bId);
            if (_secondaryTrait != TuanziTraitId.None && _secondaryTrait != _primaryTrait)
                mul *= EvalSingleTraitWorkMul(_secondaryTrait, isNight, bId);
            return Mathf.Clamp(mul, 0.70f, 1.85f);
        }

        private static float EvalSingleTraitWorkMul(TuanziTraitId id, bool isNight, string buildingId)
        {
            var def = TuanziTraitLibrary.Find(id);
            if (def == null) return 1f;
            float m = def.WorkEffMul;
            if (id == TuanziTraitId.NightOwl) m += isNight ? def.NightWorkBonus : -def.DayWorkPenalty;
            if (id == TuanziTraitId.Foodie && (buildingId == "B_CozyBakery" || buildingId == "B_WarmCanteen")) m += 0.15f;
            if (id == TuanziTraitId.Strongman && (buildingId == "B_LumberCamp" || buildingId == "B_StoneQuarry" || buildingId == "B_MaterialWorkshop" || buildingId == "B_FineCraftFactory")) m += 0.25f;
            if (id == TuanziTraitId.DessertLover && (buildingId == "B_MilkTeaShop" || buildingId == "B_BerryKitchen" || buildingId == "B_CozyBakery")) m += 0.20f;
            return m;
        }

        public float ComputeTraitSatietyDrainMul()
        {
            EnsureTraitsAssigned();
            return GetTraitFieldMul(d => d.SatietyDrainMul);
        }

        public float ComputeTraitStaminaDrainMul()
        {
            EnsureTraitsAssigned();
            return GetTraitFieldMul(d => d.StaminaDrainMul);
        }

        public float ComputeTraitMoodDrainMul()
        {
            EnsureTraitsAssigned();
            float seasonMood = TownSeasonServiceRegistry.IsAlive(TownSeasonServiceRegistry.Current)
                ? TownSeasonServiceRegistry.Current.MoodDrainMultiplier
                : 1f;
            return GetTraitFieldMul(d => d.MoodDrainMul) * seasonMood;
        }

        public float ComputeTraitSlackChanceMul()
        {
            EnsureTraitsAssigned();
            var wl = GetWorldLoopModifiers();
            if (wl != null && wl.IsNightTime && (_primaryTrait == TuanziTraitId.NightOwl || _secondaryTrait == TuanziTraitId.NightOwl))
                return 0.15f;
            return GetTraitFieldMul(d => d.SlackChanceMul);
        }

        public float ComputeTraitRestRecoveryMul()
        {
            EnsureTraitsAssigned();
            float m = GetTraitFieldMul(d => d.RestRecoveryMul);
            if (_specialCareBoostTimer > 0f) m *= 2.0f;
            return m;
        }

        public void GetTraitVoiceTuning(out float pitchOffset, out float tempoMul)
        {
            EnsureTraitsAssigned();
            var p = TuanziTraitLibrary.Find(_primaryTrait);
            pitchOffset = p != null ? p.VoicePitchOffset : 0f;
            tempoMul = p != null ? p.VoiceTempoMul : 1f;
        }

        private float GetTraitFieldMul(System.Func<TuanziTraitDef, float> selector)
        {
            float m = 1f;
            var p = TuanziTraitLibrary.Find(_primaryTrait);
            if (p != null) m *= selector(p);
            if (_secondaryTrait != TuanziTraitId.None && _secondaryTrait != _primaryTrait)
            {
                var s = TuanziTraitLibrary.Find(_secondaryTrait);
                if (s != null) m *= Mathf.Lerp(1f, selector(s), 0.65f);
            }
            return m;
        }

        public void ActivateSpecialDropBuff(string kind, ITownBuilding building)
        {
            _specialCareBoostTimer = 10f;
            _specialCareKind = kind;
            bool isCafe = kind == "Cafe";
            needs.stamina = Mathf.Min(100f, needs.stamina + (isCafe ? 42f : 38f));
            needs.mood = Mathf.Min(100f, needs.mood + (isCafe ? 32f : 44f));
            needs.ClampAll();
            WasInterruptedFromSlack = false;

            string quip = isCafe
                ? "哇! 一口冰美式满血复活!"
                : "噗通! 温泉咕噜咕噜太爽啦~";
            ShowQuipInternal(quip, isCafe ? BubbleIcon.Sparkle : BubbleIcon.Sleep, BubbleTone.Happy, 4.2f);
            _facade?.ExpressionController?.SetExpression(TuanziExpressionController.TuanziExpression.Happy);

            EventBus.Publish(new TownSpecialPlayVfxEvent(
                isCafe ? "CoffeeZap" : "SteamBubble",
                transform.position + Vector3.up * 0.6f, 12));
            EventBus.Publish(new TuanziSpecialDropEvent(
                gameObject, DisplayName, building != null ? building.BuildingId : "",
                building != null ? building.DisplayName : kind, kind, transform.position));
        }

        public void ReactToFirstPersonWave(Vector3 actorPos)
        {
            EnsureInitialized();
            FacePositionXZ(actorPos, 0f);
            needs.mood = Mathf.Min(100f, needs.mood + 15f);
            needs.ClampAll();
            _facade?.ExpressionController?.SetExpression(TuanziExpressionController.TuanziExpression.Happy);
            _facade?.ExpressionController?.SetDeform(0f, 22f);
            string[] replies =
            {
                "呀! 挥手比心收到啦~",
                "嗨嗨! 今天超级开心!",
                "嘿嘿! 贴贴好朋友~",
                "收到你的小心心啦!"
            };
            string picked = replies[Mathf.Abs(GetInstanceID()) % replies.Length];
            ShowQuipInternal(picked, BubbleIcon.Sparkle, BubbleTone.Happy, 3.6f);
            EventBus.Publish(new TownSpecialPlayVfxEvent("Heart", transform.position + Vector3.up * 0.9f, 6));
        }

        public void TickSpecialCareTimer(float dt)
        {
            if (_specialCareBoostTimer > 0f)
            {
                _specialCareBoostTimer = Mathf.Max(0f, _specialCareBoostTimer - dt);
                if (_specialCareBoostTimer <= 0f) _specialCareKind = string.Empty;
            }
        }
    }
}
