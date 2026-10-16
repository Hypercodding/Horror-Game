using System.Collections.Generic;
using HollowLaws.Game.Harrow;
using HollowLaws.Game.Presentation;
using HollowLaws.Game.Sim;
using HollowLaws.Game.Story;
using HollowLaws.Sim;
using HollowLaws.Sim.Core;
using HollowLaws.Sim.Model;
using HollowLaws.Sim.World;
using UnityEngine;

namespace HollowLaws.Game.Echo
{
    /// <summary>
    /// What you see of the Echo (research/31 §6, P4 greybox; the hero look is P6). Presentation only: it reads the scene
    /// match and its events, never writes them.
    ///   No body by default. A near-black shape shows only when it is on you (chasing or winding up a strike within 8 m:
    ///     the windup must be seen) and, while it knocks at a hatch before coming out, as a darker shape in the opening.
    ///   The hatches of the shafts it uses are panels that rattle through its windup and swing open when it comes out or
    ///     goes in; the stuck lift car shudders as it climbs past; the bulbs on its floor near it flicker.
    ///   The imitation: a Warden-shaped copy of the worn teammate (their crew colour and name) walking where the sim's
    ///     replay of their recorded movement puts it, with no torch beam (the tell); solo, a copy of you.
    ///   The story's own stand-in for the Echo (StoryActors' dark capsule, P3) is hidden: this replaces it.
    /// </summary>
    public sealed class EchoView : MonoBehaviour
    {
        public StoryStage stage;

        private Transform _shadow, _copy;
        private TextMesh _copyTag;
        private string _copyOf;
        private float _rise;
        private Material _black, _hatchMat, _bulbOff;
        private readonly Dictionary<string, Transform> _hatches = new Dictionary<string, Transform>();
        private readonly Dictionary<string, float> _hatchOpenUntil = new Dictionary<string, float>();
        private readonly List<Renderer> _bulbs = new List<Renderer>();
        private readonly Dictionary<Renderer, Material> _bulbOn = new Dictionary<Renderer, Material>();
        private float _nextBulbScan, _rattleUntil;
        private Transform _liftCar;
        private Quaternion _liftRot;
        private bool _placeholderHidden;
        /// <summary>For tests and the device check.</summary>
        public bool ShadowShown => _shadow != null && _shadow.gameObject.activeSelf;
        public bool CopyShown => _copy != null && _copy.gameObject.activeSelf;
        public int Hatches => _hatches.Count;
        public int Flickering { get; private set; }

        private void Start()
        {
            _black = EchoKit.Mat(new Color(0.008f, 0.008f, 0.01f), 0f, 0.05f);
            _hatchMat = EchoKit.Mat(new Color(0.3f, 0.33f, 0.28f), 0f, 0.35f);
            _bulbOff = EchoKit.Mat(new Color(0.05f, 0.05f, 0.05f));
            _shadow = BuildShadow();
            BuildHatches();
            if (stage != null) stage.EventRaised += OnEvent;
        }

        private void OnDestroy()
        {
            if (stage != null) stage.EventRaised -= OnEvent;
            RestoreBulbs();
        }

        // ---------------------------------------------------------------- build

        private Transform BuildShadow()
        {
            var root = new GameObject("EchoShadow").transform;
            root.SetParent(transform, false);
            EchoKit.Part(PrimitiveType.Capsule, root, new Vector3(0, 1.0f, 0), new Vector3(0.42f, 0.95f, 0.3f), _black, "Body");
            EchoKit.Part(PrimitiveType.Sphere, root, new Vector3(0.02f, 1.88f, 0.03f), new Vector3(0.24f, 0.3f, 0.26f), _black, "Head");
            // arms hanging a little too long
            EchoKit.Part(PrimitiveType.Capsule, root, new Vector3(-0.3f, 0.95f, 0.02f), new Vector3(0.1f, 0.55f, 0.1f), _black, "ArmL");
            EchoKit.Part(PrimitiveType.Capsule, root, new Vector3(0.3f, 0.95f, 0.02f), new Vector3(0.1f, 0.55f, 0.1f), _black, "ArmR");
            root.gameObject.SetActive(false);
            return root;
        }

        /// <summary>A panel over each opening it may use in a room (the baked hatch behind it is the dark hole).</summary>
        private void BuildHatches()
        {
            var m = stage.Match?.Tomorrow;
            if (m == null) return;
            foreach (var link in m.Map.Links)
                foreach (var n in link.Nodes)
                {
                    if (!n.Def.Openable || !n.Allows(Walker.Echo)) continue;
                    if (link.Kind == "lift") continue;                                         // the lift's gates are P2's LiftView
                    var r = n.Room;
                    var p = n.Pos;
                    var inward = EchoKit.Inward(p.X, p.Y, r.X, r.Y, r.W, r.D);
                    float size = link.Kind == "dumbwaiter" ? 0.6f : link.Kind == "chute" ? 0.45f : 0.8f;
                    float hgt = link.Kind == "cavity" ? 1.2f : size;
                    float centre = link.Kind == "cavity" ? 0.8f : HatchHeight(m.Map, r, p) + 0.9f;
                    var hinge = new GameObject("Hatch_" + n.Id).transform;
                    hinge.SetParent(transform, false);
                    hinge.position = new Vector3(p.X, r.Floor * stage.Storey + centre + hgt / 2f, p.Y) + inward * 0.13f;
                    hinge.rotation = Quaternion.LookRotation(inward, Vector3.up);
                    EchoKit.Part(PrimitiveType.Cube, hinge, new Vector3(0, -hgt / 2f, 0), new Vector3(size, hgt, 0.03f), _hatchMat, "Panel");
                    EchoKit.Part(PrimitiveType.Cube, hinge, new Vector3(0, -hgt * 0.8f, 0.03f), new Vector3(0.08f, 0.03f, 0.03f), _black, "Pull");
                    _hatches[n.Id] = hinge;
                }
        }

        /// <summary>A hatch on the stair wall sits a step above the flight beside it (as the greybox builder puts it).</summary>
        private static float HatchHeight(WorldMap map, Room room, Vec2 p)
        {
            if (room.Def.Kind != "stairs" || room.Floor == 0) return 0f;
            foreach (var f in map.Def.Flights)
            {
                if (f.Floor != room.Floor - 1 || f.Climbs != "south") continue;
                if (p.Y < f.Box[1] || p.Y > f.Box[3]) return 0f;
                return -(f.To - f.From) * (p.Y - f.Box[1]) / (f.Box[3] - f.Box[1]);
            }
            return 0f;
        }

        private Transform BuildCopy(string playerId)
        {
            var m = stage.Match.Tomorrow;
            var p = m.PlayerById(playerId);
            int index = p != null ? p.Index : 0;
            var mat = EchoKit.Mat(CrewColors.Of(index));
            var root = new GameObject("EchoCopy_" + playerId).transform;
            root.SetParent(transform, false);
            EchoKit.Part(PrimitiveType.Capsule, root, new Vector3(0, 0.89f, 0), new Vector3(0.5f, 0.89f, 0.4f), mat, "Body");
            EchoKit.Part(PrimitiveType.Cube, root, new Vector3(0, 1.53f, 0.22f), new Vector3(0.18f, 0.08f, 0.2f), EchoKit.Mat(CrewColors.Of(index) * 0.5f), "Nose");
            _copyTag = EchoKit.Tag(root, NameOf(playerId), 2.08f);
            // no torch beam: the real Warden carries a lit torch; the copy's hand is empty
            root.gameObject.SetActive(false);
            return root;
        }

        private string NameOf(string id)
        {
            if (id == stage.LocalId) return "YOU";
            var net = stage.Net;
            if (net != null) foreach (var s in net.Slots) if (s.PlayerId == id) return s.Name;
            return id;
        }

        // ---------------------------------------------------------------- events

        private void OnEvent(SimEvent e)
        {
            switch (e.Kind)
            {
                case "echo_enter":
                case "echo_emerge":
                    var node = Node(e.Detail);
                    if (node != null) _hatchOpenUntil[node] = Time.time + 1.6f;
                    break;
                case "lift_rattle":
                    _rattleUntil = Time.time + 1.5f;
                    break;
                case "imitation_start":
                    if (_copy != null && _copyOf != e.Actor) { Destroy(_copy.gameObject); _copy = null; }
                    _copyOf = e.Actor;
                    if (_copy == null) _copy = BuildCopy(e.Actor);
                    break;
            }
        }

        private static string Node(string detail)
        {
            if (string.IsNullOrEmpty(detail)) return null;
            var p = detail.Split(' ');
            return p.Length >= 2 ? p[1] : null;
        }

        // ---------------------------------------------------------------- frame

        private void LateUpdate()
        {
            var sm = stage != null ? stage.Match : null;
            var m = sm?.Tomorrow;
            if (m == null) { if (_shadow != null) _shadow.gameObject.SetActive(false); return; }
            HidePlaceholder();
            var e = m.Entity;
            var me = stage.player.position;
            var at = stage.ToUnity(e.Pos);
            float dist = Vector3.Distance(at, me);

            // the shape: on you (chase, a windup) within 8 m, or a darker shape in the hatch it is knocking at
            bool knocking = e.InStructure && e.EmergeAtTick >= 0;
            bool onYou = !e.InStructure && (e.State == EntityState.Chase || e.State == EntityState.Attack) && dist < 8f;
            bool show = (onYou || knocking) && e.State != EntityState.Imitate && e.State != EntityState.Dormant;
            if (show != _shadow.gameObject.activeSelf) { _shadow.gameObject.SetActive(show); _rise = 0f; }
            if (show)
            {
                _rise = Mathf.Min(1f, _rise + Time.deltaTime * 2.5f);
                var pos = at;
                float yaw = SimSpace.FacingToYaw(e.Facing);
                if (knocking)
                {
                    // behind the hatch, in the opening: you see only that the dark has a shape
                    var edge = m.Map.EdgeAt(e.ShaftEdge);
                    if (edge != null)
                    {
                        var r = edge.To.Room;
                        var inward = EchoKit.Inward(edge.To.Pos.X, edge.To.Pos.Y, r.X, r.Y, r.W, r.D);
                        pos = stage.ToUnity(edge.To.Pos) - inward * 0.35f + Vector3.down * 0.6f;
                        yaw = Quaternion.LookRotation(inward).eulerAngles.y;
                    }
                }
                _shadow.position = Vector3.Lerp(_shadow.position, pos, _rise >= 1f ? 0.5f : 1f);
                _shadow.rotation = Quaternion.Euler(0, yaw, 0);
                float s = Mathf.Lerp(0.85f, 1f, _rise) * (e.State == EntityState.Attack ? 1f + 0.03f * Mathf.Sin(Time.time * 40f) : 1f);
                _shadow.localScale = new Vector3(1f, s, 1f);
            }

            AnimateHatches(m);
            Copy(m);
            Lift();
            Bulbs(m, at, e);
        }

        private void HidePlaceholder()
        {
            if (_placeholderHidden && Time.frameCount % 60 != 0) return;
            var p = transform.Find("Echo");                        // StoryActors' stand-in (P3), parented to the stage
            if (p == null) return;
            foreach (var r in p.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
            _placeholderHidden = true;
        }

        private void AnimateHatches(Match m)
        {
            var e = m.Entity;
            string knockAt = null;
            if (e.InStructure && e.EmergeAtTick >= 0) knockAt = m.Map.EdgeAt(e.ShaftEdge)?.To.Id;
            foreach (var kv in _hatches)
            {
                float angle = 0f;
                if (_hatchOpenUntil.TryGetValue(kv.Key, out var until) && Time.time < until) angle = 70f * Mathf.Clamp01((until - Time.time) * 2f);
                else if (kv.Key == knockAt) angle = 4f + 4f * Mathf.Abs(Mathf.Sin(Time.time * 22f));       // rattling in its frame
                kv.Value.localRotation = Quaternion.Euler(-angle, 0, 0);
            }
        }

        private void Copy(Match m)
        {
            if (_copy == null) return;
            var e = m.Entity;
            bool show = e.State == EntityState.Imitate && e.ImitatingId == _copyOf;
            if (show != _copy.gameObject.activeSelf) _copy.gameObject.SetActive(show);
            if (!show) return;
            var target = stage.ToUnity(e.Pos);
            _copy.position = (_copy.position - target).sqrMagnitude > 4f ? target : Vector3.Lerp(_copy.position, target, 0.35f);
            _copy.rotation = Quaternion.Slerp(_copy.rotation, Quaternion.Euler(0, SimSpace.FacingToYaw(e.Facing), 0), 0.3f);
            if (_copyTag != null && Camera.main != null)
            {
                var cam = Camera.main.transform;
                _copyTag.transform.rotation = Quaternion.LookRotation(_copyTag.transform.position - cam.position, Vector3.up);
                // the tag stutters now and then (the copy is not quite them)
                _copyTag.color = new Color(1f, 0.92f, 0.78f, Mathf.PerlinNoise(Time.time * 3f, 0.7f) > 0.8f ? 0.2f : 0.9f);
            }
        }

        private void Lift()
        {
            if (_liftCar == null)
            {
                var lv = FindAnyObjectByType<LiftView>();
                if (lv == null || lv.car == null) return;
                _liftCar = lv.car;
                _liftRot = _liftCar.localRotation;
            }
            if (Time.time < _rattleUntil)
                _liftCar.localRotation = _liftRot * Quaternion.Euler(Random.Range(-0.8f, 0.8f), 0, Random.Range(-0.8f, 0.8f));
            else _liftCar.localRotation = _liftRot;
        }

        /// <summary>The bulbs on its floor near it flicker (their lamps are baked: the bulb goes dark for a frame or two).</summary>
        private void Bulbs(Match m, Vector3 at, Entity e)
        {
            if (Time.time >= _nextBulbScan)
            {
                _nextBulbScan = Time.time + 3f;
                RestoreBulbs();
                _bulbs.Clear();
                foreach (var r in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
                    if (r.name == "Bulb") _bulbs.Add(r);
            }
            bool near = !e.InStructure && e.State != EntityState.Dormant;
            int n = 0;
            foreach (var r in _bulbs)
            {
                if (r == null) continue;
                bool close = near && Mathf.Abs(r.transform.position.y - at.y) < stage.Storey * 0.9f
                             && (r.transform.position - at).sqrMagnitude < 9f * 9f;
                bool off = close && Mathf.PerlinNoise(Time.time * 9f, r.transform.position.x) > 0.55f;
                if (off)
                {
                    if (!_bulbOn.ContainsKey(r)) _bulbOn[r] = r.sharedMaterial;
                    r.sharedMaterial = _bulbOff;
                    n++;
                }
                else if (_bulbOn.TryGetValue(r, out var on)) { r.sharedMaterial = on; _bulbOn.Remove(r); }
            }
            Flickering = n;
        }

        private void RestoreBulbs()
        {
            foreach (var kv in _bulbOn) if (kv.Key != null) kv.Key.sharedMaterial = kv.Value;
            _bulbOn.Clear();
        }
    }
}
