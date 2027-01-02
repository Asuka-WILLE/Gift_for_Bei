using System.Collections.Generic;
using TuanTuanTown.Core;
using TuanTuanTown.EconomyProd;
using TuanTuanTown.UIAudioPolish;
using UnityEngine;
using UnityEngine.UI;

namespace TuanTuanTown.Sandbox.S7
{
    public sealed partial class TownS7Hud
    {
        private sealed class StaffGroup
        {
            public readonly List<OverviewBuildingRow> Members = new List<OverviewBuildingRow>();
            public readonly OverviewBuildingRow Total = new OverviewBuildingRow();
            public int Count, Ready, Population, Storage, Star;
            public ITownBuilding AddTarget, RemoveTarget;
            private int fewest = int.MaxValue, most;

            public void Include(OverviewBuildingRow b, BuildingEconomyRule rule)
            {
                Count++;
                Members.Add(b);
                if (Total.Building == null || (!Total.Building.IsConstructed && b.Building.IsConstructed))
                {
                    Total.Building = b.Building;
                    Total.DisplayName = b.DisplayName;
                    Total.Level = b.Level;
                }
                int n = b.AssignedWorkerCount;
                Total.AssignedWorkerCount += n;
                if (n > most)
                {
                    RemoveTarget = b.Building;
                    most = n;
                }
                if (!b.Building.IsConstructed) return;
                Ready++;
                Total.MaxWorkers += b.MaxWorkers;
                Total.ActiveWorkerCount += b.ActiveWorkerCount;
                Population += rule?.GetPopulationBonus(b.Level) ?? 0;
                Storage += rule?.GetWarehouseBonus(b.Level) ?? 0;
                if (b.StatusText?.Contains("缺") == true) Total.StatusText = b.StatusText;
                if (n < b.MaxWorkers && n < fewest)
                {
                    AddTarget = b.Building;
                    fewest = n;
                }
            }

            public string Title => Count == 1 ? $"{Star}★ {Total.DisplayName} Lv{Total.Level}" :
                $"{Star}★ {Total.DisplayName} ×{Count}";
        }

        private readonly Dictionary<string,StaffGroup> _staffGroups = new Dictionary<string,StaffGroup>();
        private readonly Button[] _staffStars = new Button[6];
        private int _staffMask;
        private readonly HashSet<string> _expandedStaff = new HashSet<string>();
        private string _lastStaffClick;
        private float _lastStaffTime;

        private bool ToggleGroupOnDoubleClick(RosterRow row)
        {
            if (row.Individual || !TownBuildingRegistry.IsAlive(row.Building)) return false;
            string id = row.Building.BuildingId;
            if (!_staffGroups.TryGetValue(id,out var group) || group.Count < 2) return false;
            float now = Time.unscaledTime;
            if (_lastStaffClick == id && now - _lastStaffTime <= .42f)
            {
                _lastStaffClick = null;
                if (!_expandedStaff.Remove(id)) _expandedStaff.Add(id);
                RefreshOverview();
            }
            else
            {
                _lastStaffClick = id;
                _lastStaffTime = now;
            }
            return true;
        }

        private void ExpandGroups(List<OverviewBuildingRow> rows)
        {
            for(int i=rows.Count-1;i>=0;i--)
            {
                string id=rows[i].Building.BuildingId;
                var members=_staffGroups[id].Members;
                if (members.Count<2 || !_expandedStaff.Contains(id)) continue;
                members.Sort((a,b)=>a.Building.InstanceId.CompareTo(b.Building.InstanceId));
                rows.InsertRange(i+1,members);
            }
        }

        private string BindGroupTitle(RosterRow row,OverviewBuildingRow b,StaffGroup group)
        {
            row.Individual = b != group.Total;
            if(row.Individual) return $"    └ {b.DisplayName} #{group.Members.IndexOf(b)+1}  Lv{b.Level}";
            if(group.Count==1) return group.Title;
            return (_expandedStaff.Contains(b.Building.BuildingId) ? "− " : "+ ") + group.Title;
        }
        private Text _filterHint;

        private void BuildStaffFilters(RectTransform root)
        {
            for (int i=0; i<_staffStars.Length; i++)
            {
                int star=i;
                string caption=i==0 ? "全部" : i+"★";
                _staffStars[i]=PillButton(root,"排班星级"+i,caption,
                    (_journal?20:12)+i*54,_journal?110:115,49,26,()=>ToggleStaffStar(star),13);
            }
            _filterHint=Label(root,"筛选提示","可多选",348,_journal?110:115,70,26,12,Subtle,TextAnchor.MiddleCenter);
        }

        private void ToggleStaffStar(int star)
        {
            _staffMask=star==0 ? 0 : _staffMask^(1<<star);
            RefreshOverview();
            ResetStaffScroll();
        }

        private void ResetStaffScroll()
        {
            _overviewScroll.ResetScrollImmediate();
            _overviewScroll.verticalNormalizedPosition=1f;
        }

        private void GroupStaff(TownEconomyManager economy, out int assigned, out int capacity)
        {
            assigned=capacity=0;
            bool show=_overviewTab!=OverviewTab.Workers;
            _filterHint.gameObject.SetActive(show);
            _staffGroups.Clear();
            foreach (var b in _buildings)
            {
                string id=b.Building.BuildingId;
                var rule=economy.Config?.FindRule(id);
                int star=FestivalCatalog.IsWonder(id)?5:Mathf.Clamp(rule?.unlockStar ?? 1,1,4);
                if (show && _staffMask!=0 && (_staffMask & (1<<star))==0) continue;
                if (!_staffGroups.TryGetValue(id,out var group))
                {
                    group=new StaffGroup { Star=star };
                    _staffGroups.Add(id,group);
                    if (b.MaxWorkers>0 && (rule==null || rule.hasRecipe || rule.isRetailStore))
                        _workplaceRows.Add(group.Total);
                    else _facilityRows.Add(group.Total);
                }
                group.Include(b,rule);
            }
            foreach (var b in _workplaceRows)
            {
                assigned+=b.AssignedWorkerCount;
                capacity+=b.MaxWorkers;
            }
            for(int i=0;i<_staffStars.Length;i++)
            {
                _staffStars[i].gameObject.SetActive(show);
                bool selected=i==0 ? _staffMask==0 : (_staffMask & (1<<i))!=0;
                CozyHudWidgets.SetButtonTint(_staffStars[i],selected ? Honey : Card);
            }
        }

        private void AdjustStaff(RosterRow row,bool add)
        {
            var representative = row.Building;
            if (row.Individual && TownBuildingRegistry.IsAlive(representative))
            {
                if (add && representative.IsConstructed) _town.Assign(representative);
                else if (!add) _town.Unassign(representative);
                return;
            }
            if (!TownBuildingRegistry.IsAlive(representative)) return;
            string id=representative.BuildingId;
            // Refresh on click so rapid clicks and newly completed buildings use current staffing.
            RefreshOverview();
            if (!_staffGroups.TryGetValue(id,out var group)) return;
            if (add && group.AddTarget!=null) _town.Assign(group.AddTarget);
            if (!add && group.RemoveTarget!=null) _town.Unassign(group.RemoveTarget);
        }
    }
}
