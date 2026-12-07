using System.Collections.Generic;
using UnityEngine;

namespace TuanTuanTown.TuanziAI
{
    /// <summary>
    /// Self-contained M5_TuanziAI catalog mapping all 10 Pack1 professions and 3 head plants
    /// to Prefabs/Accessories without referencing M4_GridBuilding.
    /// </summary>
    [CreateAssetMenu(fileName = "TuanziProfessionCatalog", menuName = "TuanTuanTown/TuanziAI/Profession Catalog")]
    public class TuanziProfessionCatalogSO : ScriptableObject
    {
        public List<TuanziProfessionSpec> professions = new List<TuanziProfessionSpec>();
        public List<TuanziPlantSpec> plants = new List<TuanziPlantSpec>();

        /// <summary>Returns the profession entry matching id, or falls back to the first catalog entry.</summary>
        public TuanziProfessionSpec GetSpec(TuanziProfessionId id)
        {
            for (int i = 0; i < professions.Count; i++)
            {
                if (professions[i] != null && professions[i].professionId == id)
                {
                    return professions[i];
                }
            }
            return professions.Count > 0 ? professions[0] : null;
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

        /// <summary>Maps a Pack1 building ID and construction state to its assigned worker profession.</summary>
        public static TuanziProfessionId ResolveProfessionForBuilding(string buildingId, bool isConstructed)
        {
            if (!isConstructed)
            {
                return TuanziProfessionId.Lumber;
            }

            switch (buildingId)
            {
                case "B_WheatFarm":
                    return TuanziProfessionId.Farmer;
                case "B_LumberCamp":
                    return TuanziProfessionId.Lumber;
                case "B_CozyBakery":
                    return TuanziProfessionId.Chef;
                case "B_TownPlaza":
                    return TuanziProfessionId.Mayor;
                case "B_MushroomCottage":
                    return TuanziProfessionId.Citizen;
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
                case TuanziProfessionId.Citizen:
                default:
                    return new[] { "早安马克杯满上~", "小镇今天真热闹!", "晒着太阳发呆中~" };
            }
        }
    }
}
