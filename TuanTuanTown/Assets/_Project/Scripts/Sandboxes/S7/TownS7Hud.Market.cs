using System;
using System.Collections.Generic;
using TuanTuanTown.Core;
using TuanTuanTown.EconomyProd;
using TuanTuanTown.TuanziAI;
using TuanTuanTown.UIAudioPolish;
using UnityEngine;
using UnityEngine.UI;

namespace TuanTuanTown.Sandbox.S7
{
    public sealed partial class TownS7Hud
    {
        RectTransform _marketShade,_marketPage;
        ITownBuilding _station;
        Button _lineButton;
        TownResourceType _goods=TownResourceType.Brick;
        int _quantity=10;
        Text _balance,_quote;
        readonly List<RectTransform> _flips=new List<RectTransform>();
        readonly List<RectTransform> _sparkles=new List<RectTransform>();
        WishSky _night;
        Button _skip;
        int _lastGold=-1;
        int _lastStock=-1;
        float _opening=-1;
        public bool MarketOpen=>_marketShade!=null && _marketShade.gameObject.activeSelf;
        static readonly Color BerryInk=CozyUiTheme.FromHex("#8D4773");
        public void CloseMarket()
        {
            _opening=-1;
            if(_marketShade!=null) _marketShade.gameObject.SetActive(false);
            _station=null;
        }

        static readonly Color Moonlight=CozyUiTheme.FromHex("#FFEBB6");
        static readonly Color Pearl=CozyUiTheme.FromHex("#FFF9EA");
        static readonly Color Dusk=CozyUiTheme.FromHex("#222855");
        static readonly Color Saffron=CozyUiTheme.FromHex("#FFD26A");
        readonly List<RectTransform> _twinkles=new List<RectTransform>();
        Button _view,_again;
        Text _postTitle;
        int _lastCount,_albumPage;
        bool _postPage;

        void MarketPage(string title,bool post=false)
        {
            _opening=-1;
            _postPage=post;
            _twinkles.Clear();
            _flips.Clear();
            _sparkles.Clear();
            _quote=null;
            _lastGold=_lastStock=-1;
            if(_marketShade==null)
            {
                _marketShade=CozyHudWidgets.ModalScrim(_root,"MarketShade",CloseMarket);
                RegisterExternalBlocker(_marketShade);
            }
            if(_marketPage!=null)
            {
                _marketPage.gameObject.SetActive(false);
                if(Application.isPlaying) Destroy(_marketPage.gameObject);else DestroyImmediate(_marketPage.gameObject);
            }
            _marketShade.gameObject.SetActive(true);
            _marketShade.SetAsLastSibling();
            _marketShade.GetComponent<Image>().color=post?CozyUiTheme.FromHex("#080F2A"):CozyUiTheme.ScrimWarm;
            if(post)
            {
                var art=new GameObject("StarPost",typeof(RectTransform),typeof(RawImage)).GetComponent<RawImage>();
                art.transform.SetParent(_marketShade,false);
                _marketPage=art.rectTransform;
                _marketPage.sizeDelta=new Vector2(1080,608);
                art.texture=Resources.Load<Texture2D>("Festival/StarPost");
                _marketPage.localScale=Vector3.one*Mathf.Min(_root.rect.height/608f,_root.rect.width/1080f);
                return;
            }
            _marketPage=CozyHudWidgets.Panel(_marketShade,"MarketPage",Center,Center,Vector2.zero,new Vector2(720,488),
                CozyUiTheme.PanelCream,true,true).rectTransform;
            _marketPage.localScale=Vector3.one*Mathf.Min(1,(_root.rect.height-14)/488f,(_root.rect.width-14)/720f);
            Label(_marketPage,"Title",title,24,12,370,36,21,Ink,TextAnchor.MiddleLeft,true);
            _balance=Label(_marketPage,"Balance","",410,14,195,32,15,Ink,TextAnchor.MiddleRight,true);
            PillButton(_marketPage,"Close","关闭",626,14,70,32,CloseMarket);
        }

        public void OpenWishes(TuanziAIController resident=null)
        {
            _town.EnterGrabMode();
            _station=null;
            _albumPage=0;
            if(resident!=null) Gallery(); else PostOffice();
        }

        void PostOffice()
        {
            MarketPage("",true);
            var economy=_town.Economy;
            for(int i=0;i<20;i++)
            {
                float x=i<7?30+(i*71)%340:480+(i*143)%556;
                float y=i<7?50+(i%2)*147:88+(i*107)%421;
                var star=Label(_marketPage,"Twinkle","★",x,y,20,20,11+i%9,Moonlight,TextAnchor.MiddleCenter);
                _twinkles.Add(star.rectTransform);
            }
            Pill(_marketPage,"Purse",32,25,170,36,new Color(.02f,.04f,.17f,.66f),false);
            _balance=Label(_marketPage,"Balance","",48,25,152,36,17,Pearl,TextAnchor.MiddleLeft,true);
            PillButton(_marketPage,"Close","返回小镇",937,24,114,38,CloseMarket,15,Pearl);
            Label(_marketPage,"Issue","S T A R    M A I L    ·    0 1",62,82,324,28,14,Moonlight,TextAnchor.MiddleLeft,true);
            Label(_marketPage,"Title","星愿邮局",58,109,386,85,68,Moonlight,TextAnchor.MiddleLeft,true);
            Label(_marketPage,"Story","本期来信含 8 款特色建筑、3 座奇观和 18 件装饰。",64,204,390,32,18,Pearl);
            Pill(_marketPage,"Rule",64,254,306,2,new Color(1,.86f,.54f,.48f),false);
            Label(_marketPage,"Guarantee",$"再抽至多  {economy.UntilFour}  次，必得四星或以上",64,268,374,30,17,Pearl,TextAnchor.MiddleLeft,true);
            for(int i=0;i<10;i++)
                Label(_marketPage,"Stamp","★",60+32*i,301,26,30,20,i<10-economy.UntilFour?Saffron:new Color(.49f,.59f,.81f),TextAnchor.MiddleCenter);
            Label(_marketPage,"GoldPity",$"再抽至多  {economy.UntilFive}  次，必得五星",64,343,348,26,16,Moonlight);
            PillButton(_marketPage,"Collection",$"我的收藏   {economy.OwnedCount} / {MarketCatalog.Gifts.Length}     ·     抽取详情",62,395,306,41,Gallery,16,Pearl);
            Label(_marketPage,"Odds",$"下一抽    四星 {economy.NextPurplePercent:0.##}%    五星 {economy.NextGoldPercent:0.##}%",64,450,390,26,15,Pearl);
            Label(_marketPage,"Boost","第 60 抽起五星概率递增，第 80 抽必得",64,474,400,24,13,Moonlight);
            PostButton("Once","寄一封信",1,60,510,Pearl);
            PostButton("Ten","寄十封信",10,297,510,Saffron);
            ApplyCanvasLayer();
            TickMarket();
        }

        void PostButton(string key,string text,int count,int x,int y,Color tint)
        {
            Pill(_marketPage,"Shadow",x,y+5,218,66,new Color(.16f,.08f,.24f,.7f),false);
            var button=PillButton(_marketPage,key,"",x,y,218,66,()=>OpenBox(count),18,tint);
            Label(button.transform,"Text",text,12,5,194,32,23,Dusk,TextAnchor.MiddleCenter,true);
            Label(button.transform,"Price",$"{count*MarketCatalog.Price} 金币   ·   {count} 次",12,35,194,24,14,Dusk,TextAnchor.MiddleCenter);
        }

        void Gallery()
        {
            MarketPage($"星愿邮局   ·   收藏 {_town.Economy.OwnedCount} / {MarketCatalog.Gifts.Length}");
            _marketShade.GetComponent<Image>().color=new Color(.03f,.05f,.19f,.88f);
            var gifts=MarketCatalog.Gifts;
            int pages=(gifts.Length+11)/12;
            PillButton(_marketPage,"Page",$"下一页   {_albumPage+1} / {pages}",546,416,148,42,()=>
            {
                _albumPage=(_albumPage+1)%pages;
                Gallery();
            });
            for(int i=0;i<12 && _albumPage*12+i<gifts.Length;i++)
            {
                var gift=gifts[_albumPage*12+i];
                bool owned=_town.Economy.Owns(gift.Id);
                var tile=GiftTile(gift,owned,20+i%6*114,66+i/6*136,108,130,
                    !owned?(gift.Building?"未解锁图纸":"未解锁"):gift.Building?(gift.Stars==5?"建造奇观":"建造建筑"):"去放置");
                var button=CozyHudWidgets.AttachButton(tile.rectTransform,()=>UseGift(gift),tile.color);
                button.interactable=owned;
            }
            var econ=_town.Economy;
            Label(_marketPage,"Odds","综合出率   四星约 10%    五星约 2.12%   ·   同星级优先新款，重复返 10 金币",22,333,676,24,14,Ink,TextAnchor.MiddleCenter);
            Label(_marketPage,"Curve","五星基础 1.25%   ·   第 60 抽起每抽增加 1 个百分点   ·   第 80 抽必得",22,358,676,24,14,Ink,TextAnchor.MiddleCenter);
            Label(_marketPage,"Pity",$"至多 {econ.UntilFour} 抽得四星及以上   ·   至多 {econ.UntilFive} 抽得五星   ·   单抽与十连共享进度",22,383,676,24,14,BerryInk,TextAnchor.MiddleCenter,true);
            Label(_marketPage,"Tip","奇观需小镇四星",20,416,160,42,13,Subtle);
            PillButton(_marketPage,"Post","前往星愿邮局   ·   寄信抽取",191,413,332,48,PostOffice,16,Honey);
            ApplyCanvasLayer();
            TickMarket();
        }

        Image GiftTile(MarketCatalog.Gift gift,bool owned,float x,float y,float w,float h,string status)
        {
            var tint=CozyUiTheme.FromHex(gift.Stars==5?"#FFE09A":gift.Stars==4?"#E7D6FA":"#CFEAE4");
            var tile=Pill(_marketPage,gift.Id,x,y,w,h,owned?tint:Color.Lerp(tint,Card,.55f),true);
            var art=new GameObject("Art",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
            art.transform.SetParent(tile.transform,false);
            art.sprite=Resources.Load<Sprite>("Festival/"+gift.Id);
            art.preserveAspect=true;
            art.raycastTarget=false;
            art.rectTransform.sizeDelta=Vector2.one*(h-66);
            art.rectTransform.anchoredPosition=new Vector2(0,10);
            art.color=owned?Color.white:new Color(1,1,1,.55f);
            Label(tile.transform,"Stars",new string('★',gift.Stars),0,1,w,20,13,Ink,TextAnchor.MiddleCenter,true);
            Label(tile.transform,"Name",gift.Name,0,h-44,w,22,14,Ink,TextAnchor.MiddleCenter,true);
            Label(tile.transform,"Action",status,0,h-23,w,20,12,BerryInk,TextAnchor.MiddleCenter);
            return tile;
        }

        void UseGift(MarketCatalog.Gift gift)
        {
            if (gift.Building && !_town.Economy.FreeBuildMode && _town.Economy.CurrentStarLevel < Mathf.Min(4,gift.Stars))
            {
                _balance.text="小镇需 "+Mathf.Min(4,gift.Stars)+" 星";
                return;
            }
            CloseMarket();
            if(gift.Building) _town.BeginPlaceBuilding(gift.Id);
            else _town.BeginPlaceDecor(gift.Id);
        }

        void OpenBox(int count)
        {
            if(!_town.Economy.Draw(count,out var results))
            {
                _balance.text="金币不足 · 当前 "+_town.Economy.GetAmount(TownResourceType.Gold);
                return;
            }
            _lastCount=count;
            MarketPage("",true);
            _night=new GameObject("StarrySky",typeof(RectTransform),typeof(WishSky)).GetComponent<WishSky>();
            _night.transform.SetParent(_marketPage,false);
            _night.rectTransform.sizeDelta=new Vector2(680,324);
            _night.rectTransform.localScale=new Vector3(1080f/680,608f/324,1);
            _postTitle=Label(_marketPage,"Title","星愿邮局    ·    来信途中",248,15,584,58,29,Moonlight,TextAnchor.MiddleCenter,true);
            _balance=Label(_marketPage,"Balance","",26,22,210,40,16,Pearl,TextAnchor.MiddleLeft,true);
            PillButton(_marketPage,"Close","返回小镇",936,23,111,37,CloseMarket,15,Pearl);
            _night.raycastTarget=false;
            int best=3;
            for(int i=0;i<count;i++)
            {
                var r=results[i];
                best=Mathf.Max(best,r.Gift.Stars);
                string status=r.Duplicate?"重复  +10 金币":!r.Gift.Building?"首次获得":
                    r.Gift.Stars==5?"奇观图纸 · 小镇四星":r.Gift.Stars==4?"四星建筑图纸":"三星建筑图纸";
                var tile=count==1?GiftTile(r.Gift,true,388,100,304,382,status):
                    GiftTile(r.Gift,true,91+i%5*182,82+i/5*218,170,206,status);
                tile.rectTransform.localRotation=Quaternion.Euler(0,0,count==1?0:(2-i%5)*1.1f);
                var frame=tile.gameObject.AddComponent<Outline>();
                frame.effectColor=r.Gift.Stars==5?Saffron:Pearl;
                frame.effectDistance=new Vector2(1.5f,-1.5f);
                _flips.Add(tile.rectTransform);
                tile.rectTransform.localScale=Vector3.zero;
            }
            Color sky=CozyUiTheme.FromHex(best==5?"#FFA837":best==4?"#A474C4":"#43ACAB");
            _night.Glow=sky;
            for(int i=0;i<24;i++)
                _sparkles.Add(Label(_marketPage,"Spark",i%3==0?"★":"◆",530,294,20,20,12+i%6,sky,TextAnchor.MiddleCenter).rectTransform);
            _skip=PillButton(_marketPage,"Skip","跳过动画",458,535,164,46,FinishReveal);
            _view=PillButton(_marketPage,"View","查看收藏",310,531,208,52,Gallery,17,Pearl);
            _again=PillButton(_marketPage,"Again",$"再寄 {count} 封  ·  {count*MarketCatalog.Price} 金币",534,531,240,52,()=>OpenBox(_lastCount),17,Saffron);
            _view.gameObject.SetActive(false);
            _again.gameObject.SetActive(false);
            _opening=Time.unscaledTime;
            ApplyCanvasLayer();
            TickMarket();
        }

        void FinishReveal()
        {
            _opening=-1;
            _night.Show(4);
            _skip.gameObject.SetActive(false);
            _postTitle.text="星愿邮局    ·    今夜来信";
            _view.gameObject.SetActive(true);
            _again.gameObject.SetActive(true);
            foreach(var spark in _sparkles) spark.gameObject.SetActive(false);
            foreach(var flip in _flips) flip.localScale=Vector3.one;
        }

        void TickMarket()
        {
            if(!MarketOpen) return;
            if(_station!=null && !TownBuildingRegistry.IsAlive(_station)){CloseMarket();return;}
            int gold=_town.Economy.GetAmount(TownResourceType.Gold);
            if(gold!=_lastGold)
            {
                _lastGold=gold;
                _balance.text="金币   "+gold;
            }
            if(_quote!=null)
            {
                int stock=_town.Economy.GetAmount(_goods);
                if(stock==_lastStock) return;
                _lastStock=stock;
                _quote.text=$"{ResourceAmount.GetDisplayName(_goods)}   库存 {stock}     × {_quantity}    →    {TownEconomyManager.Quote(_station,_goods,_quantity)} 金币";
            }
            if(_postPage)
                _marketPage.localScale=Vector3.one*Mathf.Min(_root.rect.height/608f,_root.rect.width/1080f);
            for(int i=0;i<_twinkles.Count;i++)
            {
                float pulse=.62f+.48f*Mathf.Sin(Time.unscaledTime*2.4f+1.7f*i);
                _twinkles[i].localScale=Vector3.one*pulse;
            }
            if(_opening<0) return;
            float t=Time.unscaledTime-_opening;
            AnimateReveal(t);
        }

        public void AnimateReveal(float t)
        {
            if(_opening<0) return;
            _night.Show(t);
            for(int i=0;i<_sparkles.Count;i++)
            {
                float a=i*2.4f;
                float p=Mathf.Clamp01((t-1.45f-i%5*.036f)/.94f);
                var star=_sparkles[i];
                star.anchoredPosition=new Vector2(490*Mathf.Cos(a)*p,-304+220*Mathf.Sin(a)*p);
                star.localScale=Vector3.one*Mathf.Sin(Mathf.PI*p);
            }
            for(int i=0;i<_flips.Count;i++)
            {
                float k=Mathf.Clamp01((t-1.65f-i*.125f)/.45f);
                _flips[i].localScale=new Vector3(Mathf.Sin(1.57f*k),Mathf.SmoothStep(0,1,k)+.12f*Mathf.Sin(Mathf.PI*k),1);
            }
            if(t>2.25f+_flips.Count*.125f) FinishReveal();
        }

        public void OpenExchange(ITownBuilding station)
        {
            _station=station;
            MarketPage($"松果回收站   ·   Lv{station.Level}");
            int n=0;
            for(int i=0;i<ResourceInventory.ResourceCount;i++)
            {
                var item=(TownResourceType)i;
                int price=TownEconomyManager.RecyclePrice(item);
                if(price==0) continue;
                PillButton(_marketPage,item.ToString(),ResourceAmount.GetDisplayName(item)+"  ·  "+price+" 金",22+n%4*170,66+n/4*44,160,38,
                    ()=>{_goods=item;OpenExchange(station);},14,item==_goods?Honey:Card);
                n++;
            }
            _quote=Label(_marketPage,"Quote","",20,294,680,34,18,Ink,TextAnchor.MiddleCenter,true);
            var hint=Label(_marketPage,"Note",$"每升一级回收价提高 10%   ·   当前加成 {(station.Level-1)*10}%   ·   总价取整",20,333,680,28,14,Subtle,TextAnchor.MiddleCenter);
            int x=22;
            foreach(int number in new[]{1,10,50,100})
            {
                PillButton(_marketPage,"Amount","× "+number,x,396,87,44,()=>{_quantity=number;OpenExchange(station);},14,_quantity==number?Honey:Card);
                x+=92;
            }
            PillButton(_marketPage,"Sell","确认回收",400,396,133,44,()=>
            {
                hint.text=_town.Economy.Recycle(_station,_goods,_quantity)?
                    $"已回收 {_quantity} 份，获得 {TownEconomyManager.Quote(_station,_goods,_quantity)} 金币":"库存不足或金币已满，未扣除物品";
            },15,Honey);
            PillButton(_marketPage,"Wish","星愿邮局",546,396,146,44,()=>OpenWishes());
            ApplyCanvasLayer();
            TickMarket();
        }

        void ChangeLine()
        {
            if(_inspected==null) return;
            if(_inspected.BuildingId==MarketCatalog.Station){OpenExchange(_inspected);return;}
            var state=_town.Economy.GetProductionState(_inspected);
            if(state==null) return;
            state.Line=(state.Line+1)%3;
            state.CycleProgress=0;
        }
    }
}
