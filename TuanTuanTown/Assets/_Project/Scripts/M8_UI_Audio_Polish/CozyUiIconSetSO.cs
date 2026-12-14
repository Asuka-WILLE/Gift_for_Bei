using TMPro;
using TuanTuanTown.Core;
using UnityEngine;

namespace TuanTuanTown.UIAudioPolish
{
    /// <summary>
    /// Identifiers of the common HUD / functional icons that <see cref="CozyUiIconSetSO"/> exposes
    /// and that <see cref="CozyUiTheme.GetUiIcon"/> can resolve (with a procedural fallback).
    /// </summary>
    public enum CozyUiIconId
    {
        Star = 0,
        Population = 1,
        Warehouse = 2,
        Roster = 3,
        Orders = 4,
        Milestones = 5,
        Gear = 6,
        Close = 7,
        Speed = 8,
        Lock = 9,
        BuildTab = 10,
        RoadTab = 11,
        DecorTab = 12,
        GroundTab = 13,
        ToolTab = 14,
        SaveDisk = 15,
        Check = 16
    }

    /// <summary>
    /// Phase 3 (Step 3A) art upgrade: centralized icon / font configuration for the cozy UI theme.
    ///
    /// Every slot is optional. When a slot is empty <see cref="CozyUiTheme"/> falls back to a
    /// procedurally generated SDF icon so the HUD never shows an empty square, and to a soft
    /// rounded OS font chain when <see cref="overrideFont"/> is empty.
    ///
    /// Slots are filled automatically by the editor tool
    /// <c>TuanTuanTown/Art/Bake UI Thumbnails</c> (TuanTuanThumbnailBaker), but artists can
    /// replace any sprite by hand at any time.
    /// </summary>
    [CreateAssetMenu(fileName = "CozyUiIconSet", menuName = "TuanTuanTown/UI/Cozy UI Icon Set")]
    public class CozyUiIconSetSO : ScriptableObject
    {
        [Header("Font Override (Optional)")]
        [Tooltip("圆润中文字体（TTF/OTF）。留空则使用 CozyUiTheme 的 OS 圆体回退链。")]
        public Font overrideFont;

        [Tooltip("TextMeshPro SDF 字体资源（需先导入 TMP Essentials）。绑定后标签用 SDF 子对象渲染；留空走原生 Text。")]
        public TMP_FontAsset overrideSdfFont;

        [Tooltip("可选的真实粗体 SDF 字体，用于标题和粗体标签。")]
        public TMP_FontAsset overrideBoldSdfFont;

        [Header("Inline Resource Icons (TMP Sprite Asset)")]
        [Tooltip("包含全部 19 种资源图标的 TMP_SpriteAsset，用于在任意文本中资源名称后自动附带对应图标。")]
        public TMP_SpriteAsset resourceSpriteAsset;

        [Header("Resource Icons (14 TownResourceType)")]
        public Sprite wood;
        public Sprite wheat;
        public Sprite bread;
        public Sprite gold;
        public Sprite stone;
        public Sprite plank;
        public Sprite brick;
        public Sprite strawberry;
        public Sprite milk;
        public Sprite milkTea;
        public Sprite warmMeal;
        public Sprite craftGoods;
        public Sprite blindBox;
        public Sprite happyHeart;

        [Header("HUD / Functional Icons")]
        public Sprite star;
        public Sprite population;
        public Sprite warehouse;
        public Sprite roster;
        public Sprite orders;
        public Sprite milestones;
        public Sprite gear;
        public Sprite close;
        public Sprite speed;
        public Sprite @lock; // "lock" is a C# keyword; the serialized field name stays "lock"
        public Sprite buildTab;
        public Sprite roadTab;
        public Sprite decorTab;
        public Sprite groundTab;
        public Sprite toolTab;
        public Sprite saveDisk;

        /// <summary>Returns the assigned sprite for a resource type, or null when the slot is empty.</summary>
        public Sprite GetResourceIcon(TownResourceType type)
        {
            switch (type)
            {
                case TownResourceType.Wood: return wood;
                case TownResourceType.Wheat: return wheat;
                case TownResourceType.Bread: return bread;
                case TownResourceType.Gold: return gold;
                case TownResourceType.Stone: return stone;
                case TownResourceType.Plank: return plank;
                case TownResourceType.Brick: return brick;
                case TownResourceType.Strawberry: return strawberry;
                case TownResourceType.Milk: return milk;
                case TownResourceType.MilkTea: return milkTea;
                case TownResourceType.WarmMeal: return warmMeal;
                case TownResourceType.CraftGoods: return craftGoods;
                case TownResourceType.BlindBox: return blindBox;
                case TownResourceType.HappyHeart: return happyHeart;
                default: return null;
            }
        }

        /// <summary>Returns the assigned sprite for a HUD icon id, or null when the slot is empty.</summary>
        public Sprite GetUiIcon(CozyUiIconId id)
        {
            switch (id)
            {
                case CozyUiIconId.Star: return star;
                case CozyUiIconId.Population: return population;
                case CozyUiIconId.Warehouse: return warehouse;
                case CozyUiIconId.Roster: return roster;
                case CozyUiIconId.Orders: return orders;
                case CozyUiIconId.Milestones: return milestones;
                case CozyUiIconId.Gear: return gear;
                case CozyUiIconId.Close: return close;
                case CozyUiIconId.Speed: return speed;
                case CozyUiIconId.Lock: return @lock;
                case CozyUiIconId.BuildTab: return buildTab;
                case CozyUiIconId.RoadTab: return roadTab;
                case CozyUiIconId.DecorTab: return decorTab;
                case CozyUiIconId.GroundTab: return groundTab;
                case CozyUiIconId.ToolTab: return toolTab;
                case CozyUiIconId.SaveDisk: return saveDisk;
                default: return null;
            }
        }

        /// <summary>
        /// Serialized field name that stores the sprite of a resource type.
        /// Kept in sync with <see cref="GetResourceIcon"/> for editor tooling.
        /// </summary>
        public static string GetResourceFieldName(TownResourceType type)
        {
            switch (type)
            {
                case TownResourceType.Wood: return nameof(wood);
                case TownResourceType.Wheat: return nameof(wheat);
                case TownResourceType.Bread: return nameof(bread);
                case TownResourceType.Gold: return nameof(gold);
                case TownResourceType.Stone: return nameof(stone);
                case TownResourceType.Plank: return nameof(plank);
                case TownResourceType.Brick: return nameof(brick);
                case TownResourceType.Strawberry: return nameof(strawberry);
                case TownResourceType.Milk: return nameof(milk);
                case TownResourceType.MilkTea: return nameof(milkTea);
                case TownResourceType.WarmMeal: return nameof(warmMeal);
                case TownResourceType.CraftGoods: return nameof(craftGoods);
                case TownResourceType.BlindBox: return nameof(blindBox);
                case TownResourceType.HappyHeart: return nameof(happyHeart);
                default: return null;
            }
        }

        /// <summary>
        /// Serialized field name that stores the sprite of a HUD icon id.
        /// Kept in sync with <see cref="GetUiIcon"/> for editor tooling.
        /// </summary>
        public static string GetUiIconFieldName(CozyUiIconId id)
        {
            switch (id)
            {
                case CozyUiIconId.Star: return nameof(star);
                case CozyUiIconId.Population: return nameof(population);
                case CozyUiIconId.Warehouse: return nameof(warehouse);
                case CozyUiIconId.Roster: return nameof(roster);
                case CozyUiIconId.Orders: return nameof(orders);
                case CozyUiIconId.Milestones: return nameof(milestones);
                case CozyUiIconId.Gear: return nameof(gear);
                case CozyUiIconId.Close: return nameof(close);
                case CozyUiIconId.Speed: return nameof(speed);
                case CozyUiIconId.Lock: return nameof(@lock);
                case CozyUiIconId.BuildTab: return nameof(buildTab);
                case CozyUiIconId.RoadTab: return nameof(roadTab);
                case CozyUiIconId.DecorTab: return nameof(decorTab);
                case CozyUiIconId.GroundTab: return nameof(groundTab);
                case CozyUiIconId.ToolTab: return nameof(toolTab);
                case CozyUiIconId.SaveDisk: return nameof(saveDisk);
                default: return null;
            }
        }
    }
}
