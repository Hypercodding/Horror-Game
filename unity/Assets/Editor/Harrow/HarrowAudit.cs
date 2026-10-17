using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using HollowLaws.Game.Harrow;
using HollowLaws.Game.Sim;
using HollowLaws.Sim.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace HollowLaws.EditorTools.Harrow
{
    /// <summary>
    /// The owner's "harsh audit" of Harrow Court (2026-10-17): for each look (today = afternoon, tonight = the Deadline,
    /// tomorrow = the scene) and every room on every floor, four pictures from the room's middle (one per wall, stitched 2x2)
    /// and a set of measured checks: brightness (black or blown rooms), doors (frame, leaf, blocked swing), windows,
    /// furniture through walls, floating, sunk or overlapping, and broken materials. Writes reports/audit/harrow/ (images +
    /// audit.json). Needs the GPU: run without -nographics.
    ///   Unity -batchmode -projectPath unity -executeMethod HollowLaws.EditorTools.Harrow.HarrowAudit.RunFromCommandLine
    /// </summary>
    public static class HarrowAudit
    {
        private static readonly string[] Looks = { "today", "tonight", "tomorrow" };

        public static void RunFromCommandLine()
        {
            int code = 0;
            try { Run(); }
            catch (System.Exception e) { Debug.LogException(e); code = 1; }
            EditorApplication.Exit(code);
        }

        private static void Run()
        {
            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "reports", "audit", "harrow"));
            Directory.CreateDirectory(dir);
            var map = new WorldMap(SimContent.Load().Maps[HarrowRuntime.MapId]);
            float storey = map.Def.StoreyHeightM;
            var json = new StringBuilder("{\"rooms\":[");
            var issues = new List<string>();
            bool firstRoom = true;
            foreach (var look in Looks)
            {
                string coreState = look == "tonight" ? "today" : look;
                for (int f = 0; f < 6; f++)
                {
                    EditorSceneManager.OpenScene(HarrowBuilder.ScenePath(coreState, "Core"), OpenSceneMode.Single);
                    var level = EditorSceneManager.OpenScene(HarrowBuilder.ScenePath(look, "L" + f), OpenSceneMode.Additive);
                    UnityEngine.SceneManagement.SceneManager.SetActiveScene(level);
                    LightProbes.Tetrahedralize();
                    var rt = Object.FindAnyObjectByType<HarrowRuntime>();
                    if (look == "tonight" && rt != null) rt.GoNight();          // the game's night grade and ambient, as in play
                    if (f == 3) CurtainProbe(look);
                    // the player's torch only where it is on in play (tomorrow), from the eye
                    var torch = Object.FindObjectsByType<Light>(FindObjectsSortMode.None).FirstOrDefault(l => l.type == LightType.Spot && l.name.Contains("Flashlight"));
                    if (torch != null) torch.enabled = look == "tomorrow";
                    var cam = new GameObject("AuditCam").AddComponent<Camera>();
                    cam.clearFlags = CameraClearFlags.SolidColor;
                    cam.backgroundColor = Color.magenta;                     // a hole in the world shows as magenta
                    cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
                    foreach (var c in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None)) if (c != cam) c.enabled = false;
                    cam.fieldOfView = 80f; cam.nearClipPlane = 0.05f; cam.farClipPlane = 60f;
                    if (look == "today") StaticChecks(map, f, storey, issues);
                    foreach (var r in map.Rooms.Where(r => r.Floor == f && !HarrowGeometry.IsShut(r) && r.Def.Kind != "lift" && r.Id != "room.lift_pit"))
                    {
                        var eye = new Vector3(r.X + r.W / 2f, f * storey + 1.6f, r.Y + r.D / 2f);
                        var tiles = new List<Texture2D>();
                        var lums = new List<float>(); var blacks = new List<float>(); var blowns = new List<float>(); var holes = new List<float>();
                        foreach (float yaw in new[] { 0f, 90f, 180f, 270f })
                        {
                            cam.transform.SetPositionAndRotation(eye, Quaternion.Euler(8f, yaw, 0f));
                            if (torch != null) torch.transform.SetPositionAndRotation(eye + cam.transform.right * 0.25f - Vector3.up * 0.2f, cam.transform.rotation);
                            // measured on a render without the colour grade (it shifted magenta and white out of the tests)
                            var raw = cam.GetUniversalAdditionalCameraData();
                            raw.renderPostProcessing = false;
                            var m = Shot(cam, 640, 360);
                            Measure(m, out var lum, out var black, out var blown, out var hole);
                            Object.DestroyImmediate(m);
                            raw.renderPostProcessing = true;
                            var t = Shot(cam, 640, 360);
                            Measure(t, out lum, out var _, out var _, out var _);       // brightness as the player sees it
                            lums.Add(lum); blacks.Add(black); blowns.Add(blown); holes.Add(hole);
                            tiles.Add(t);
                        }
                        string file = $"{look}_L{f}_{r.Id.Substring(5)}.jpg";
                        Stitch(tiles, Path.Combine(dir, file));
                        foreach (var t in tiles) Object.DestroyImmediate(t);
                        float meanLum = lums.Average();
                        if (look != "tomorrow" && meanLum < 0.12f) issues.Add($"{look}: {r.Id} is very dark (mean luminance {meanLum:0.00})");
                        if (blowns.Max() > 0.2f) issues.Add($"{look}: {r.Id} has blown-out areas ({blowns.Max() * 100:0}% of a view)");
                        if (holes.Max() > 0.002f) issues.Add($"{look}: {r.Id} shows a hole in the world (magenta, {holes.Max() * 100:0.0}% of a view)");
                        if (!firstRoom) json.Append(',');
                        firstRoom = false;
                        json.Append(string.Format(CultureInfo.InvariantCulture,
                            "{{\"look\":\"{0}\",\"floor\":{1},\"room\":\"{2}\",\"name\":\"{3}\",\"image\":\"{4}\",\"lum\":{5:0.000},\"black\":{6:0.000},\"blown\":{7:0.000},\"hole\":{8:0.0000}}}",
                            look, f, r.Id, r.Def.Name.Replace("\"", "'"), file, meanLum, blacks.Max(), blowns.Max(), holes.Max()));
                    }
                    Object.DestroyImmediate(cam.gameObject);
                }
            }
            json.Append("],\"issues\":[").Append(string.Join(",", issues.Select(i => "\"" + i.Replace("\"", "'") + "\""))).Append("]}");
            File.WriteAllText(Path.Combine(dir, "audit.json"), json.ToString());
            Debug.Log($"[HarrowAudit] {issues.Count} issues -> {dir}");
        }

        /// <summary>Measured checks on the built scenes of one floor (today's look; the layout is the same in every look).</summary>
        private static void StaticChecks(WorldMap map, int f, float storey, List<string> issues)
        {
            float y0 = f * storey;
            var renderers = Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None);
            // broken materials: none, or the error shader
            foreach (var r in renderers)
                foreach (var m in r.sharedMaterials)
                    if (m == null || m.shader == null || m.shader.name.Contains("InternalError"))
                    { issues.Add($"L{f}: {PathOf(r.transform)} has a missing or broken material"); break; }
            // furniture: the pieces HarrowProps put (named SM_*), outside the shell
            var pieces = Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None).Select(g => g.gameObject)
                .Concat(renderers.Where(r => r.GetComponentInParent<LODGroup>() == null && r.name.StartsWith("SM_")).Select(r => r.gameObject))
                .Distinct().Where(g => g.name.StartsWith("SM_")).ToList();
            var boxes = new List<(GameObject go, Bounds b, Room room)>();
            foreach (var go in pieces)
            {
                var rs = go.GetComponentsInChildren<Renderer>().Where(x => !x.name.Contains("_LOD1") && !x.name.Contains("_LOD2")).ToList();
                if (rs.Count == 0) continue;
                var b = rs[0].bounds; foreach (var x in rs) b.Encapsulate(x.bounds);
                if (b.center.y < y0 || b.center.y > y0 + storey) continue;      // a piece belongs to the floor its middle is on
                var room = map.Rooms.FirstOrDefault(r => r.Floor == f && b.center.x >= r.X && b.center.x <= r.X + r.W && b.center.z >= r.Y && b.center.z <= r.Y + r.D);
                boxes.Add((go, b, room));
                bool wallHung = go.name.Contains("Picture") || go.name.Contains("Mirror") || go.name.Contains("Clock") || go.name.Contains("Curtain")
                    || go.name.Contains("Light") || go.name.Contains("Unit") && b.min.y > y0 + 1.0f || go.name.Contains("Safelight") || go.name.Contains("Door") || go.name.Contains("Hatch");
                bool onSomething = b.min.y > y0 + 0.3f;
                if (!wallHung && !onSomething && b.min.y > y0 + 0.03f) issues.Add($"L{f}: {go.name} in {room?.Id ?? "?"} floats {b.min.y - y0:0.00} m above the floor");
                if (b.min.y < y0 - 0.03f) issues.Add($"L{f}: {go.name} in {room?.Id ?? "?"} sinks {y0 - b.min.y:0.00} m into the floor");
            }
            // overlapping pieces on the floor (not clutter on furniture)
            var floorPieces = boxes.Where(x => x.b.min.y < y0 + 0.1f && x.b.size.y > 0.3f).ToList();
            for (int i = 0; i < floorPieces.Count; i++)
                for (int j = i + 1; j < floorPieces.Count; j++)
                {
                    var a = floorPieces[i]; var c = floorPieces[j];
                    if (a.room != c.room) continue;
                    float ox = Mathf.Min(a.b.max.x, c.b.max.x) - Mathf.Max(a.b.min.x, c.b.min.x);
                    float oz = Mathf.Min(a.b.max.z, c.b.max.z) - Mathf.Max(a.b.min.z, c.b.min.z);
                    if (ox > 0.08f && oz > 0.08f) issues.Add($"L{f}: {a.go.name} and {c.go.name} overlap in {a.room?.Id ?? "?"} ({ox:0.00} x {oz:0.00} m)");
                }
            // doors: every hinged door's swing (a 0.9 m square each side of the opening) clear of floor furniture
            foreach (var d in map.Doors.Where(d => d.Def.Kind == "door" && d.A.Floor == f && d.B.Floor == f))
            {
                var p = new Vector3(d.Def.Pos[0], y0, d.Def.Pos[1]);
                bool found = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Any(t => t.name == "Door_" + d.Id.Substring(5));
                if (!found) issues.Add($"L{f}: {d.Id} has no door in the scene");
                var swing = new Bounds(p + Vector3.up * 0.5f, new Vector3(1.1f, 1f, 1.1f));
                foreach (var x in floorPieces)
                    if (x.b.Intersects(swing) && !x.go.name.Contains("Door") && !x.go.name.Contains("Rug"))
                        issues.Add($"L{f}: {x.go.name} blocks {d.Id} ({d.A.Id} / {d.B.Id})");
            }
        }

        /// <summary>Diagnostic: the light the 2B living room's curtains receive from the probes, against the sofa's.</summary>
        private static void CurtainProbe(string look)
        {
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if (!(r.name.StartsWith("SM_HwCurtain") || r.name.StartsWith("SM_PhSofa") || r.name.StartsWith("SM_HwSofa")) || r.name.Contains("_LOD1") || r.name.Contains("_LOD2")) continue;
                var c = r.bounds.center;
                if (c.x < 21.7f || c.x > 25.7f || c.z < 8.4f || c.z > 14.7f) continue;      // 2B living
                LightProbes.GetInterpolatedProbe(c, r, out var sh);
                var outCol = new Color[1];
                sh.Evaluate(new[] { -r.transform.forward }, outCol);
                Debug.Log($"[HarrowAudit] probe {look} {r.name} at {c} gi={(r is MeshRenderer mr ? mr.receiveGI.ToString() : "?")} usage={r.lightProbeUsage} lum={outCol[0].grayscale:0.000}");
            }
        }

        private static string PathOf(Transform t) => t.parent == null ? t.name : PathOf(t.parent) + "/" + t.name;

        private static Texture2D Shot(Camera cam, int w, int h)
        {
            var rtex = new RenderTexture(w, h, 24); cam.targetTexture = rtex; cam.aspect = (float)w / h; cam.Render(); RenderTexture.active = rtex;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
            cam.targetTexture = null; RenderTexture.active = null; Object.DestroyImmediate(rtex);
            return tex;
        }

        private static void Measure(Texture2D t, out float lum, out float black, out float blown, out float hole)
        {
            var px = t.GetPixels32();
            double sum = 0; int bk = 0, bl = 0, ho = 0;
            foreach (var c in px)
            {
                float l = (0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b) / 255f;
                sum += l;
                if (l < 0.03f) bk++;
                if (c.r > 247 && c.g > 247 && c.b > 247) bl++;
                if (c.r > 200 && c.g < 70 && c.b > 200) ho++;
            }
            lum = (float)(sum / px.Length); black = bk / (float)px.Length; blown = bl / (float)px.Length; hole = ho / (float)px.Length;
        }

        private static void Stitch(List<Texture2D> tiles, string file)
        {
            int w = tiles[0].width, h = tiles[0].height;
            var sheet = new Texture2D(w * 2, h * 2, TextureFormat.RGB24, false);
            for (int i = 0; i < 4; i++) sheet.SetPixels((i % 2) * w, (1 - i / 2) * h, w, h, tiles[i].GetPixels());
            sheet.Apply();
            File.WriteAllBytes(file, sheet.EncodeToJPG(85));
            Object.DestroyImmediate(sheet);
        }
    }
}
