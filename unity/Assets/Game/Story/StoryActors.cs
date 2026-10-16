using System.Collections.Generic;
using HollowLaws.Game.Presentation;
using HollowLaws.Sim.Core;
using HollowLaws.Sim.Story;
using UnityEngine;

namespace HollowLaws.Game.Story
{
    /// <summary>
    /// Placeholder people for the mode shell (P3; the real characters are P5): a stand-in body per person of Today, driven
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
        }

        private readonly Dictionary<string, Body> _people = new Dictionary<string, Body>();
        private readonly Dictionary<string, Body> _wardens = new Dictionary<string, Body>();
        private Body _echo;
        private static Material _base;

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

        internal static Material Mat(Color c, float emission = 0f)
        {
            if (_base == null)
            {
                var sh = Shader.Find("Universal Render Pipeline/Lit");
                _base = sh != null ? new Material(sh) : new Material(Shader.Find("Standard"));
            }
            var m = new Material(_base);
            m.SetColor("_BaseColor", c);
            m.color = c;
            if (emission > 0f)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", c * emission);
            }
            return m;
        }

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
                tag.characterSize = 0.05f;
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
            if (m.Living)
            {
                foreach (var a in m.People)
                {
                    if (!_people.TryGetValue(a.Id, out var b))
                    {
                        b = Make("Person_" + a.Id, RoleColor(a.Def.Role), 1.72f, a.Def.Name);
                        _people[a.Id] = b;
                    }
                    Drive(b, !a.Offsite, a.Pos, a.Facing, k);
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
            b.Target = stage.ToUnity(pos);
            b.Yaw = HollowLaws.Game.Sim.SimSpace.FacingToYaw(facing);
            if (!b.Placed || (b.Root.position - b.Target).sqrMagnitude > 9f) { b.Root.position = b.Target; b.Placed = true; }
            else b.Root.position = Vector3.Lerp(b.Root.position, b.Target, k);
            b.Root.rotation = Quaternion.Slerp(b.Root.rotation, Quaternion.Euler(0, b.Yaw, 0), k);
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

    /// <summary>A name tag that turns to the camera (readable, never mirrored).</summary>
    public sealed class FaceCamera : MonoBehaviour
    {
        private static Camera _cam;

        private void LateUpdate()
        {
            if (_cam == null || !_cam.isActiveAndEnabled) _cam = Camera.main;
            if (_cam == null) return;
            transform.rotation = Quaternion.LookRotation(transform.position - _cam.transform.position, Vector3.up);
        }
    }
}
