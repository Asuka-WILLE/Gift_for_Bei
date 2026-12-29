using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using TuanTuanTown.Core;

namespace TuanTuanTown.GridBuilding
{
    [Serializable]
    public sealed class TownTemplate
    {
        [Serializable]
        public class Part
        {
            public string id;
            public Vector2Int offset;
            public int rotation, level, variant;
        }
        public int version=1;
        public string title;
        public Vector2Int size;
        public List<Part> buildings=new List<Part>(), roads=new List<Part>(), decor=new List<Part>();
        public byte[] ground;
        [NonSerialized] public string file;
        public string Summary => $"{size.x}×{size.y} 格   建筑 {buildings.Count} · 道路 {roads.Count} · 装饰 {decor.Count}";
        public static string Folder => Path.Combine(Application.persistentDataPath,"Release","Templates");

        public bool Valid => version==1 && size.x>0 && size.y>0 && size.x<=512 && size.y<=512 &&
            ground!=null && ground.Length==size.x*size.y && buildings!=null && roads!=null && decor!=null &&
            buildings.TrueForAll(ValidPart) && roads.TrueForAll(ValidPart) && decor.TrueForAll(ValidPart);
        static bool ValidPart(Part p)=>p!=null && !string.IsNullOrEmpty(p.id) && p.rotation>=0 && p.rotation<4 &&
            p.variant>=0 && p.variant<4 && p.offset.x>=0 && p.offset.y>=0 && p.offset.x<1024 && p.offset.y<1024;

        public void Save(string name,string directory)
        {
            if(!Valid) throw new InvalidDataException("模板格式无效");
            title=string.IsNullOrWhiteSpace(name) ? DateTime.Now.ToString("街区 MM-dd HH:mm") : name.Trim();
            Directory.CreateDirectory(directory);
            string path=Path.Combine(directory,Guid.NewGuid().ToString("N")+".json");
            File.WriteAllText(path+".tmp",JsonUtility.ToJson(this));
            File.Move(path+".tmp",path);
            file=path;
        }
        public static List<TownTemplate> Load(string directory)
        {
            var result=new List<TownTemplate>();
            if(!Directory.Exists(directory)) return result;
            foreach(string path in Directory.GetFiles(directory,"*.json"))
            {
                try
                {
                    var item=JsonUtility.FromJson<TownTemplate>(File.ReadAllText(path));
                    if(item==null || !item.Valid) continue;
                    item.file=path;
                    result.Add(item);
                }
                catch(Exception ex){Debug.LogWarning("跳过不可读的模板 "+ex.Message);}
            }
            result.Sort((a,b)=>File.GetLastWriteTimeUtc(b.file).CompareTo(File.GetLastWriteTimeUtc(a.file)));
            return result;
        }
    }

    public partial class GridBuildingController
    {
        public void BeginTemplate()
        {
            ExitBuildMode();
            SelectBuilding(null);
            _mode=BuildToolMode.Template;
            PublishModeChanged();
        }

        public bool TemplateCursor(out Vector2Int cell)
        {
            cell=default;
            if(!InputEnabled || IsPointerOverUi() || !TryGetMouseGroundPoint(out var hit)) return false;
            cell=_grid.WorldToPrimaryCell(hit);
            return _grid.IsPrimaryInBounds(cell,Vector2Int.one);
        }

        static bool ContainsPart(Vector2Int size,Vector2Int offset,Vector2Int extent)
            => offset.x>=0 && offset.y>=0 && offset.x+extent.x<=size.x && offset.y+extent.y<=size.y;

        public TownTemplate CaptureTemplate(RectInt area)
        {
            if(area.width<=0 || area.height<=0 || _grid.GetPrimaryBoundsFailure(area.min,area.size)!=PlacementFailReason.None)
                throw new InvalidOperationException("请在已解锁区域内框选");
            var t=new TownTemplate{size=area.size,ground=new byte[area.width*area.height]};
            foreach(var b in _buildings.Values)
            {
                var offset=b.PrimaryOrigin-area.min;
                if(!ContainsPart(t.size,offset,GridMath.GetRotatedSize(b.Definition.primaryFootprint,b.RotationSteps))) continue;
                t.buildings.Add(new TownTemplate.Part{id=b.BuildingId,offset=offset,rotation=b.RotationSteps,
                    level=FestivalCatalog.IsWonder(b.BuildingId)?1:b.CurrentLevel,variant=b.CurrentVariant});
            }
            foreach(var r in _roads.Values)
                if(area.Contains(r.PrimaryCell)) t.roads.Add(new TownTemplate.Part{id=r.Style.styleId,offset=r.PrimaryCell-area.min});
            foreach(var d in _decorations.Values)
            {
                var offset=d.SubOrigin-area.min*2;
                if(ContainsPart(t.size*2,offset,GridMath.GetRotatedSize(d.Definition.subFootprint,d.RotationSteps)))
                    t.decor.Add(new TownTemplate.Part{id=d.Definition.decorId,offset=offset,rotation=d.RotationSteps});
            }
            for(int i=0;i<t.ground.Length;i++)
                t.ground[i]=groundPaintController.GetCellMaterial(area.min+new Vector2Int(i%area.width,i/area.width));
            return t;
        }

        // Simulate on an empty rectangle before spending or modifying the town.
        public string CheckTemplate(TownTemplate t,Vector2Int origin,out string price)
        {
            price="";
            if(!t.Valid) return "模板数据无效";
            if(_grid.GetPrimaryBoundsFailure(origin,t.size)!=PlacementFailReason.None) return "超出已解锁区域";
            if(!_grid.CanPlaceBuilding(origin,t.size,0,out _)) return "选区已有建筑、道路或装饰，请换一片空地";
            var sim=new TownGridData(t.size.x,t.size.y,Vector3.zero);
            int key=1;
            const string invalid="模板内容冲突或素材不可用";
            foreach(var p in t.roads)
            {
                if(catalog.FindRoadStyle(p.id)==null || !sim.CanPlaceRoad(p.offset,out _)) return invalid;
                sim.OccupyPrimary(p.offset,Vector2Int.one,GridOccupantKind.Road,key++);
            }
            var costs=new Dictionary<TownResourceType,int>();
            bool charge=ShouldEnforceEconomy(out var economy);
            foreach(var p in t.buildings)
            {
                var def=catalog.FindBuilding(p.id);
                if(MarketCatalog.Locked(p.id)) return "请先在星愿邮局解锁「"+MarketCatalog.Find(p.id).Name+"」";
                if(def==null || p.level<1 || p.level>4) return invalid;
                if(FestivalCatalog.IsWonder(p.id))
                {
                    if(p.level!=1) return "奇观须从地基开始";
                }
                var extent=GridMath.GetRotatedSize(def.primaryFootprint,p.rotation);
                if(!sim.CanPlaceBuilding(p.offset,extent,0,out _)) return invalid;
                sim.OccupyPrimary(p.offset,extent,GridOccupantKind.Building,key++);
                if(!charge) continue;
                if(!economy.IsBuildingUnlocked(p.id,out var why)) return def.displayName+" · "+why;
                foreach(var cost in economy.GetBuildCost(p.id,p.level))
                {
                    costs.TryGetValue(cost.resource,out int total);
                    costs[cost.resource]=total+cost.amount;
                }
            }
            foreach(var p in t.decor)
            {
                if(MarketCatalog.Locked(p.id)) return "请先在星愿礼盒解锁「"+MarketCatalog.Find(p.id).Name+"」";
                var def=catalog.FindDecoration(p.id);
                if(def==null) return invalid;
                var extent=GridMath.GetRotatedSize(def.subFootprint,p.rotation);
                if(!sim.CanPlaceDecor(p.offset,extent,def.allowOverRoad,0,out _)) return invalid;
                sim.OccupySubRect(p.offset,extent,GridOccupantKind.Decor,key++,def.allowOverRoad);
            }
            string missing=null;
            foreach(var cost in costs)
            {
                var name=ResourceAmount.GetDisplayName(cost.Key);
                price+=name+" "+cost.Value+"  ";
                int deficit=cost.Value-economy.GetAmount(cost.Key);
                if(deficit>0 && missing==null) missing=$"{name}还差 {deficit}";
            }
            return missing;
        }

        public string PlaceTemplate(TownTemplate t,Vector2Int origin)
        {
            string error=CheckTemplate(t,origin,out _);
            if(error!=null) return error;
            var undo=new Stack<Action>();
            bool charge=ShouldEnforceEconomy(out var economy);
            return ApplyUrbanPlan<string>(()=>
            {
                try
                {
                    foreach(var p in t.roads)
                    {
                        var cell=origin+p.offset;
                        if(!TryPaintRoad(cell,p.id,out var fail)) throw new InvalidOperationException(fail.ToString());
                        undo.Push(()=>TryEraseRoad(cell));
                    }
                    foreach(var p in t.buildings)
                    {
                        if(!TryPlaceBuilding(p.id,p.level,p.variant,origin+p.offset,p.rotation,true,out var b,out var fail))
                            throw new InvalidOperationException(fail.ToString());
                        undo.Push(()=>
                        {
                            TryDemolishBuilding(b);
                            if(charge) economy.RefundFullBuildCost(p.id,p.level);
                        });
                    }
                    foreach(var p in t.decor)
                    {
                        if(!TryPlaceDecor(p.id,origin*2+p.offset,p.rotation,out var d,out var fail))
                            throw new InvalidOperationException(fail.ToString());
                        undo.Push(()=>TryRemoveDecor(d));
                    }
                    for(int i=0;i<t.ground.Length;i++)
                        groundPaintController.PaintCell(origin+new Vector2Int(i%t.size.x,i/t.size.x),t.ground[i]);
                    groundPaintController.UploadTextureAndApply();
                    return null;
                }
                catch(Exception ex)
                {
                    bool previous=_isReplayingHistory;
                    _isReplayingHistory=true;
                    try {while(undo.Count>0) undo.Pop()();}
                    finally {_isReplayingHistory=previous;}
                    return "放置失败 · "+ex.Message;
                }
            });
        }
    }
}
