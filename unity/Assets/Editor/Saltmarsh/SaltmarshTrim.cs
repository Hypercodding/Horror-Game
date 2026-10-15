using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HollowLaws.Sim.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace HollowLaws.EditorTools.Saltmarsh
{
    /// <summary>
    /// The golden wall trim (research/27 Day 44) on every wall of every room: the glazed sanitary cove skirting and the
    /// dado cap rail where the tiles stop, swept from the profiles blender/scripts/kit/golden/trim.py writes
    /// (blender/kit/trim_profiles.json, the same profiles as the SM_Trim* kit modules) so runs of any length close with
    /// no gaps: mitred into inside corners, wrapped round the jambs of open doorways and the rotunda's piers, stopped
    /// behind the door frames' plinth blocks and architraves, cut where a window or the stairwell opens the wall.
    /// Steel corner guards (SM_TrimCornerGuard) go on every outside corner. One object per wall side with three LODs
    /// (fewer profile points) on the trim sheet (M_WallTrim). Meshes are saved under the Saltmarsh Generated folder.
    /// </summary>
    public static class SaltmarshTrim
    {
        [Serializable] private sealed class Profile { public float[] d = { }; public float[] h = { }; public float v0, v1; public int[] lod1 = { }, lod2 = { }; public float[] cap_fan = { 0f, 0f }; }
        [Serializable] private sealed class GuardSpec { public float z0 = 0.16f, z1 = 1.44f, flange = 0.04f; }
        [Serializable] private sealed class Profiles { public float u_len = 1.2f; public float[] cap_rect = { 0f, 0.76f, 1f, 0.98f }; public Profile skirting = new Profile(), caprail = new Profile(); public GuardSpec guard = new GuardSpec(); }

        public static readonly string ProfilePath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "blender", "kit", "trim_profiles.json"));
        // half-widths from a door's centre that its frame covers: the skirting stops inside the plinth block, the cap
        // rail under the architrave (SM_DoorFrame: architraves to 0.6 m, plinths to 0.606 m)
        public const float DoorSkirtingStop = 0.603f, DoorCapStop = 0.597f;
        private const float WindowReturn = 0.09f;

        private enum End { Inside, Outside, Flat }

        private sealed class MeshBuild
        {
            public readonly List<Vector3> V = new List<Vector3>();
            public readonly List<Vector3> N = new List<Vector3>();
            public readonly List<Vector2> UV = new List<Vector2>();
            public readonly List<int> T = new List<int>();

            public void Tri(int a, int b, int c, Vector3 normal)
            {
                bool asGiven = Vector3.Dot(Vector3.Cross(V[b] - V[a], V[c] - V[a]), normal) > 0f;
                if (asGiven) T.AddRange(new[] { a, b, c }); else T.AddRange(new[] { a, c, b });
            }

            public int Add(Vector3 p, Vector3 n, Vector2 uv) { V.Add(p); N.Add(n); UV.Add(uv); return V.Count - 1; }
        }

        /// <summary>A wall face: points are O + T * along + Nw * d + up * h (Nw points out of the wall into the room).</summary>
        private struct Face { public Vector3 O, T, Nw; }

        private static Profiles _p;

        public static void Build(WorldMap map, SaltmarshGeometry.Result shell, Transform root, List<GameObject> statics)
        {
            if (!File.Exists(ProfilePath)) { Debug.LogWarning("[SaltmarshTrim] no " + ProfilePath + " (run blender/scripts/kit/golden/trim.py): no trim"); return; }
            _p = JsonUtility.FromJson<Profiles>(File.ReadAllText(ProfilePath));
            var material = AssetDatabase.LoadAssetAtPath<Material>($"{KitMaterials.MaterialFolder}/M_WallTrim.mat");
            var guardModel = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Environment/SM_TrimCornerGuard.fbx");
            var jambs = new HashSet<string>();
            var guards = new List<(Vector3 corner, Vector3 block)>();
            int pieces = 0;
            foreach (var room in map.Rooms)
            {
                float b = room.Floor * SaltmarshGeometry.FloorH;
                float x0 = room.X + SaltmarshGeometry.Thick / 2f, x1 = room.X + room.W - SaltmarshGeometry.Thick / 2f;
                float y0 = room.Y + SaltmarshGeometry.Thick / 2f, y1 = room.Y + room.D - SaltmarshGeometry.Thick / 2f;
                var holes = SaltmarshGeometry.Holes(room, false).ToList();
                // the four sides: wall line (sim), horizontal?, the face, the along range
                var sides = new[]
                {
                    ("S", room.Y, true, new Face { O = new Vector3(0, b, y0), T = Vector3.right, Nw = Vector3.forward }, x0, x1, y0),
                    ("N", room.Y + room.D, true, new Face { O = new Vector3(0, b, y1), T = Vector3.right, Nw = Vector3.back }, x0, x1, y1),
                    ("W", room.X, false, new Face { O = new Vector3(x0, b, 0), T = Vector3.forward, Nw = Vector3.right }, y0, y1, x0),
                    ("E", room.X + room.W, false, new Face { O = new Vector3(x1, b, 0), T = Vector3.forward, Nw = Vector3.left }, y0, y1, x1),
                };
                foreach (var (tag, line, horiz, face, a, e, across) in sides)
                {
                    var lods = new[] { new MeshBuild(), new MeshBuild(), new MeshBuild() };
                    var gaps = shell.Gaps.Where(g => g.floor == room.Floor && g.horiz == horiz && Mathf.Abs(g.c - line) < 0.01f).Select(g => g.gap).ToList();
                    foreach (var (prof, isSkirting) in new[] { (_p.skirting, true), (_p.caprail, false) })
                    {
                        float lo = prof.h.Min(), hi = prof.h.Max();
                        // the run's pieces: the wall face minus every gap reaching into the trim's height
                        var cuts = new List<(float a, float b, End ea, End eb, SaltmarshGeometry.Gap g)>();
                        foreach (var g in gaps)
                        {
                            if (g.Bottom - b >= hi || g.Top - b <= lo) continue;
                            if (g.Kind == "door")
                            {
                                float mid = (g.A + g.B) / 2f, half = isSkirting ? DoorSkirtingStop : DoorCapStop;
                                cuts.Add((mid - half, mid + half, End.Flat, End.Flat, g));
                            }
                            else if (g.Kind == "opening" || g.Kind == "stairs" || g.Kind == "window") cuts.Add((g.A, g.B, End.Outside, End.Outside, g));
                            else cuts.Add((g.A, g.B, End.Flat, End.Flat, g));
                        }
                        if (isSkirting)
                            foreach (var h in holes)
                            {
                                float ha = horiz ? h.xMin : h.yMin, hb = horiz ? h.xMax : h.yMax, ca = horiz ? h.yMin : h.xMin, cb = horiz ? h.yMax : h.xMax;
                                if (across > ca - 0.06f && across < cb + 0.06f) cuts.Add((ha, hb, End.Flat, End.Flat, null));
                            }
                        cuts = cuts.OrderBy(c => c.a).ToList();
                        float s = a; End es = End.Inside;
                        foreach (var c in cuts.Append((e, e, End.Inside, End.Inside, null)))
                        {
                            float pe = Mathf.Min(c.a, e);
                            if (pe - s > 0.02f)
                            {
                                for (int l = 0; l < 3; l++) Sweep(lods[l], prof, l, face, s, pe, es, c.ea);
                                pieces++;
                            }
                            // the jamb this cut opens: wrap the trim round it (both faces of the wall), a guard on the corner
                            if (c.g != null && (c.ea == End.Outside))
                            {
                                foreach (var (at, into) in new[] { (c.a, 1f), (c.b, -1f) })
                                {
                                    if (at < a - 0.01f || at > e + 0.01f) continue;
                                    string key = $"{room.Floor}|{horiz}|{line:0.00}|{at:0.00}|{isSkirting}";
                                    bool window = c.g.Kind == "window";
                                    if (!window && !jambs.Add(key)) continue;
                                    var jface = new Face { O = face.T * at + Vector3.up * b, T = face.Nw, Nw = face.T * into };
                                    float faceAcross = Vector3.Dot(face.O, face.Nw);         // the room's wall face, along Nw
                                    float t0 = window ? faceAcross - WindowReturn : faceAcross - SaltmarshGeometry.Thick;
                                    var (ja, jb, ea2, eb2) = (t0, faceAcross, window ? End.Flat : End.Outside, End.Outside);
                                    // T = Nw: along runs from inside the wall out to the room's face
                                    for (int l = 0; l < 3; l++) Sweep(lods[l], prof, l, jface, ja, jb, ea2, eb2);
                                    if (isSkirting && !window)
                                    {
                                        var corner0 = face.T * at + face.Nw * faceAcross + Vector3.up * b;
                                        var corner1 = face.T * at + face.Nw * (faceAcross - SaltmarshGeometry.Thick) + Vector3.up * b;
                                        guards.Add((corner0, -face.T * into - face.Nw));
                                        guards.Add((corner1, -face.T * into + face.Nw));
                                    }
                                }
                            }
                            s = Mathf.Max(s, c.b);
                            es = c.eb;
                        }
                    }
                    Emit($"Trim_{room.Id.Replace("room.", "")}_{tag}", lods, material, root, statics);
                }
                // the rotunda's piers: trim round all four faces, a guard on every corner
                if (room.Def.Kind == "hub")
                {
                    var lods = new[] { new MeshBuild(), new MeshBuild(), new MeshBuild() };
                    foreach (var (fx, fy) in new[] { (0.25f, 0.25f), (0.75f, 0.25f), (0.25f, 0.75f), (0.75f, 0.75f) })
                    {
                        float px = room.X + room.W * fx, py = room.Y + room.D * fy, hw = 0.3f;
                        var faces = new[]
                        {
                            (new Face { O = new Vector3(0, b, py - hw), T = Vector3.right, Nw = Vector3.back }, px - hw, px + hw),
                            (new Face { O = new Vector3(0, b, py + hw), T = Vector3.right, Nw = Vector3.forward }, px - hw, px + hw),
                            (new Face { O = new Vector3(px - hw, b, 0), T = Vector3.forward, Nw = Vector3.left }, py - hw, py + hw),
                            (new Face { O = new Vector3(px + hw, b, 0), T = Vector3.forward, Nw = Vector3.right }, py - hw, py + hw),
                        };
                        foreach (var (f, fa, fb) in faces)
                            foreach (var prof in new[] { _p.skirting, _p.caprail })
                                for (int l = 0; l < 3; l++) Sweep(lods[l], prof, l, f, fa, fb, End.Outside, End.Outside);
                        foreach (var (sx, sz) in new[] { (-1f, -1f), (1f, -1f), (-1f, 1f), (1f, 1f) })
                            guards.Add((new Vector3(px + sx * hw, b, py + sz * hw), new Vector3(-sx, 0, -sz)));
                    }
                    Emit($"Trim_{room.Id.Replace("room.", "")}_piers", lods, material, root, statics);
                }
            }
            int placed = 0;
            if (guardModel != null)
                foreach (var (corner, block) in guards)
                {
                    var go = SaltmarshBuilder.Kitted("SM_TrimCornerGuard", corner + Vector3.up * _p.guard.z0, YawFor(guardModel, block), collider: false);
                    go.name = "TrimGuard";
                    placed++;
                }
            Debug.Log($"[SaltmarshTrim] {pieces} trim runs, {placed} corner guards (profiles {ProfilePath})");
        }

        /// <summary>The yaw (0/90/180/270) that turns the guard model so its flanges lie along the block's two faces.</summary>
        private static float YawFor(GameObject model, Vector3 block)
        {
            var mf = model.GetComponentsInChildren<MeshFilter>().FirstOrDefault(m => m.name.EndsWith("_LOD0")) ?? model.GetComponentInChildren<MeshFilter>();
            var c = mf.transform.localRotation * mf.sharedMesh.bounds.center;
            var flat = new Vector3(Mathf.Sign(c.x), 0f, Mathf.Sign(c.z));
            float best = 0f, bestDot = float.NegativeInfinity;
            foreach (var yaw in new[] { 0f, 90f, 180f, 270f })
            {
                float d = Vector3.Dot(Quaternion.Euler(0, yaw, 0) * flat, new Vector3(Mathf.Sign(block.x), 0, Mathf.Sign(block.z)));
                if (d > bestDot) { bestDot = d; best = yaw; }
            }
            return best;
        }

        private static int[] Indices(Profile p, int lod) => lod == 0 ? Enumerable.Range(0, p.d.Length).ToArray() : lod == 1 ? p.lod1 : p.lod2;

        /// <summary>One profile swept along a face from s to e; Inside ends mitre back by d, Outside ends forward by d.</summary>
        private static void Sweep(MeshBuild mb, Profile p, int lod, Face f, float s, float e, End es, End ee)
        {
            var idx = Indices(p, lod);
            int n = idx.Length;
            var arc = new float[p.d.Length];
            for (int i = 1; i < p.d.Length; i++) arc[i] = arc[i - 1] + Vector2.Distance(new Vector2(p.d[i], p.h[i]), new Vector2(p.d[i - 1], p.h[i - 1]));
            float total = arc[arc.Length - 1];
            float Shift(End end, float d) => end == End.Inside ? d : end == End.Outside ? -d : 0f;
            Vector3 P(float along, float d, float h) => f.O + f.T * along + f.Nw * d + Vector3.up * h;
            Vector3 SegN(int a, int b)
            {
                float dd = p.d[b] - p.d[a], dh = p.h[b] - p.h[a];
                return (f.Nw * dh - Vector3.up * dd).normalized;          // right of travel: out of the trim
            }
            // smoothed vertex normals where the profile bends gently (< 40 degrees), hard edges elsewhere
            for (int k = 0; k + 1 < n; k++)
            {
                int a = idx[k], b = idx[k + 1];
                var segN = SegN(a, b);
                Vector3 NAt(int kk, Vector3 own)
                {
                    int i0 = idx[kk];
                    Vector3 other = kk == k ? (k > 0 ? SegN(idx[k - 1], i0) : own) : (kk + 1 < n ? SegN(i0, idx[kk + 1]) : own);
                    return Vector3.Angle(other, own) < 40f ? (other + own).normalized : own;
                }
                var na = NAt(k, segN);
                var nb = NAt(k + 1, segN);
                float va = p.v0 + (p.v1 - p.v0) * arc[a] / total, vb = p.v0 + (p.v1 - p.v0) * arc[b] / total;
                float sa = s + Shift(es, p.d[a]), sb = s + Shift(es, p.d[b]);
                float ea = e - Shift(ee, p.d[a]), eb = e - Shift(ee, p.d[b]);
                int i00 = mb.Add(P(sa, p.d[a], p.h[a]), na, new Vector2(sa / _p.u_len, va));
                int i01 = mb.Add(P(ea, p.d[a], p.h[a]), na, new Vector2(ea / _p.u_len, va));
                int i10 = mb.Add(P(sb, p.d[b], p.h[b]), nb, new Vector2(sb / _p.u_len, vb));
                int i11 = mb.Add(P(eb, p.d[b], p.h[b]), nb, new Vector2(eb / _p.u_len, vb));
                mb.Tri(i00, i01, i11, segN);
                mb.Tri(i00, i11, i10, segN);
            }
            // flat ends: close the profile against the wall
            foreach (var (end, along, dir) in new[] { (es, s, -1f), (ee, e, 1f) })
            {
                if (end != End.Flat) continue;
                var cn = f.T * dir;
                var pts = idx.Select(i => (p.d[i], p.h[i])).ToList();
                if (p.d[idx[n - 1]] > 1e-5f) pts.Add((0f, p.h[idx[n - 1]]));
                if (p.d[idx[0]] > 1e-5f) pts.Add((0f, p.h[idx[0]]));
                var r = _p.cap_rect;
                Vector2 CapUV(float d, float h) => new Vector2(r[0] + d / _p.u_len, r[1] + (r[3] - r[1]) * Mathf.Clamp01((h - p.h.Min()) / 0.16f));
                int fan = mb.Add(P(along, p.cap_fan[0], p.cap_fan[1]), cn, CapUV(p.cap_fan[0], p.cap_fan[1]));
                var ring = pts.Select(q => mb.Add(P(along, q.Item1, q.Item2), cn, CapUV(q.Item1, q.Item2))).ToList();
                for (int i = 0; i < ring.Count; i++)
                {
                    int j = (i + 1) % ring.Count;
                    if ((mb.V[ring[i]] - mb.V[fan]).sqrMagnitude < 1e-10f || (mb.V[ring[j]] - mb.V[fan]).sqrMagnitude < 1e-10f) continue;
                    mb.Tri(fan, ring[i], ring[j], cn);
                }
            }
        }

        private static void Emit(string name, MeshBuild[] lods, Material material, Transform root, List<GameObject> statics)
        {
            if (lods[0].V.Count == 0) return;
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            var group = go.AddComponent<LODGroup>();
            var levels = new List<LOD>();
            float[] heights = { 0.12f, 0.035f, 0.008f };
            for (int l = 0; l < lods.Length; l++)
            {
                var mb = lods[l];
                var mesh = new Mesh { name = $"{name}_LOD{l}" };
                mesh.SetVertices(mb.V);
                mesh.SetNormals(mb.N);
                mesh.SetUVs(0, mb.UV);
                mesh.SetTriangles(mb.T, 0);
                mesh.RecalculateBounds();
                mesh.RecalculateTangents();
                if (l == 0) Unwrapping.GenerateSecondaryUVSet(mesh);
                string path = $"{SaltmarshGeometry.MeshFolder}/{name}_LOD{l}.asset";
                AssetDatabase.DeleteAsset(path);
                AssetDatabase.CreateAsset(mesh, path);
                var child = new GameObject($"{name}_LOD{l}", typeof(MeshFilter), typeof(MeshRenderer));
                child.transform.SetParent(go.transform, false);
                child.GetComponent<MeshFilter>().sharedMesh = mesh;
                var r = child.GetComponent<MeshRenderer>();
                r.sharedMaterial = material;
                if (l > 0)
                {
                    // the coarser LODs take their light from probes (only LOD0 has lightmap UVs)
                    r.receiveGI = ReceiveGI.LightProbes;
                    r.lightProbeUsage = LightProbeUsage.BlendProbes;
                }
                levels.Add(new LOD(heights[l], new Renderer[] { r }));
                if (l == 0) statics.Add(child);
                else GameObjectUtility.SetStaticEditorFlags(child, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
            }
            group.SetLODs(levels.ToArray());
            group.RecalculateBounds();
        }
    }
}
