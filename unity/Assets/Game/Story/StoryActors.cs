using System.Collections.Generic;
using HollowLaws.Game.Presentation;
using HollowLaws.Sim.Core;
using HollowLaws.Sim.Story;
using UnityEngine;

namespace HollowLaws.Game.Story
{
    /// <summary>
    /// People for the mode shell: each person of Today as their real body (P5: PeopleCatalog -> PersonView) or, with no look
    /// yet, a stand-in, driven
    /// only by the story's person agents (position, facing, offsite), with a name tag; the other Wardens online; and in
    /// Tomorrow a dark shape where the sim's Echo is (P4 replaces it). Presentation only: it reads the sim, never writes it.
    /// </summary>
    public sealed class StoryActors : MonoBehaviour
    {
        public StoryStage stage;

        private sealed class Body
        {
            public Transform Root;
            public TextMesh Tag;
            public Vector3 Target;
            public float Yaw;
            public bool Placed;
            /// <summary>The person's real body (P5, PeopleCatalog), when the person has a look; else the capsule.</summary>
            public HollowLaws.Game.People.PersonView View;
        }

        private readonly Dictionary<string, Body> _people = new Dictionary<string, Body>();
        private readonly Dictionary<string, Body> _wardens = new Dictionary<string, Body>();
        private Body _echo;

        /// <summary>Stand-ins showing now (tests read it).</summary>
        public int PeopleShown { get { int n = 0; foreach (var b in _people.Values) if (b.Root.gameObject.activeSelf) n++; return n; } }
        public bool EchoShown => _echo != null && _echo.Root.gameObject.activeSelf;

        /// <summary>Where a person's stand-in is now (tests and prompts).</summary>
        public bool PersonAt(string id, out Vector3 at)
        {
            at = default;
            if (!_people.TryGetValue(id, out var b) || !b.Root.gameObject.activeSelf) return false;
            at = b.Root.position;
            return true;
        }

        private int _snapAtTick = -1;

        /// <summary>
        /// The story moved people a long way in one go (a wait ran the clock on, the time jump, a test's RunUntil): put
        /// every view straight where the sim has them instead of walking there, once the story (online: the replica) has
        /// reached <paramref name="tick"/>.
        /// </summary>
        public void SnapAt(int tick)
        {
            if (tick > _snapAtTick) _snapAtTick = tick;
        }

        internal static Material Mat(Color c, float emission = 0f) => LitMaterial.Make(c, emission);

        private Body Make(string name, Color color, float height, string label)
        {
            var root = new GameObject(name).transform;
            root.SetParent(transform, false);
            var cap = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            Destroy(cap.GetComponent<Collider>());                       // stand-ins never block the Warden (the sim decides who is where)
            cap.transform.SetParent(root, false);
            cap.transform.localScale = new Vector3(0.5f, height * 0.5f, 0.4f);
            cap.transform.localPosition = new Vector3(0, height * 0.5f, 0);
            cap.GetComponent<MeshRenderer>().sharedMaterial = Mat(color);
            var nose = GameObject.CreatePrimitive(PrimitiveType.Cube);   // which way they face
            Destroy(nose.GetComponent<Collider>());
            nose.transform.SetParent(root, false);
            nose.transform.localScale = new Vector3(0.18f, 0.08f, 0.2f);
            nose.transform.localPosition = new Vector3(0, height - 0.25f, 0.22f);
            nose.GetComponent<MeshRenderer>().sharedMaterial = Mat(color * 0.5f);
            TextMesh tag = null;
            if (label != null)
            {
                var t = new GameObject("Tag");
                t.transform.SetParent(root, false);
                t.transform.localPosition = new Vector3(0, height + 0.3f, 0);
                tag = t.AddComponent<TextMesh>();
                tag.text = label;
                tag.characterSize = 0.012f;            // ~10 cm letters: a name, not a sign
                tag.fontSize = 48;
                tag.anchor = TextAnchor.MiddleCenter;
                tag.alignment = TextAlignment.Center;
                tag.color = new Color(1f, 0.92f, 0.78f, 0.9f);
                var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                tag.font = font;
                t.GetComponent<MeshRenderer>().sharedMaterial = font.material;
                t.AddComponent<FaceCamera>();
            }
            return new Body { Root = root, Tag = tag };
        }

        private void Update()
        {
            var m = stage != null ? stage.Match : null;
            if (m == null) return;
            float k = 1f - Mathf.Exp(-Time.deltaTime * (stage.Online ? 8f : 16f));
            if (_snapAtTick >= 0 && m.Tick >= _snapAtTick)
            {
                _snapAtTick = -1;
                foreach (var b in _people.Values) b.Placed = false;
                foreach (var b in _wardens.Values) b.Placed = false;
            }
            if (m.Living)
            {
                foreach (var a in m.People)
                {
                    if (!_people.TryGetValue(a.Id, out var b))
                    {
                        b = MakePerson(a.Id, RoleColor(a.Def.Role), a.Def.Name, a.Index);
                        _people[a.Id] = b;
                    }
                    if (b.View != null) DrivePerson(b, !a.Offsite, a.Pos, a.Facing);
                    else Drive(b, !a.Offsite, a.Pos, a.Facing, k);
                }
            }
            else foreach (var b in _people.Values) b.Root.gameObject.SetActive(false);

            // the other Wardens (online): from the story's players (Today) or the scene match's (Tomorrow)
            if (stage.Online)
            {
                if (m.Tomorrow != null)
                    foreach (var p in m.Tomorrow.Players) Warden(p.Id, p.Index, p.Present, p.Pos, p.Facing, k);
                else
                    foreach (var p in m.Players) Warden(p.Id, p.Index, true, p.Pos, p.Facing, k);
            }

            if (m.Tomorrow != null)
            {
                if (_echo == null) _echo = Make("Echo", new Color(0.02f, 0.02f, 0.025f), 2.05f, null);
                var e = m.Tomorrow.Entity;
                Drive(_echo, e.State != HollowLaws.Sim.Model.EntityState.Dormant, e.Pos, e.Facing, k);
            }
            else if (_echo != null) _echo.Root.gameObject.SetActive(false);
        }

        /// <summary>A person of Today: their real body when they have a look (PeopleCatalog), else the stand-in.</summary>
        private Body MakePerson(string id, Color color, string label, int index)
        {
            var view = HollowLaws.Game.People.PeopleCatalog.Spawn(id, transform, 7919 * (index + 3) + 11);
            if (view == null) { var stand = Make("Person_" + id, color, 1.72f, label); Solid(stand.Root, 1.72f); return stand; }
            view.gameObject.name = "Person_" + id;
            // a real person wears no caption (owner QA 2026-10-17: the tag floated over the task card); TALK names them
            var b = Make("Anchor_" + id, color, 1.72f, null);
            foreach (var r in b.Root.GetComponentsInChildren<MeshRenderer>()) Destroy(r.gameObject);
            b.View = view;
            Solid(b.Root, 1.72f);
            return b;
        }

        /// <summary>
        /// A resident is a body the Warden cannot walk through (owner QA 2026-10-18: "I am walking inside the people"): a
        /// slim capsule on the anchor that follows them, kinematic, so the CharacterController stops and slides round it.
        /// Slim (0.22 m) so someone in a doorway or on a landing can still be passed.
        /// </summary>
        private static void Solid(Transform root, float height)
        {
            var col = root.gameObject.AddComponent<CapsuleCollider>();
            col.radius = 0.22f;
            col.height = height;
            col.center = new Vector3(0f, height * 0.5f, 0f);
            var rb = root.gameObject.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
        }

        /// <summary>The real body walks itself (TeammateLocomotion via PersonView) after the sim's position; the tag rides it.</summary>
        private void DrivePerson(Body b, bool show, Vec2 pos, float facing)
        {
            var go = b.View.gameObject;
            if (go.activeSelf != show) { go.SetActive(show); b.Root.gameObject.SetActive(show); }
            if (!show) { b.Placed = false; return; }
            b.Target = b.Placed ? stage.ToUnityNear(pos, b.Target.y) : stage.ToUnity(pos);   // on the treads (HarrowStairs)
            b.Yaw = HollowLaws.Game.Sim.SimSpace.FacingToYaw(facing);
            if (!b.Placed) { b.View.Place(b.Target, b.Yaw); b.Placed = true; }
            var cam = stage.playerCamera;
            Vector3? eye = cam != null ? cam.transform.position : (Vector3?)null;
            b.View.Drive(b.Target, b.Yaw, -1, eye, Time.deltaTime);
            b.Root.SetPositionAndRotation(b.View.transform.position, b.View.transform.rotation);
            if (b.Tag != null) TagVisibility(b);
        }

        private void Warden(string id, int index, bool present, Vec2 pos, float facing, float k)
        {
            if (id == stage.LocalId) return;
            if (!_wardens.TryGetValue(id, out var b))
            {
                b = Make("Warden_" + id, CrewColors.Of(index), 1.78f, NameOf(id));
                _wardens[id] = b;
            }
            Drive(b, present, pos, facing, k);
        }

        private string NameOf(string id)
        {
            var net = stage.Net;
            if (net != null) foreach (var s in net.Slots) if (s.PlayerId == id) return s.Name;
            return id;
        }

        private void Drive(Body b, bool show, Vec2 pos, float facing, float k)
        {
            if (b.Root.gameObject.activeSelf != show) b.Root.gameObject.SetActive(show);
            if (!show) { b.Placed = false; return; }
            b.Target = b.Placed ? stage.ToUnityNear(pos, b.Target.y) : stage.ToUnity(pos);   // on the treads (HarrowStairs)
            b.Yaw = HollowLaws.Game.Sim.SimSpace.FacingToYaw(facing);
            if (!b.Placed || (b.Root.position - b.Target).sqrMagnitude > 9f) { b.Root.position = b.Target; b.Placed = true; }
            else b.Root.position = Vector3.Lerp(b.Root.position, b.Target, k);
            b.Root.rotation = Quaternion.Slerp(b.Root.rotation, Quaternion.Euler(0, b.Yaw, 0), k);
            if (b.Tag != null) TagVisibility(b);
        }

        /// <summary>The text shader draws over everything: a name shows only for someone close and in plain sight.</summary>
        private void TagVisibility(Body b)
        {
            var cam = stage.playerCamera;
            bool on = false;
            if (cam != null)
            {
                var at = b.Tag.transform.position;
                var from = cam.transform.position;
                float d = Vector3.Distance(at, from);
                on = d < 7f && !Physics.Linecast(from, at - (at - from).normalized * 0.4f, ~0, QueryTriggerInteraction.Ignore);
            }
            if (b.Tag.gameObject.activeSelf != on) b.Tag.gameObject.SetActive(on);
        }

        private static Color RoleColor(string role)
        {
            switch (role)
            {
                case "victim": return new Color(0.62f, 0.55f, 0.42f);
                case "killer": return new Color(0.32f, 0.3f, 0.34f);
                case "porter": return new Color(0.2f, 0.26f, 0.38f);
                case "suspect": return new Color(0.4f, 0.32f, 0.22f);
                default: return new Color(0.45f, 0.44f, 0.4f);
            }
        }
    }
}
