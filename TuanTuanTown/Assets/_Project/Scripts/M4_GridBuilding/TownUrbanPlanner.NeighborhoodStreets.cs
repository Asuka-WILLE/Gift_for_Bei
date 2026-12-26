using System;
using System.Collections.Generic;
using UnityEngine;

namespace TuanTuanTown.GridBuilding
{
    public static partial class TownUrbanPlanner
    {
        private sealed partial class NeighborhoodSites
        {
            private const int ExtensionLength = 3;
            private const int LampInterval = 4;

            private bool EndDirection(Vector2Int cell, HashSet<Vector2Int> streets, out Vector2Int outward)
            {
                outward = default;
                foreach (var step in Facing)
                {
                    if (!streets.Contains(cell + step) && !roads.Contains(cell + step)) continue;
                    if (outward != default) return false;
                    outward = -step;
                }
                return outward != default;
            }

            // A lane may join another road. Otherwise leave room for a straight extension.
            private bool CanContinue(Vector2Int cell, Vector2Int step, HashSet<Vector2Int> occupied,
                HashSet<Vector2Int> streets, HashSet<Vector2Int> lamps)
            {
                for (int i = 1; i <= ExtensionLength; i++)
                {
                    var p = cell + step * i;
                    if (roads.Contains(p) || streets.Contains(p)) return true;
                    if (occupied.Contains(p) || lamps.Contains(p) || !Vacant(new RectInt(p, Vector2Int.one))) return false;
                }
                foreach (var lamp in lamps)
                {
                    var delta = lamp - cell;
                    int ahead = delta.x * step.x + delta.y * step.y;
                    if (ahead <= ExtensionLength || delta != step * ahead) continue;
                    if (OpenSightline(cell, step, ahead, streets)) return false;
                }
                return true;
            }

            private bool OpenSightline(Vector2Int cell, Vector2Int step, int length, HashSet<Vector2Int> streets)
            {
                for (int i = 1; i < length; i++)
                {
                    var p = cell + step * i;
                    if (roads.Contains(p) || streets.Contains(p) || !Vacant(new RectInt(p, Vector2Int.one))) return false;
                }
                return true;
            }

            private void ProtectEnd(NeighborhoodPlan town, Vector2Int cell, Vector2Int step, HashSet<Vector2Int> streets)
            {
                if (!EndDirection(cell, streets, out _)) return;
                for (int i = 1; i <= ExtensionLength; i++)
                {
                    var p = cell + step * i;
                    if (roads.Contains(p) || streets.Contains(p) || !Vacant(new RectInt(p, Vector2Int.one))) break;
                    town.Extensions.Add(p);
                }
            }

            private bool PlanStreets(NeighborhoodPlan town, NeighborhoodSettings settings,
                HashSet<Vector2Int> occupied, HashSet<Vector2Int> streets, HashSet<Vector2Int> lampCells,
                System.Random random, bool shuffle)
            {
                int exits = 0;
                foreach (var tip in town.Roads)
                {
                    if (!EndDirection(tip, streets, out var outward)) continue;
                    if (!CanContinue(tip, outward, occupied, streets, lampCells)) return false;
                    exits++;
                }

                // Add short open lanes to closed loops. Vary their sides and length on reroll.
                int desired = shuffle ? random.Next(2, 5) : 2;
                int firstSide = random.Next(4);
                for (int i = 0; i < 4 && exits < desired; i++)
                {
                    var step = Facing[(firstSide + (i % 2) * 2 + i / 2) % 4];
                    var side = new Vector2Int(step.y, -step.x);
                    int length = shuffle ? random.Next(1, 4) : 2;
                    Vector2Int best = default;
                    int score = int.MinValue;
                    foreach (var root in town.Roads)
                    {
                        if ((root - town.Center).sqrMagnitude > 49 || !streets.Contains(root + side) ||
                            !streets.Contains(root - side)) continue;
                        bool free = true;
                        for (int k = 1; k <= length + ExtensionLength; k++)
                        {
                            var p = root + step * k;
                            if (occupied.Contains(p) || !Vacant(new RectInt(p, Vector2Int.one)) ||
                                streets.Contains(p + side) || streets.Contains(p - side) ||
                                roads.Contains(p + side) || roads.Contains(p - side)) { free = false; break; }
                        }
                        if (!free) continue;
                        int rank = -(root - town.Center).sqrMagnitude + (shuffle ? random.Next(14) : 0);
                        if (rank > score) { score = rank; best = root; }
                    }
                    if (score == int.MinValue) continue;
                    for (int k = 1; k <= length; k++)
                    {
                        var p = best + step * k;
                        town.Roads.Add(p);
                        streets.Add(p);
                        occupied.Add(p);
                    }
                    exits++;
                }

                foreach (var tip in town.Roads)
                    if (EndDirection(tip, streets, out var step)) ProtectEnd(town, tip, step, streets);
                foreach (var tip in roads)
                    if (EndDirection(tip, streets, out var step)) ProtectEnd(town, tip, step, streets);
                if (settings.Lamps > 0) ReserveLights(town, settings, streets, lampCells);
                return true;
            }

            // The two lamps mirror one another around the centerline, including their half-cell offset.
            private static Vector2Int LampSub(Vector2Int center, Vector2Int side)
            {
                var sub = center * SubCells + Vector2Int.one;
                return sub + side * 2 + Vector2Int.Min(side, Vector2Int.zero);
            }

            private void ReserveLights(NeighborhoodPlan town, NeighborhoodSettings settings,
                HashSet<Vector2Int> streets, HashSet<Vector2Int> lampCells)
            {
                int wanted = settings.Lamps == 3 ? 4 : settings.Lamps;
                var id = settings.Layout == StreetLayout.Boulevard ? "E_Lamp_IronVintage" : "E_Lamp_WoodLantern";
                var def = grid.Catalog.FindDecoration(id);
                if (!def || def.subFootprint != Vector2Int.one) return;
                var existing = new DecorationPlan(grid, bounds);
                var sightlines = new HashSet<Vector2Int>();
                void ExcludeExtension(Vector2Int tip)
                {
                    if (!EndDirection(tip, streets, out var step)) return;
                    for (var p = tip + step; !roads.Contains(p) && !streets.Contains(p) &&
                        Vacant(new RectInt(p, Vector2Int.one)); p += step) sightlines.Add(p);
                }
                foreach (var tip in streets) ExcludeExtension(tip);
                foreach (var tip in roads) ExcludeExtension(tip);
                bool Valid(Vector2Int p, Vector2Int side)
                {
                    var cell = p + side;
                    if (streets.Contains(cell) || sightlines.Contains(cell) ||
                        !Vacant(new RectInt(cell, Vector2Int.one))) return false;
                    var sub = LampSub(p, side);
                    return existing.CanPlace(def, sub, Vector2Int.one, false) &&
                        !existing.HasNearby(SubCenter(sub, Vector2Int.one), 3 * SubCells, d => IsLamp(d.Definition));
                }

                // Run IDs restart at a bend, a junction or the end of the constructed road.
                var candidates = new List<(Vector2Int center, Vector2Int side, Vector2Int run)>();
                foreach (var p in town.Roads)
                {
                    if ((p - town.Center).sqrMagnitude > 169) continue;
                    for (int axis = 0; axis < 2; axis++)
                    {
                        var along = axis == 0 ? Vector2Int.right : Vector2Int.up;
                        var side = new Vector2Int(along.y, along.x);
                        if (!streets.Contains(p - along) || !streets.Contains(p + along) ||
                            !Valid(p, side) || !Valid(p, -side)) continue;
                        var first = p;
                        while (streets.Contains(first - along) && !streets.Contains(first - along + side) &&
                            !streets.Contains(first - along - side)) first -= along;
                        candidates.Add((p, side, first));
                    }
                }
                // Search up to four pairs together. A greedy choice near a junction can
                // otherwise rule out both perpendicular arms of a well-spaced cross.
                var best = new List<int>();
                int bestScore = int.MinValue;
                var row = new List<int>();
                void Choose(int start, int score)
                {
                    if (row.Count > best.Count || row.Count == best.Count && score > bestScore)
                    {
                        best.Clear();
                        best.AddRange(row);
                        bestScore = score;
                    }
                    if (row.Count == wanted) return;
                    for (int j = start; j < candidates.Count && row.Count + candidates.Count - j >= best.Count; j++)
                    {
                        var b = candidates[j];
                        int rank = -(b.center - town.Center).sqrMagnitude;
                        bool fits = true;
                        bool onRun = false;
                        for (int k = row.Count - 1; k >= 0; k--)
                        {
                            var a = candidates[row[k]];
                            var diff = b.center - a.center;
                            if ((diff + a.side + b.side).sqrMagnitude < 8 || (diff - a.side - b.side).sqrMagnitude < 8 ||
                                (diff + a.side - b.side).sqrMagnitude < 8 || (diff - a.side + b.side).sqrMagnitude < 8)
                            { fits = false; break; }
                            if (onRun || a.run != b.run || a.side != b.side) continue;
                            // Candidates are sorted along each run. Its nearest selected
                            // predecessor must be exactly one interval away.
                            int gap = Math.Abs(diff.x) + Math.Abs(diff.y);
                            if (gap != LampInterval) { fits = false; break; }
                            onRun = true;
                            rank += 200;
                        }
                        if (!fits) continue;
                        row.Add(j);
                        Choose(j + 1, score + rank);
                        row.RemoveAt(row.Count - 1);
                    }
                }
                candidates.Sort((a, b) => CompareCells(a.center, b.center));
                Choose(0, 0);
                foreach (int index in best)
                {
                    var pair = candidates[index];
                    lampCells.Add(pair.center + pair.side);
                    lampCells.Add(pair.center - pair.side);
                    town.LightPairs.Add((pair.center, pair.side));
                    town.Garden.Add((def, LampSub(pair.center, pair.side)));
                    town.Garden.Add((def, LampSub(pair.center, -pair.side)));
                }
            }
        }
    }
}
