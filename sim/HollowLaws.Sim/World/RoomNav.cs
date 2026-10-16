using System;
using System.Collections.Generic;
using HollowLaws.Sim.Core;
using HollowLaws.Sim.Data;

namespace HollowLaws.Sim.World
{
    /// <summary>
    /// Walking around furniture inside a room (owner 2026-10-14: teammates walked through beds, tubs and chairs). The
    /// room graph still picks the doorways; inside a room, walkers ask <see cref="Steer"/> where to head next. Each room
    /// has a 0.25 m grid with furniture (data/obstacles/, grown by the walker's radius) marked blocked; for a goal it
    /// builds one distance field (cached: goals are doorways, room centres, hiding places), and the walker heads for the
    /// farthest cell down that field it can see in a straight line. Deterministic: integer costs, fixed scan order.
    /// </summary>
    public sealed class RoomNav
    {
        public const float Cell = 0.25f;
        public const float Radius = 0.3f;

        private readonly Room _room;
        private readonly List<(float x0, float y0, float x1, float y1)> _boxes = new List<(float, float, float, float)>();
        private readonly int _w, _h;
        private bool[]? _blocked;
        private readonly Dictionary<int, int[]> _fields = new Dictionary<int, int[]>();
        // the grid answer for (start cell, goal cell): walkers stay in a cell for several ticks, so most calls are repeats
        private readonly Dictionary<long, int> _aims = new Dictionary<long, int>();

        public RoomNav(Room room)
        {
            _room = room;
            _w = Math.Max(1, (int)Math.Ceiling(room.W / Cell));
            _h = Math.Max(1, (int)Math.Ceiling(room.D / Cell));
        }

        public bool HasObstacles => _boxes.Count > 0;

        /// <summary>True when the point is inside furniture (grown by the walker's radius).</summary>
        public bool Blocked(Vec2 p)
        {
            foreach (var r in _boxes) if (p.X > r.x0 && p.X < r.x1 && p.Y > r.y0 && p.Y < r.y1) return true;
            return false;
        }

        /// <summary>The centre of the nearest free cell to a blocked point (the point itself when nothing is free).</summary>
        public Vec2 NearestFreePoint(Vec2 p)
        {
            EnsureGrid();
            int c = NearestFree(CellOf(p));
            return c < 0 ? p : Centre(c);
        }

        public void Add(float x0, float y0, float x1, float y1)
        {
            _boxes.Add((x0 - Radius, y0 - Radius, x1 + Radius, y1 + Radius));
            _blocked = null;
            _fields.Clear();
            _aims.Clear();
        }

        /// <summary>Where to head next to reach <paramref name="goal"/> (in this room) from <paramref name="from"/>.</summary>
        public Vec2 Steer(Vec2 from, Vec2 goal)
        {
            if (_boxes.Count == 0 || Clear(from, goal)) return goal;
            if (Vec2.Distance(from, goal) < 0.6f) return goal;        // the last step into a hiding place or onto a doorway
            EnsureGrid();
            int g = NearestFree(CellOf(goal));
            int s = NearestFree(CellOf(from));
            if (g < 0 || s < 0) return goal;
            if (!_fields.TryGetValue(g, out var field))
            {
                if (_fields.Count > 96) _fields.Clear();             // bounded memory; goals repeat, so this rarely trips
                field = _fields[g] = Field(g);
            }
            if (field[s] == int.MaxValue) return goal;                 // walled off: let the room graph's straight line stand
            long key = (long)s * 1000003L + g;
            if (_aims.TryGetValue(key, out var cached)) return cached < 0 ? goal : Centre(cached);
            if (_aims.Count > 4096) _aims.Clear();
            // follow the field down, then aim at the farthest cell on that track still in a straight line of sight.
            // Seen from the start cell's centre, not the walker's exact spot: the cached answer must depend only on its
            // key, or the match's future would depend on cache history and a restored snapshot would run differently.
            var at = Centre(s);
            int cur = s, aim = s;
            for (int k = 0; k < 40 && field[cur] > 0; k++)
            {
                int next = Down(field, cur);
                if (next < 0) break;
                cur = next;
                if (Clear(at, Centre(cur))) aim = cur; else if (k > 6) break;
            }
            if (field[cur] == 0 && Clear(at, goal)) { _aims[key] = -1; return goal; }
            int pick = aim == s ? (Down(field, s) < 0 ? -1 : Down(field, s)) : aim;
            // already on the nearest free cell to a goal that sits inside furniture: just go to it (never "stay here")
            if (pick < 0) { _aims[key] = -1; return goal; }
            _aims[key] = pick;
            return Centre(pick);
        }

        private bool Clear(Vec2 a, Vec2 b)
        {
            foreach (var r in _boxes)
                if (SegmentHitsBox(a.X, a.Y, b.X, b.Y, r)) return false;
            return true;
        }

        private static bool SegmentHitsBox(float ax, float ay, float bx, float by, (float x0, float y0, float x1, float y1) r)
        {
            // Liang-Barsky clip of the segment against the box (no allocations: runs every tick)
            float t0 = 0f, t1 = 1f, dx = bx - ax, dy = by - ay;
            return Clip(-dx, ax - r.x0, ref t0, ref t1) && Clip(dx, r.x1 - ax, ref t0, ref t1)
                && Clip(-dy, ay - r.y0, ref t0, ref t1) && Clip(dy, r.y1 - ay, ref t0, ref t1);
        }

        private static bool Clip(float p, float q, ref float t0, ref float t1)
        {
            if (Math.Abs(p) < 1e-7f) return q >= 0;
            float t = q / p;
            if (p < 0) { if (t > t1) return false; if (t > t0) t0 = t; }
            else { if (t < t0) return false; if (t < t1) t1 = t; }
            return true;
        }

        private void EnsureGrid()
        {
            if (_blocked != null) return;
            _blocked = new bool[_w * _h];
            for (int j = 0; j < _h; j++)
                for (int i = 0; i < _w; i++)
                {
                    var c = Centre(j * _w + i);
                    foreach (var r in _boxes)
                        if (c.X > r.x0 && c.X < r.x1 && c.Y > r.y0 && c.Y < r.y1) { _blocked[j * _w + i] = true; break; }
                }
        }

        private int CellOf(Vec2 p)
        {
            int i = Math.Max(0, Math.Min(_w - 1, (int)((p.X - _room.X) / Cell)));
            int j = Math.Max(0, Math.Min(_h - 1, (int)((p.Y - _room.Y) / Cell)));
            return j * _w + i;
        }

        private Vec2 Centre(int c) => new Vec2(_room.X + (c % _w + 0.5f) * Cell, _room.Y + (c / _w + 0.5f) * Cell, _room.Floor);

        private int NearestFree(int c)
        {
            if (!_blocked![c]) return c;
            var seen = new HashSet<int> { c };
            var q = new Queue<int>();
            q.Enqueue(c);
            while (q.Count > 0)
            {
                int u = q.Dequeue();
                if (!_blocked[u]) return u;
                foreach (int v in Neighbours(u))
                    if (seen.Add(v)) q.Enqueue(v);
            }
            return -1;
        }

        private IEnumerable<int> Neighbours(int u)
        {
            int i = u % _w, j = u / _w;
            if (i > 0) yield return u - 1;
            if (i < _w - 1) yield return u + 1;
            if (j > 0) yield return u - _w;
            if (j < _h - 1) yield return u + _w;
        }

        /// <summary>Distance field to cell g (10 per straight step, 14 per diagonal; diagonals never cut a blocked corner).</summary>
        private int[] Field(int g)
        {
            var d = new int[_w * _h];
            for (int k = 0; k < d.Length; k++) d[k] = int.MaxValue;
            d[g] = 0;
            var open = new SortedSet<(int dist, int cell)> { (0, g) };
            while (open.Count > 0)
            {
                var (du, u) = open.Min;
                open.Remove(open.Min);
                if (du > d[u]) continue;
                int i = u % _w, j = u / _w;
                for (int dj = -1; dj <= 1; dj++)
                    for (int di = -1; di <= 1; di++)
                    {
                        if (di == 0 && dj == 0) continue;
                        int ni = i + di, nj = j + dj;
                        if (ni < 0 || nj < 0 || ni >= _w || nj >= _h) continue;
                        int v = nj * _w + ni;
                        if (_blocked![v]) continue;
                        if (di != 0 && dj != 0 && (_blocked[j * _w + ni] || _blocked[nj * _w + i])) continue;
                        int nd = du + (di != 0 && dj != 0 ? 14 : 10);
                        if (nd < d[v]) { if (d[v] != int.MaxValue) open.Remove((d[v], v)); d[v] = nd; open.Add((nd, v)); }
                    }
            }
            return d;
        }

        private int Down(int[] field, int u)
        {
            int best = -1, bestD = field[u];
            int i = u % _w, j = u / _w;
            for (int dj = -1; dj <= 1; dj++)
                for (int di = -1; di <= 1; di++)
                {
                    int ni = i + di, nj = j + dj;
                    if ((di == 0 && dj == 0) || ni < 0 || nj < 0 || ni >= _w || nj >= _h) continue;
                    int v = nj * _w + ni;
                    if (field[v] < bestD) { bestD = field[v]; best = v; }
                }
            return best;
        }
    }
}
