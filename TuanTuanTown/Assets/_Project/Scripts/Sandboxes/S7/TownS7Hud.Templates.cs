using System;
using System.Collections.Generic;
using System.IO;
using TuanTuanTown.GridBuilding;
using UnityEngine;
using UnityEngine.UI;

namespace TuanTuanTown.Sandbox.S7
{
    public sealed partial class TownS7Hud
    {
        enum TemplateStep { Library, First, Second, Name, Preview, Confirm, Delete }
        TemplateStep _step;
        RectTransform _library;
        Text _caption, _hint;
        Button _primary, _back, _prev, _next, _remove;
        InputField _templateName;
        List<TownTemplate> _saved;
        TownTemplate _plan;
        int _page;
        Vector2Int _corner, _origin;
        Material _outlineInk;
        readonly List<LineRenderer> _lines=new List<LineRenderer>();

        public bool TypingTemplateName => _templateName != null && _templateName.isFocused;

        public void OpenTemplates()
        {
            if(_library==null)
            {
                _library=Block(_root,"建筑模板",TopRight,TopRight,new Vector2(-18,-112),new Vector2(350,282));
                Label(_library,"Title","建筑模板   /   本机共享",18,10,265,30,17,Ink,TextAnchor.MiddleLeft,true);
                PillButton(_library,"Close","关闭",274,10,58,30,()=>_town.EnterGrabMode());
                _caption=Label(_library,"Title2","",18,46,314,30,15,Ink,TextAnchor.MiddleLeft,true);
                _hint=Label(_library,"Hint","",18,79,314,91,14,Ink,TextAnchor.UpperLeft,false,true);
                _prev=PillButton(_library,"Prev","上一份",18,176,90,34,()=>Browse(_page-1));
                _next=PillButton(_library,"Next","下一份",115,176,90,34,()=>Browse(_page+1));
                _remove=PillButton(_library,"Remove","删除",245,176,87,34,()=>ShowStep(TemplateStep.Delete));
                _back=PillButton(_library,"Back","返回",18,226,142,38,BackTemplate);
                _primary=PillButton(_library,"Apply","保存",170,226,162,38,ApplyTemplate,14,Honey);
                var box=Pill(_library,"Name",18,173,314,40,Card,true);
                _templateName=box.gameObject.AddComponent<InputField>();
                _templateName.targetGraphic=box;
                _templateName.textComponent=Label(box.transform,"Text","",12,0,290,40,15,Ink);
                _templateName.characterLimit=18;
                _templateName.textComponent.supportRichText=false;
                _caption.supportRichText=false;
                ApplyCanvasLayer();
            }
            _town.GridBuilding.BeginTemplate();
            _library.gameObject.SetActive(true);
            _library.SetAsLastSibling();
            try { _saved=TownTemplate.Load(TownTemplate.Folder); }
            catch(Exception e){AddNotice("读取失败 · "+e.Message,true,null);_town.EnterGrabMode();return;}
            Browse(0);
        }

        void Browse(int index)
        {
            _page=Mathf.Clamp(index,0,Mathf.Max(0,_saved.Count-1));
            _plan=_saved.Count==0?null:_saved[_page];
            ShowStep(TemplateStep.Library);
        }

        void BackTemplate()
        {
            if(_step==TemplateStep.Library) ShowStep(TemplateStep.First);
            else if(_step==TemplateStep.Confirm) ShowStep(TemplateStep.Preview);
            else if(_step==TemplateStep.Name) ShowStep(TemplateStep.First);
            else Browse(_page);
        }

        void ShowStep(TemplateStep step)
        {
            _step=step;
            bool library=step==TemplateStep.Library;
            foreach(var line in _lines) line.enabled=false;
            _prev.gameObject.SetActive(library && _saved.Count>1);
            _next.gameObject.SetActive(library && _saved.Count>1);
            _prev.interactable=_page>0;
            _next.interactable=_page+1<_saved.Count;
            _remove.gameObject.SetActive(library && _plan!=null);
            _templateName.gameObject.SetActive(step==TemplateStep.Name);
            _primary.gameObject.SetActive(library && _plan!=null || step==TemplateStep.Name ||
                step==TemplateStep.Confirm || step==TemplateStep.Delete);
            _primary.interactable=true;
            _back.GetComponentInChildren<Text>().text=library?"框选新模板":step==TemplateStep.Name?"重新框选":
                step==TemplateStep.Confirm?"重新选址":"返回模板库";
            _caption.text=_plan?.title??"还没有模板";
            string action="预览放置";
            switch(step)
            {
                case TemplateStep.Library:
                    _hint.text=_plan==null?"点击「框选新模板」，再依次点击地面的两个对角。保存后，在其他小镇也能找到它。":
                        _plan.Summary+"\n\n第 "+(_page+1)+" / "+_saved.Count+" 份 · 含地表和建筑外观";
                    break;
                case TemplateStep.First:
                case TemplateStep.Second:
                    _caption.text=step==TemplateStep.First?"① 点击区域的第一个角":"② 点击对角完成框选";
                    _hint.text="只保存完整落在框内的建筑与装饰。道路和地表一起保存，奇观按地基复制。";
                    break;
                case TemplateStep.Name:
                    _caption.text="为这片街区取个名字";
                    _templateName.text=DateTime.Now.ToString("街区 MM-dd HH:mm");
                    _hint.text=_plan.Summary+"\n\n点击下方名称即可修改。";
                    action="保存建筑模板";
                    break;
                case TemplateStep.Preview:
                    _hint.text="移动鼠标预览，点击空地锁定位置。";
                    break;
                case TemplateStep.Confirm:
                    action="确认建造";
                    break;
                case TemplateStep.Delete:
                    _hint.text="删除后所有存档都将失去这份模板。已建成的街区不受影响。";
                    action="确认删除";
                    break;
            }
            _primary.GetComponentInChildren<Text>(true).text=action;
        }

        void ApplyTemplate()
        {
            try
            {
                switch(_step)
                {
                    case TemplateStep.Library: ShowStep(TemplateStep.Preview);break;
                    case TemplateStep.Delete:
                        File.Delete(_plan.file);
                        _saved.RemoveAt(_page);
                        Browse(_page);
                        break;
                    case TemplateStep.Name:
                        _plan.Save(_templateName.text,TownTemplate.Folder);
                        _saved.Insert(0,_plan);
                        Browse(0);
                        AddNotice("模板已保存，其他存档也可使用",false,null);
                        break;
                    case TemplateStep.Confirm:
                        string reason=_town.GridBuilding.PlaceTemplate(_plan,_origin);
                        if(reason!=null){_hint.text=reason;return;}
                        AddNotice(_plan.title+" · 已按模板建造",false,null);
                        _town.EnterGrabMode();
                        break;
                }
            }
            catch(Exception e){_hint.text=e.Message;}
        }

        void UpdateTemplates()
        {
            if(_library==null || !_library.gameObject.activeSelf) return;
            var grid=_town.GridBuilding;
            if(grid.CurrentMode!=BuildToolMode.Template || !IsVisible)
            {
                _library.gameObject.SetActive(false);
                foreach(var line in _lines) line.enabled=false;
                if(grid.CurrentMode==BuildToolMode.Template) _town.EnterGrabMode();
                return;
            }
            if(_step!=TemplateStep.First && _step!=TemplateStep.Second && _step!=TemplateStep.Preview) return;
            if(Time.timeScale<=0 || !grid.TemplateCursor(out var cell)) return;
            bool click=Input.GetMouseButtonDown(0);
            if(_step==TemplateStep.Preview)
            {
                var pos=cell-_plan.size/2;
                if(!click && _lines.Count>0 && _lines[0].enabled && pos==_origin) return;
                _origin=pos;
                string error=grid.CheckTemplate(_plan,pos,out var cost);
                if(click && error==null) ShowStep(TemplateStep.Confirm);
                _hint.text=error??(_step==TemplateStep.Confirm?"将覆盖框内地表。批量建造无法一键撤销。":"点击空地锁定位置，红框表示不可放置。")
                    +"\n"+(cost.Length>0?cost:"无需材料");
                DrawArea(pos,_plan.size,error==null,_plan);
                return;
            }
            if(_step==TemplateStep.First) _corner=cell;
            var min=Vector2Int.Min(cell,_corner);
            var size=Vector2Int.Max(cell,_corner)-min+Vector2Int.one;
            bool valid=grid.Grid.GetPrimaryBoundsFailure(min,size)==PlacementFailReason.None;
            DrawArea(min,size,valid,null);
            if(_step==TemplateStep.Second) _caption.text=$"② 点击对角完成框选   {size.x} × {size.y}";
            if(!click || !valid) return;
            if(_step==TemplateStep.First){ShowStep(TemplateStep.Second);return;}
            _plan=grid.CaptureTemplate(new RectInt(min,size));
            ShowStep(TemplateStep.Name);
            DrawArea(min,size,true,null);
        }

        void DrawArea(Vector2Int start,Vector2Int size,bool valid,TownTemplate plan)
        {
            var grid=_town.GridBuilding;
            if(_outlineInk==null) _outlineInk=new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            _outlineInk.SetColor("_BaseColor",valid?new Color(.12f,.91f,.68f):new Color(1,.23f,.2f));
            int count=0;
            void Outline(Vector2Int pos,Vector2Int extent,float width)
            {
                if(count==_lines.Count)
                {
                    var go=new GameObject("模板范围");
                    go.transform.SetParent(grid.transform,false);
                    var lr=go.AddComponent<LineRenderer>();
                    lr.sharedMaterial=_outlineInk;
                    lr.positionCount=4;
                    lr.loop=true;
                    lr.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                    _lines.Add(lr);
                }
                var line=_lines[count++];
                line.enabled=true;
                line.startWidth=line.endWidth=width;
                var a=grid.Grid.GetPrimaryFootprintWorldCenter(pos,Vector2Int.zero)+Vector3.up*.18f;
                var b=grid.Grid.GetPrimaryFootprintWorldCenter(pos+extent,Vector2Int.zero)+Vector3.up*.18f;
                line.SetPosition(0,a);line.SetPosition(1,new Vector3(a.x,a.y,b.z));
                line.SetPosition(2,b);line.SetPosition(3,new Vector3(b.x,b.y,a.z));
            }
            Outline(start,size,.18f);
            if(plan!=null) foreach(var part in plan.buildings)
            {
                var def=grid.Catalog.FindBuilding(part.id);
                if(def!=null) Outline(start+part.offset,GridMath.GetRotatedSize(def.primaryFootprint,part.rotation),.1f);
            }
            for(int i=count;i<_lines.Count;i++) _lines[i].enabled=false;
        }
    }
}
