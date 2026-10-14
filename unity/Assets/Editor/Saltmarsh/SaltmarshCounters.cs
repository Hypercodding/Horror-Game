using System.Linq;
using HollowLaws.Game.Case;
using HollowLaws.Game.Player;
using HollowLaws.Game.Sim;
using HollowLaws.Sim.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace HollowLaws.EditorTools.Saltmarsh
{
    /// <summary>
    /// The Warden's counters made real in Saltmarsh (owner 2026-10-14: "salt on a door, but there is no salt and I can't
    /// spread it"): a bin of rock salt in the linen store, the iron call bell in the rotunda, candles in the matron's
    /// office and the solarium, the two valve wheels in the hydro baths. Every salted-socket doorway gets a (hidden) salt
    /// line and every water-channel doorway a (dry) channel of running water; CounterView shows them when the sim says so.
    /// </summary>
    public static class SaltmarshCounters
    {
        private static AudioClip Clip(string n) => AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Art/Audio/" + n + ".wav");
        private static Transform _root;

        public static CounterView Build(WorldMap map, Transform root, SimRunner runner, Transform player)
        {
            _root = new GameObject("Counters").transform;
            _root.SetParent(root, false);
            var view = _root.gameObject.AddComponent<CounterView>();
            view.runner = runner;
            view.hud = Object.FindAnyObjectByType<WardenHud>();
            view.board = Object.FindAnyObjectByType<CaseBoard>();
            view.player = player;
            view.playerCamera = player.GetComponentInChildren<Camera>();
            view.icon = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/Icons/ic_take.png");
            view.bellClip = Clip("sfx_tool_bell"); view.pourClip = Clip("sfx_tool_salt_pour"); view.scoopClip = Clip("sfx_tool_salt_scoop");
            view.matchClip = Clip("sfx_tool_match"); view.valveClip = Clip("sfx_tool_valve");

            // the salt bin: linen store, against the west wall, facing into the room
            var bin = SaltmarshBuilder.Kitted("SM_SaltBin", SaltmarshBuilder.U(24.45f, 12.8f, 0), 90f, _root, collider: true);
            bin.name = "Counter_SaltBin";
            Fix(view, "salt_take", "room.linen_store", Point("BinFocus", bin.transform.position + Vector3.up * 0.75f), 1.9f);
            SignOver(bin.transform.position + Vector3.up * 1.15f + Vector3.right * 0.02f, -90f, "ROCK SALT");   // canvas front faces -Z: turned to read from the room

            // the call bell: rotunda, north wall, rope down to hand height
            var bell = SaltmarshBuilder.Kitted("SM_CallBell", SaltmarshBuilder.U(14.5f, 14f - 0.1f, 0, 1.125f), 180f, _root, collider: false);
            bell.name = "Counter_CallBell";
            var rope = Point("BellRope", SaltmarshBuilder.U(14.5f, 14f - 0.42f, 0, 1.3f));
            Fix(view, "bell", "room.rotunda", rope, 2.0f);

            // candles: on the matron's desk and cabinet, on the solarium table
            Candles(view, "room.matron_office", SaltmarshBuilder.U(44.3f, 3.25f, 1, PropKit.Size("SM_OfficeDesk").y), 0);
            Candles(view, "room.matron_office", SaltmarshBuilder.U(47.55f, 1.4f, 1, PropKit.Size("SM_PaintedCabinet").y), 1);
            Candles(view, "room.solarium", SaltmarshBuilder.U(31.3f, 14.2f, 1, PropKit.Size("SM_WoodTable").y), 2);

            // the valves: hydro baths, each beside the doorway its channel floods
            Valve(view, "valve.channel_north", SaltmarshBuilder.U(10f - 0.1f, 19f, 0, 0.785f), -90f);      // wheel centre 1.1 m up
            Valve(view, "valve.channel_south", SaltmarshBuilder.U(7.3f, 28f - 0.1f, 0, 0.785f), 180f);

            foreach (var d in map.Doors)
            {
                if (d.Backstage || d.Stairs) continue;
                var at = SaltmarshBuilder.U(d.Def.Pos[0], d.Def.Pos[1], d.A.Floor);
                float yaw = AlongWall(d) ? 90f : 0f;                 // the line lies across the opening
                if (d.Def.SaltSocket)
                {
                    Fix(view, "salt", d.Id, Point("SaltSocket_" + d.Id, at + Vector3.up * 0.25f), 1.8f);
                    var line = Flat("SaltLine_" + d.Id, at + Vector3.up * 0.008f, yaw, new Vector2(1.4f, 0.32f), SaltMat());
                    view.visuals.Add(new CounterView.Visual { kind = "salt_line", id = d.Id, go = line });
                }
                if (d.Def.WaterChannel != null)
                {
                    var water = Flat("Water_" + d.Id, at + Vector3.up * 0.012f, yaw, new Vector2(1.6f, 0.55f), WaterMat());
                    var src = water.AddComponent<AudioSource>();
                    HollowLaws.Game.Audio.MatronAudio.Spatial(src, 1.5f, 14f);
                    src.clip = Clip("amb_water_run"); src.loop = true; src.playOnAwake = false; src.volume = 0.8f;
                    view.visuals.Add(new CounterView.Visual { kind = "water", id = d.Def.WaterChannel, go = water, loop = src });
                }
            }
            Debug.Log($"[Saltmarsh] counters: {view.fixtures.Count} places to act, {view.visuals.Count} things that show");
            return view;
        }

        /// <summary>True when the door sits in a wall running north-south (x constant).</summary>
        private static bool AlongWall(Door d)
        {
            float x = d.Def.Pos[0];
            foreach (var r in new[] { d.A, d.B })
                if (Mathf.Abs(x - r.X) < 0.05f || Mathf.Abs(x - (r.X + r.W)) < 0.05f) return true;
            return false;
        }

        private static void Fix(CounterView v, string kind, string target, Transform at, float reach) =>
            v.fixtures.Add(new CounterView.Fixture { kind = kind, target = target, at = at, reach = reach });

        private static Transform Point(string name, Vector3 pos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_root, false);
            go.transform.position = pos;
            return go.transform;
        }

        private static GameObject Flat(string name, Vector3 pos, float yaw, Vector2 size, Material mat)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(q.GetComponent<Collider>());
            q.name = name;
            q.transform.SetParent(_root, false);
            q.transform.SetPositionAndRotation(pos, Quaternion.Euler(90f, yaw, 0f));
            q.transform.localScale = new Vector3(size.x, size.y, 1f);
            var r = q.GetComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.lightProbeUsage = LightProbeUsage.BlendProbes;
            return q;
        }

        private static void Candles(CounterView view, string roomId, Vector3 top, int n)
        {
            var group = new GameObject("Candles_" + roomId.Replace("room.", "") + "_" + n);
            group.transform.SetParent(_root, false);
            group.transform.position = top;
            var wax = Mat("M_CandleWax", new Color(0.86f, 0.8f, 0.66f), 0.35f);
            var flames = new GameObject("Flames");
            flames.transform.SetParent(group.transform, false);
            var flameMat = SaltmarshBuilder.Emissive("M_CandleFlame", new Color(1f, 0.62f, 0.25f), 8f);
            var rnd = new System.Random(roomId.GetHashCode() + n);
            for (int i = 0; i < 3; i++)
            {
                float h = 0.09f + 0.07f * (float)rnd.NextDouble();
                var off = new Vector3((i - 1) * 0.06f, 0f, (i % 2) * 0.05f - 0.02f);
                var c = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Object.DestroyImmediate(c.GetComponent<Collider>());
                c.name = "Candle";
                c.transform.SetParent(group.transform, false);
                c.transform.localPosition = off + Vector3.up * h / 2f;
                c.transform.localScale = new Vector3(0.035f, h / 2f, 0.035f);
                c.GetComponent<MeshRenderer>().sharedMaterial = wax;
                var f = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Object.DestroyImmediate(f.GetComponent<Collider>());
                f.name = "Flame";
                f.transform.SetParent(flames.transform, false);
                f.transform.localPosition = off + Vector3.up * (h + 0.018f);
                f.transform.localScale = new Vector3(0.012f, 0.028f, 0.012f);
                f.GetComponent<MeshRenderer>().sharedMaterial = flameMat;
                f.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
            var l = new GameObject("CandleLight").AddComponent<Light>();
            l.transform.SetParent(flames.transform, false);
            l.transform.localPosition = Vector3.up * 0.22f;
            l.type = LightType.Point; l.range = 3.5f; l.intensity = 1.6f; l.color = new Color(1f, 0.66f, 0.32f);
            l.shadows = LightShadows.None; l.lightmapBakeType = LightmapBakeType.Realtime;
            Fix(view, "candles", roomId, Point("CandleFocus_" + roomId + n, top + Vector3.up * 0.12f), 1.9f);
            view.visuals.Add(new CounterView.Visual { kind = "candles", id = roomId, go = flames, glow = l });
            flames.SetActive(false);                                       // unlit until a player lights them (CounterView)
        }

        private static void Valve(CounterView view, string valveId, Vector3 pos, float yaw)
        {
            var go = SaltmarshBuilder.Kitted("SM_ValveWheel", pos, yaw, _root, collider: false);
            go.name = "Counter_" + valveId;
            Fix(view, "valve", valveId, Point("ValveFocus_" + valveId, pos + Vector3.up * 0.315f + go.transform.forward * 0.3f), 1.8f);
        }

        /// <summary>A stencilled paper label on the wall above the bin, so the salt is found by reading, not by guessing.</summary>
        private static void SignOver(Vector3 pos, float yaw, string text)
        {
            var go = new GameObject("Sign_" + text, typeof(Canvas));
            go.transform.SetParent(_root, false);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            go.transform.localScale = Vector3.one * 0.001f;
            var c = go.GetComponent<Canvas>();
            c.renderMode = RenderMode.WorldSpace;
            ((RectTransform)go.transform).sizeDelta = new Vector2(520, 140);
            var bg = new GameObject("Card", typeof(RectTransform), typeof(UnityEngine.UI.RawImage)).GetComponent<UnityEngine.UI.RawImage>();
            bg.transform.SetParent(go.transform, false);
            var br = (RectTransform)bg.transform; br.anchorMin = Vector2.zero; br.anchorMax = Vector2.one; br.offsetMin = br.offsetMax = Vector2.zero;
            bg.texture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/UI/Clues/T_PaperBack_A.png");
            bg.color = new Color(0.8f, 0.78f, 0.7f);
            var t = new GameObject("Text", typeof(RectTransform), typeof(UnityEngine.UI.Text)).GetComponent<UnityEngine.UI.Text>();
            t.transform.SetParent(go.transform, false);
            var tr = (RectTransform)t.transform; tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one; tr.offsetMin = tr.offsetMax = Vector2.zero;
            t.font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Art/UI/Fonts/SpecialElite-Regular.ttf");
            t.text = text; t.fontSize = 84; t.alignment = TextAnchor.MiddleCenter; t.color = new Color(0.15f, 0.12f, 0.1f);
        }

        private static Material Mat(string name, Color color, float smooth)
        {
            string path = KitMaterials.MaterialFolder + "/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, path); }
            m.SetColor("_BaseColor", color); m.SetFloat("_Smoothness", smooth);
            EditorUtility.SetDirty(m);
            return m;
        }

        private static Material SaltMat() => SaltmarshDressing.DecalMat("SaltLine", 0.15f);

        private static Material WaterMat()
        {
            var m = Mat("M_ChannelWater", new Color(0.09f, 0.11f, 0.1f, 0.78f), 0.96f);
            m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent - 40;
            var n = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Environment/Textures/T_Plaster_N.png");
            if (n != null) { m.SetTexture("_BumpMap", n); m.SetFloat("_BumpScale", 0.5f); m.EnableKeyword("_NORMALMAP"); }
            return m;
        }
    }
}
