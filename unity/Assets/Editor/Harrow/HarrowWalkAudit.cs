using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using HollowLaws.Game.Harrow;
using HollowLaws.Game.Presentation;
using HollowLaws.Game.Sim;
using HollowLaws.Sim.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace HollowLaws.EditorTools.Harrow
{
    /// <summary>
    /// The owner's play test (2026-10-17) found what a picture from a room's middle never shows: an opened door leaving its
    /// fittings in the doorway, a room you cannot walk across, gaps on the stairs, a half car behind the lift gate. This walks
    /// the built Today scenes as a player would:
    ///   doors   every hinged door swung open; anything left inside the doorway (not the frame, not the leaf) is reported,
    ///           and a picture of each flagged door is taken from 1.2 m in front
    ///   walk    a player-sized capsule (r 0.3, h 1.8) flood-filled from each room's doors on a 0.2 m grid: blocked doorways,
    ///           rooms the player cannot cross, furniture pinning a passage narrower than the capsule
    ///   stairs  pictures down and up every flight from a player's eye on the treads; under-tread voids measured by ray
    ///   lift    a picture of every landing gate from 1.5 m
    /// Writes reports/audit/harrow_walk/ (pictures + walk.json). Needs the GPU (no -nographics).
    /// </summary>
    public static class HarrowWalkAudit
    {
        private const float Radius = 0.35f, Height = 1.8f, Step = 0.1f;   // the player's own capsule
        private static string DirOut;

        public static void RunFromCommandLine()
        {
            int code = 0;
            try { Run(); }
            catch (System.Exception e) { Debug.LogException(e); code = 1; }
            EditorApplication.Exit(code);
        }

        private static void Run()
        {
            string dir = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..", "..", "reports", "audit", "harrow_walk"));
            Directory.CreateDirectory(dir);
            DirOut = dir;
            var map = new WorldMap(SimContent.Load().Maps[HarrowRuntime.MapId]);
            float storey = map.Def.StoreyHeightM;
            var issues = new List<string>();
            var shots = new List<string>();
            for (int f = 0; f < 6; f++)
            {
                EditorSceneManager.OpenScene(HarrowBuilder.ScenePath("today", "Core"), OpenSceneMode.Single);
                var level = EditorSceneManager.OpenScene(HarrowBuilder.ScenePath("today", "L" + f), OpenSceneMode.Additive);
                if (f < 5) EditorSceneManager.OpenScene(HarrowBuilder.ScenePath("today", "L" + (f + 1)), OpenSceneMode.Additive);
                UnityEngine.SceneManagement.SceneManager.SetActiveScene(level);
                LightProbes.Tetrahedralize();
                // the player's own body must not block its checks
                foreach (var cc in Object.FindObjectsByType<CharacterController>(FindObjectsSortMode.None)) cc.enabled = false;
                var cam = new GameObject("WalkCam").AddComponent<Camera>();
                cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.magenta;
                cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
                foreach (var c in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None)) if (c != cam) c.enabled = false;
                cam.fieldOfView = 75f; cam.nearClipPlane = 0.05f; cam.farClipPlane = 40f;

                Doors(map, f, storey, cam, dir, issues, shots);
                Physics.SyncTransforms();
                Walk(map, f, storey, issues);
                Stairs(map, f, storey, cam, dir, issues, shots);
                Lift(map, f, storey, cam, dir, shots);
                Object.DestroyImmediate(cam.gameObject);
            }
            var json = new StringBuilder("{\"issues\":[");
            json.Append(string.Join(",", issues.Select(i => "\"" + i.Replace("\\", "/").Replace("\"", "'") + "\"")));
            json.Append("],\"shots\":[").Append(string.Join(",", shots.Select(s => "\"" + s + "\""))).Append("]}");
            File.WriteAllText(System.IO.Path.Combine(dir, "walk.json"), json.ToString());
            Debug.Log($"[HarrowWalkAudit] {issues.Count} issues, {shots.Count} pictures -> {dir}");
        }

        // ------------------------------------------------------------------ doors

        private static void Doors(WorldMap map, int f, float storey, Camera cam, string dir, List<string> issues, List<string> shots)
        {
            float y0 = f * storey;
            foreach (var d in map.Doors.Where(d => d.Def.Kind == "door" && d.A.Floor == f && d.B.Floor == f))
            {
                var frame = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).FirstOrDefault(t => t.name == "Door_" + d.Id.Substring(5));
                if (frame == null) continue;
                var view = frame.GetComponentInChildren<DoorView>();
                if (view == null) continue;
                var hinge = view.transform;
                var before = hinge.localRotation;
                hinge.localRotation = Quaternion.Euler(0f, view.openAngle, 0f);
                // the doorway: between the jambs (1.0 m), floor to head (2.1 m), through the wall's thickness
                bool h = Mathf.Abs(frame.forward.z) > 0.5f;
                var c = frame.position + Vector3.up * 1.05f;
                var hole = new Bounds(c, h ? new Vector3(0.8f, 1.9f, 0.3f) : new Vector3(0.3f, 1.9f, 0.8f));
                var left = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)
                    .Where(r => r.enabled && r.bounds.Intersects(hole) && !r.transform.IsChildOf(frame) && r.bounds.size.magnitude < 3f)
                    .Where(r => !r.name.StartsWith("Walls") && !r.name.StartsWith("Floors") && !r.name.StartsWith("Ceilings"))
                    .ToList();
                var inLeaf = frame.GetComponentsInChildren<Renderer>().Where(r => !r.transform.IsChildOf(hinge) && r.bounds.Intersects(hole)
                    && r.bounds.size.y < 1.5f).ToList();   // a fitting of the frame model hanging in the opening (it should ride the leaf)
                var all = left.Concat(inLeaf).ToList();
                if (all.Count > 0)
                {
                    issues.Add($"L{f}: {d.Id} opened: still in the doorway: {string.Join(", ", all.Select(r => r.name).Distinct())}");
                    var side = h ? Vector3.forward : Vector3.right;
                    foreach (int s in new[] { -1, 1 })
                    {
                        var eye = c + side * (1.3f * s) + Vector3.up * 0.5f;
                        cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(c - eye));
                        string file = $"door_L{f}_{d.Id.Substring(5)}_{(s < 0 ? "a" : "b")}.jpg";
                        Shot(cam, System.IO.Path.Combine(dir, file)); shots.Add(file);
                    }
                }
                hinge.localRotation = before;
            }
        }

        // ------------------------------------------------------------------ walkability

        private static void Walk(WorldMap map, int f, float storey, List<string> issues)
        {
            float y0 = f * storey;
            int mask = ~0;
            bool Free(float x, float z) =>
                !Physics.CheckCapsule(new Vector3(x, y0 + Radius + 0.25f, z), new Vector3(x, y0 + Height - Radius, z), Radius, mask, QueryTriggerInteraction.Ignore);
            foreach (var r in map.Rooms.Where(r => r.Floor == f && !HarrowGeometry.IsShut(r) && r.Def.Kind != "lift" && r.Def.Kind != "stairs" && !r.Def.Outdoor))
            {
                int nx = Mathf.Max(1, Mathf.FloorToInt(r.W / Step)), nz = Mathf.Max(1, Mathf.FloorToInt(r.D / Step));
                var free = new bool[nx, nz];
                int total = 0;
                for (int i = 0; i < nx; i++)
                    for (int j = 0; j < nz; j++)
                    {
                        float x = r.X + (i + 0.5f) * Step, z = r.Y + (j + 0.5f) * Step;
                        free[i, j] = Free(x, z);
                        if (free[i, j]) total++;
                    }
                // seed from just inside every door of the room
                var seen = new bool[nx, nz];
                var q = new Queue<(int, int)>();
                var blockedDoors = new List<string>();
                foreach (var d in r.Doors)
                {
                    var p = d.PointIn(r);
                    int si = Mathf.Clamp(Mathf.FloorToInt((p.X - r.X) / Step), 0, nx - 1), sj = Mathf.Clamp(Mathf.FloorToInt((p.Y - r.Y) / Step), 0, nz - 1);
                    // the nearest free cell within 0.6 m of the door's point inside the room
                    (int, int)? best = null; float bd = 1e9f;
                    int reachCells = Mathf.CeilToInt(0.7f / Step);          // within 0.7 m of the way in, whatever the grid
                    for (int i = Mathf.Max(0, si - reachCells); i <= Mathf.Min(nx - 1, si + reachCells); i++)
                        for (int j = Mathf.Max(0, sj - reachCells); j <= Mathf.Min(nz - 1, sj + reachCells); j++)
                            if (free[i, j]) { float dd = (i - si) * (i - si) + (j - sj) * (j - sj); if (dd < bd) { bd = dd; best = (i, j); } }
                    if (best == null) { blockedDoors.Add(d.Id); continue; }
                    if (!seen[best.Value.Item1, best.Value.Item2]) { seen[best.Value.Item1, best.Value.Item2] = true; q.Enqueue(best.Value); }
                }
                int reached = 0;
                while (q.Count > 0)
                {
                    var (i, j) = q.Dequeue(); reached++;
                    foreach (var (di, dj) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                    {
                        int a = i + di, b = j + dj;
                        if (a < 0 || b < 0 || a >= nx || b >= nz || seen[a, b] || !free[a, b]) continue;
                        seen[a, b] = true; q.Enqueue((a, b));
                    }
                }
                foreach (var id in blockedDoors) issues.Add($"L{f}: {r.Id}: the player cannot step in through {id} (furniture or a wall piece fills the way in)");
                if (blockedDoors.Count > 0 || (total > 4 && reached < total * (r.W * r.D < 6f ? 0.55f : 0.8f)))
                {
                    // a map of what the body meets: white open, green reached from a door, black blocked; what blocks, logged
                    var tex = new Texture2D(nx * 4, nz * 4, TextureFormat.RGB24, false);
                    for (int i = 0; i < nx; i++)
                        for (int j = 0; j < nz; j++)
                        {
                            var col = !free[i, j] ? Color.black : seen[i, j] ? new Color(0.3f, 0.8f, 0.3f) : Color.white;
                            for (int a2 = 0; a2 < 4; a2++) for (int b2 = 0; b2 < 4; b2++) tex.SetPixel(i * 4 + a2, j * 4 + b2, col);
                        }
                    tex.Apply();
                    File.WriteAllBytes(System.IO.Path.Combine(DirOut, $"walkmap_L{f}_{r.Id.Substring(5)}.png"), tex.EncodeToPNG());
                    Object.DestroyImmediate(tex);
                    var blockers = Physics.OverlapBox(new Vector3(r.X + r.W / 2f, y0 + 1f, r.Y + r.D / 2f), new Vector3(r.W / 2f, 0.7f, r.D / 2f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
                    issues.Add($"L{f}: {r.Id}: colliders inside: {string.Join(", ", blockers.Select(c => c.name + "[" + c.GetType().Name + " " + c.bounds.center.x.ToString("0.0", CultureInfo.InvariantCulture) + "," + c.bounds.center.z.ToString("0.0", CultureInfo.InvariantCulture) + " size " + c.bounds.size.x.ToString("0.0", CultureInfo.InvariantCulture) + "x" + c.bounds.size.z.ToString("0.0", CultureInfo.InvariantCulture) + "]").Distinct())}");
                }
                int cells = nx * nz;
                float freeShare = total / (float)cells, reachShare = total > 0 ? reached / (float)total : 0f;
                bool small = r.W * r.D < 6f;              // a council bathroom or box room: tight by nature
                if (r.Doors.Count > 0 && reachShare < (small ? 0.55f : 0.8f) && total > 4)
                    issues.Add(string.Format(CultureInfo.InvariantCulture, "L{0}: {1}: {2:0}% of its open floor cannot be reached from its doors (furniture closes a passage)", f, r.Id, (1 - reachShare) * 100));
                if (freeShare < (small ? 0.1f : 0.25f) && cells > 20)
                    issues.Add(string.Format(CultureInfo.InvariantCulture, "L{0}: {1}: only {2:0}% of the floor is walkable (crowded or blocked)", f, r.Id, freeShare * 100));
            }
        }

        // ------------------------------------------------------------------ stairs

        private static void Stairs(WorldMap map, int f, float storey, Camera cam, string dir, List<string> issues, List<string> shots)
        {
            float y0 = f * storey;
            foreach (var fl in map.Def.Flights.Where(x => x.Floor == f))
            {
                float x0 = fl.Box[0], z0 = fl.Box[1], x1 = fl.Box[2], z1 = fl.Box[3];
                bool north = fl.Climbs == "north";
                // treads: rays down along the flight's centre line every 0.25 m; a miss or a big drop is a hole in the stair
                int holes = 0, n = 0;
                for (float t = 0.05f; t < 0.95f; t += 0.05f)
                    for (float u = 0.2f; u <= 0.8f; u += 0.3f)
                    {
                        float x = Mathf.Lerp(x0, x1, u), z = north ? Mathf.Lerp(z0, z1, t) : Mathf.Lerp(z1, z0, t);
                        float expect = y0 + Mathf.Lerp(fl.From, fl.To, t);
                        n++;
                        if (!Physics.Raycast(new Vector3(x, expect + 1.2f, z), Vector3.down, out var hit, 2.4f, ~0, QueryTriggerInteraction.Ignore) || Mathf.Abs(hit.point.y - expect) > 0.3f) holes++;
                    }
                if (holes > 0) issues.Add($"L{f}: {fl.Id}: {holes} of {n} points on the treads have no step under them within 0.3 m");
                // pictures: from the bottom looking up the flight, and from the top looking down it
                var bottom = new Vector3((x0 + x1) / 2f, y0 + fl.From + 1.6f, north ? z0 + 0.3f : z1 - 0.3f);
                var top = new Vector3((x0 + x1) / 2f, y0 + fl.To + 1.6f, north ? z1 - 0.2f : z0 + 0.2f);
                cam.transform.SetPositionAndRotation(bottom, Quaternion.LookRotation(top - bottom + Vector3.down * 0.4f));
                string a = $"stair_L{f}_{fl.Id.Substring(7)}_up.jpg"; Shot(cam, System.IO.Path.Combine(dir, a)); shots.Add(a);
                cam.transform.SetPositionAndRotation(top, Quaternion.LookRotation(bottom - top + Vector3.down * 0.6f));
                string b = $"stair_L{f}_{fl.Id.Substring(7)}_down.jpg"; Shot(cam, System.IO.Path.Combine(dir, b)); shots.Add(b);
            }
        }

        // ------------------------------------------------------------------ lift

        private static void Lift(WorldMap map, int f, float storey, Camera cam, string dir, List<string> shots)
        {
            foreach (var d in map.Doors.Where(d => d.Def.Kind == "lift_gate" && d.A.Floor == f))
            {
                var g = new Vector3(d.Def.Pos[0], f * storey + 1.5f, d.Def.Pos[1]);
                var eye = g + new Vector3(0.3f, 0.1f, -1.6f);
                cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(g - eye));
                string file = $"lift_L{f}.jpg"; Shot(cam, System.IO.Path.Combine(dir, file)); shots.Add(file);
            }
        }

        private static void Shot(Camera cam, string file)
        {
            const int w = 960, h = 540;
            var rt = new RenderTexture(w, h, 24); cam.targetTexture = rt; cam.aspect = (float)w / h; cam.Render(); RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
            File.WriteAllBytes(file, tex.EncodeToJPG(85));
            cam.targetTexture = null; RenderTexture.active = null; Object.DestroyImmediate(rt); Object.DestroyImmediate(tex);
        }
    }
}
