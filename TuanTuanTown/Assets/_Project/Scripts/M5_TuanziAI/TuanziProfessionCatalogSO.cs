using System.Collections.Generic;
using UnityEngine;

namespace TuanTuanTown.TuanziAI
{
    /// <summary>
    /// Self-contained catalog mapping professions and head plants to accessory prefabs.
    /// </summary>
    [CreateAssetMenu(fileName = "TuanziProfessionCatalog", menuName = "TuanTuanTown/TuanziAI/Profession Catalog")]
    public class TuanziProfessionCatalogSO : ScriptableObject
    {
        public List<TuanziProfessionSpec> professions = new List<TuanziProfessionSpec>();
        public List<TuanziPlantSpec> plants = new List<TuanziPlantSpec>();

        /// <summary>Returns the requested profession, then Citizen, then the first available entry.</summary>
        public TuanziProfessionSpec GetSpec(TuanziProfessionId id)
        {
            TuanziProfessionSpec citizen = null;
            TuanziProfessionSpec first = null;
            foreach (var spec in professions)
            {
                if (spec == null) continue;
                if (spec.professionId == id) return spec;
                if (spec.professionId == TuanziProfessionId.Citizen) citizen = spec;
                first ??= spec;
            }
            return citizen ?? first;
        }

        /// <summary>Looks up a profession entry by string roleKey, defaulting to Citizen.</summary>
        public TuanziProfessionSpec GetSpecByRoleKey(string roleKey)
        {
            if (string.IsNullOrEmpty(roleKey)) return GetSpec(TuanziProfessionId.Citizen);
            for (int i = 0; i < professions.Count; i++)
            {
                if (professions[i] != null && professions[i].roleKey == roleKey)
                {
                    return professions[i];
                }
            }
            return GetSpec(TuanziProfessionId.Citizen);
        }

        /// <summary>Returns the sprout/flower/mushroom prefab associated with a non-default plant id.</summary>
        public GameObject GetPlantPrefab(TuanziPlantId plantId)
        {
            if (plantId == TuanziPlantId.Default) return null;
            for (int i = 0; i < plants.Count; i++)
            {
                if (plants[i] != null && plants[i].plantId == plantId)
                {
                    return plants[i].prefab;
                }
            }
            return null;
        }

        /// <summary>Maps a building ID and construction state to its assigned worker profession.</summary>
        public static TuanziProfessionId ResolveProfessionForBuilding(string buildingId, bool isConstructed)
        {
            if (!isConstructed)
            {
                return TuanziProfessionId.Lumber;
            }

            switch (TuanTuanTown.Core.FestivalCatalog.FamilyOf(buildingId))
            {
                case "B_WheatFarm":
                case "B_StrawberryOrchard":
                    return TuanziProfessionId.Farmer;
                case "B_LumberCamp":
                case "B_GlazeKiln":
                case TuanTuanTown.Core.MarketCatalog.Mill:
                case "B_MaterialWorkshop":
                    return TuanziProfessionId.Lumber;
                case "B_BerryKitchen":
                case "B_CozyBakery":
                case "B_WarmCanteen":
                    return TuanziProfessionId.Chef;
                case "B_TownPlaza":
                    return TuanziProfessionId.Mayor;
                case "B_TuanziWarehouse":
                    return TuanziProfessionId.Merchant;
                case "B_ResearchInstitute":
                    return TuanziProfessionId.Scholar;
                case "B_StoneQuarry":
                    return TuanziProfessionId.Miner;
                case "B_DairyRanch":
                    return TuanziProfessionId.Cowboy;
                case "B_CraftWorkshop":
                    return TuanziProfessionId.Artisan;
                case "B_MilkTeaShop":
                    return TuanziProfessionId.Patissier;
                case "B_ConvenienceStore":
                case "B_CornerCafe":
                    return TuanziProfessionId.Clerk;
                case "B_FineCraftFactory":
                    return TuanziProfessionId.CraftMaster;
                case "B_OnsenBathhouse":
                    return TuanziProfessionId.OnsenGuest;
                case "B_ClawArcade":
                    return TuanziProfessionId.Shopper;
                case "B_DreamFerrisWheel":
                    return TuanziProfessionId.CelebrationStar;
                case "B_MushroomCottage":
                case "B_CreamApartment":
                case "B_GardenVilla":
                default:
                    return TuanziProfessionId.Citizen;
            }
        }

        /// <summary>Returns the localized UI display title for a profession ID.</summary>
        public static string GetDefaultDisplayName(TuanziProfessionId id)
        {
            switch (id)
            {
                case TuanziProfessionId.Citizen:  return "市民";
                case TuanziProfessionId.Farmer:   return "农夫";
                case TuanziProfessionId.Lumber:   return "木工";
                case TuanziProfessionId.Chef:     return "面包师";
                case TuanziProfessionId.Mayor:    return "镇长";
                case TuanziProfessionId.Merchant: return "旅商";
                case TuanziProfessionId.Shopper:  return "顾客";
                case TuanziProfessionId.Gardener: return "花匠";
                case TuanziProfessionId.Miner:    return "矿工";
                case TuanziProfessionId.Postman:  return "邮差";
                case TuanziProfessionId.Scholar:  return "研究员";
                case TuanziProfessionId.Cowboy:   return "牧场牛仔";
                case TuanziProfessionId.Artisan:  return "手作匠";
                case TuanziProfessionId.Patissier: return "甜点师";
                case TuanziProfessionId.Clerk:    return "店员";
                case TuanziProfessionId.CraftMaster: return "工艺大师";
                case TuanziProfessionId.OnsenGuest: return "温泉汤客";
                case TuanziProfessionId.CelebrationStar: return "庆典之星";
                default:                          return "团子";
            }
        }

        /// <summary>Returns default localized work quips shown in speech bubbles for a profession.</summary>
        public static string[] GetDefaultWorkQuips(TuanziProfessionId id)
        {
            switch (id)
            {
                case TuanziProfessionId.Farmer:
                    return new[] { "麦穗金灿灿的~", "等一场太阳小雨~", "丰收在望啦!" };
                case TuanziProfessionId.Lumber:
                    return new[] { "嘿咻嘿咻砍木头!", "安全帽戴稳稳!", "叮当施工超起劲!" };
                case TuanziProfessionId.Chef:
                    return new[] { "面包刚出炉香喷喷~", "揉面揉到胳膊圆~", "请慢用热乎法棍!" };
                case TuanziProfessionId.Mayor:
                    return new[] { "叮铃铃~ 全镇集合!", "今天也要元气建设!", "路面铺得真平整~" };
                case TuanziProfessionId.Merchant:
                    return new[] { "背包里全是好宝贝!", "来看看特产杂货~", "走街串巷心情好!" };
                case TuanziProfessionId.Shopper:
                    return new[] { "买点面包带回家~", "逛街逛得腿酸啦~", "这家店好可爱!" };
                case TuanziProfessionId.Gardener:
                    return new[] { "浇浇水花儿快长高~", "小雏菊今天也很精神!", "松松土晒晒太阳~" };
                case TuanziProfessionId.Miner:
                    return new[] { "亮晶晶的小矿石~", "头灯电力满满!", "叮叮当当挖宝藏!" };
                case TuanziProfessionId.Postman:
                    return new[] { "快递使命必达!", "大路走起来真快~", "给小镇送去好消息!" };
                case TuanziProfessionId.Scholar:
                    return new[] { "试管又冒泡啦!", "图纸画反啦，重来!", "今天也有小发现!" };
                case TuanziProfessionId.Cowboy:
                    return new[] { "哞~ 开饭啦!", "牛奶桶沉甸甸!", "牛仔帽差点吹飞啦!" };
                case TuanziProfessionId.Artisan:
                    return new[] { "调个草莓粉试试~", "颜料又蹭到帽子啦!", "小摆件晾好啦!" };
                case TuanziProfessionId.Patissier:
                    return new[] { "珍珠咕嘟煮好了!", "今天的蛋糕歪了一点~", "请慢用三分糖奶茶!" };
                case TuanziProfessionId.Clerk:
                    return new[] { "欢迎光临呀!", "一二三，数漏了一份!", "端稳端稳，门槛来啦!" };
                case TuanziProfessionId.Citizen:
                default:
                    return new[] { "早安马克杯满上~", "小镇今天真热闹!", "晒着太阳发呆中~" };
            }
        }
    }
}
