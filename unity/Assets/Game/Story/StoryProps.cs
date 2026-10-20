using System.Collections.Generic;
using HollowLaws.Sim.Story;
using UnityEngine;

namespace HollowLaws.Game.Story
{
    /// <summary>
    /// What the people of Today hold or wear (data: each person's <c>props</c> in data/scenarios; presentation only, the
    /// sim never reads it): Irene's bag of exercise books when she comes in from school, Harker's camera on his chest,
    /// Ade's newspaper at the desk and his round book on his rounds, Mrs Rook's notebook, Martin's keys, Gemma's washing.
    /// Each prop is a small mesh built here from primitives (no external asset, nothing to licence) and follows the
    /// rig's bone (hand.L, hand.R, chest; the stand-in capsule's rough place when there is no rig) in world space after the
    /// animation, so the bones' own axes never tip it. Visibility (its from/to, rooms, hide_in) is decided only when the
    /// story minute or the person's room changes. No managed allocation per frame.
    /// </summary>
    [DefaultExecutionOrder(200)]
    public sealed class StoryProps : MonoBehaviour
    {
        public StoryStage stage;
        public StoryActors actors;

        private sealed class Entry
        {
            public int Person;
            public PersonPropDef Def;
            public int From = -1, To = int.MaxValue;
            public Transform Prop, Bone, Body;
            public Vector3 Offset;            // in the body's frame (x right, y up, z forward)
            public Vector3 StandIn;           // where it sits on a capsule stand-in
            public bool Shown;
            public int Minute = -1, Room = -1;
        }

        private readonly List<Entry> _entries = new List<Entry>();
        private bool _built;

        /// <summary>Props showing now (tests).</summary>
        public int Shown { get { int n = 0; foreach (var e in _entries) if (e.Shown) n++; return n; } }
        public bool IsShown(string person, string prop)
        {
            foreach (var e in _entries)
                if (e.Shown && e.Def.Prop == prop && stage.Match != null && stage.Match.People[e.Person].Id == person) return true;
            return false;
        }

        private void LateUpdate()
        {
            var m = stage != null ? stage.Match : null;
            if (m == null || !m.Living || actors == null) return;
            if (!_built) Build(m);
            for (int i = 0; i < _entries.Count; i++)
            {
                var e = _entries[i];
                if (e.Prop == null && !Attach(m, e)) continue;
                var a = m.People[e.Person];
                int room = a.Offsite ? -1 : m.Map.NearestRoom(a.Pos).Index;
                if (m.Minute != e.Minute || room != e.Room)
                {
                    e.Minute = m.Minute;
                    e.Room = room;
                    bool on = !a.Offsite && Visible(m, e, a);
                    if (on != e.Shown) { e.Shown = on; e.Prop.gameObject.SetActive(on); }
                }
                if (!e.Shown) continue;
                var rot = e.Body.rotation;
                var at = e.Bone != null ? e.Bone.position + rot * e.Offset : e.Body.position + rot * e.StandIn;
                e.Prop.SetPositionAndRotation(at, rot);
            }
        }

        private static bool Visible(StoryMatch m, Entry e, PersonAgent a)
        {
            int now = m.Minute;
            if (now < e.From || now >= e.To) return false;
            var room = m.Map.NearestRoom(a.Pos).Id;
            var d = e.Def;
            if (d.Rooms.Count > 0 && !d.Rooms.Contains(room)) return false;
            if (d.HideIn.Contains(room)) return false;
            return true;
        }

        private void Build(StoryMatch m)
        {
            _built = true;
            for (int pi = 0; pi < m.People.Count; pi++)
                foreach (var d in m.People[pi].Def.Props)
                    _entries.Add(new Entry
                    {
                        Person = pi, Def = d,
                        From = d.From != null ? StoryTime.Parse(d.From) : -1,
                        To = d.To != null ? StoryTime.Parse(d.To) : int.MaxValue,
                    });
        }

        /// <summary>Once the person's body exists: make the prop under it and find the bone it follows.</summary>
        private bool Attach(StoryMatch m, Entry e)
        {
            var id = m.People[e.Person].Id;
            var body = actors.BodyOf(id, out var visual);
            if (body == null) return false;
            e.Body = visual != null ? visual : body;
            e.Bone = visual != null ? FindBone(visual, e.Def.At) : null;
            e.Prop = Make(e.Def.Prop, body);
            bool chest = e.Def.At == "chest";
            float side = e.Def.At == "hand.L" ? -1f : 1f;
            e.Offset = chest ? new Vector3(0f, -0.06f, 0.13f) : HandOffset(e.Def.Prop);
            e.StandIn = chest ? new Vector3(0f, 1.32f, 0.2f) : new Vector3(0.28f * side, 0.82f, 0.02f) + HandOffset(e.Def.Prop);
            e.Prop.gameObject.SetActive(false);
            e.Shown = false;
            return true;
        }

        /// <summary>From the grip down to the prop's centre (it hangs from the hand).</summary>
        private static Vector3 HandOffset(string prop)
        {
            switch (prop)
            {
                case "prop.exercise_books": return new Vector3(0f, -0.17f, 0f);
                case "prop.newspaper": return new Vector3(0f, -0.14f, 0.02f);
                case "prop.round_book": return new Vector3(0f, -0.12f, 0.02f);
                case "prop.notebook": return new Vector3(0f, -0.05f, 0.03f);
                case "prop.keys": return new Vector3(0f, -0.04f, 0.02f);
                case "prop.washing_basket": return new Vector3(0.12f, -0.12f, 0f);
                default: return Vector3.zero;
            }
        }

        private static Transform FindBone(Transform root, string name)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) if (t.name == name) return t;
            return null;
        }

        // ---------------------------------------------------------------- the meshes (primitives, once)

        // per stage, never across scenes: a cached material can hold a shader whose bundle unloaded (it renders magenta)
        private static readonly Dictionary<Color, Material> Mats = new Dictionary<Color, Material>();

        private void Awake() => Mats.Clear();

        private static Material Mat(Color c)
        {
            if (!Mats.TryGetValue(c, out var m) || m == null) Mats[c] = m = LitMaterial.Make(c, 0f, 0.15f);
            return m;
        }

        private static Transform Part(Transform parent, PrimitiveType type, Color c, Vector3 pos, Vector3 size, Vector3 euler = default)
        {
            var go = GameObject.CreatePrimitive(type);
            var col = go.GetComponent<Collider>();                                 // a prop never blocks anyone
            if (Application.isPlaying) Destroy(col); else DestroyImmediate(col);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.transform.localScale = size;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = Mat(c);
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;      // small: not worth a shadow on a phone
            return go.transform;
        }

        /// <summary>A prop by id, metres, its origin at its centre, facing +z with the body.</summary>
        public static Transform Make(string id, Transform parent)
        {
            var root = new GameObject("Prop_" + id).transform;
            root.SetParent(parent, false);
            var paper = new Color(0.85f, 0.81f, 0.7f);
            switch (id)
            {
                case "prop.exercise_books":
                    // a canvas teacher's bag, exercise books standing up out of it
                    Part(root, PrimitiveType.Cube, new Color(0.32f, 0.31f, 0.2f), Vector3.zero, new Vector3(0.1f, 0.26f, 0.36f));
                    Part(root, PrimitiveType.Cube, new Color(0.62f, 0.2f, 0.16f), new Vector3(0f, 0.14f, -0.06f), new Vector3(0.07f, 0.06f, 0.2f));
                    Part(root, PrimitiveType.Cube, new Color(0.18f, 0.3f, 0.5f), new Vector3(0f, 0.15f, 0.07f), new Vector3(0.06f, 0.08f, 0.2f));
                    Part(root, PrimitiveType.Cube, paper, new Vector3(0f, 0.13f, 0.0f), new Vector3(0.05f, 0.05f, 0.21f));
                    Part(root, PrimitiveType.Cube, new Color(0.22f, 0.2f, 0.14f), new Vector3(0f, 0.2f, 0f), new Vector3(0.02f, 0.1f, 0.03f));   // the handle
                    break;
                case "prop.camera":
                    Part(root, PrimitiveType.Cube, new Color(0.06f, 0.06f, 0.06f), Vector3.zero, new Vector3(0.14f, 0.085f, 0.06f));
                    Part(root, PrimitiveType.Cube, new Color(0.7f, 0.7f, 0.68f), new Vector3(0f, 0.05f, 0f), new Vector3(0.12f, 0.02f, 0.05f));
                    Part(root, PrimitiveType.Cylinder, new Color(0.04f, 0.04f, 0.04f), new Vector3(0f, -0.005f, 0.05f), new Vector3(0.055f, 0.03f, 0.055f), new Vector3(90f, 0f, 0f));
                    Part(root, PrimitiveType.Cube, new Color(0.1f, 0.08f, 0.06f), new Vector3(-0.06f, 0.18f, -0.04f), new Vector3(0.015f, 0.32f, 0.006f), new Vector3(-20f, 0f, 12f));   // strap
                    Part(root, PrimitiveType.Cube, new Color(0.1f, 0.08f, 0.06f), new Vector3(0.06f, 0.18f, -0.04f), new Vector3(0.015f, 0.32f, 0.006f), new Vector3(-20f, 0f, -12f));
                    break;
                case "prop.newspaper":
                    Part(root, PrimitiveType.Cube, paper, Vector3.zero, new Vector3(0.015f, 0.3f, 0.22f));
                    Part(root, PrimitiveType.Cube, new Color(0.25f, 0.24f, 0.22f), new Vector3(0.008f, 0.1f, 0f), new Vector3(0.002f, 0.04f, 0.18f));   // the masthead
                    break;
                case "prop.round_book":
                    Part(root, PrimitiveType.Cube, new Color(0.33f, 0.12f, 0.1f), Vector3.zero, new Vector3(0.03f, 0.3f, 0.21f));
                    Part(root, PrimitiveType.Cube, paper, new Vector3(0f, 0f, 0.002f), new Vector3(0.026f, 0.29f, 0.205f));
                    break;
                case "prop.notebook":
                    Part(root, PrimitiveType.Cube, new Color(0.05f, 0.05f, 0.06f), Vector3.zero, new Vector3(0.016f, 0.15f, 0.1f));
                    break;
                case "prop.keys":
                    Part(root, PrimitiveType.Cylinder, new Color(0.62f, 0.6f, 0.55f), Vector3.zero, new Vector3(0.035f, 0.002f, 0.035f), new Vector3(0f, 0f, 90f));
                    Part(root, PrimitiveType.Cube, new Color(0.7f, 0.62f, 0.38f), new Vector3(0f, -0.03f, 0.005f), new Vector3(0.004f, 0.05f, 0.012f));
                    Part(root, PrimitiveType.Cube, new Color(0.6f, 0.6f, 0.6f), new Vector3(0f, -0.028f, -0.008f), new Vector3(0.004f, 0.045f, 0.01f), new Vector3(15f, 0f, 0f));
                    break;
                case "prop.washing_basket":
                    Part(root, PrimitiveType.Cube, new Color(0.55f, 0.42f, 0.26f), Vector3.zero, new Vector3(0.24f, 0.2f, 0.42f));
                    Part(root, PrimitiveType.Cube, new Color(0.8f, 0.78f, 0.74f), new Vector3(0f, 0.09f, 0f), new Vector3(0.2f, 0.06f, 0.36f));   // the washing
                    break;
                default:
                    Part(root, PrimitiveType.Cube, Color.magenta, Vector3.zero, Vector3.one * 0.08f);
                    break;
            }
            return root;
        }
    }
}
