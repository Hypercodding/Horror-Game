using System.Collections;
using System.Linq;
using HollowLaws.Game.Player;
using HollowLaws.Game.Sim;
using HollowLaws.Sim;
using HollowLaws.Sim.Model;
using UnityEngine;

namespace HollowLaws.Game.Presentation
{
    /// <summary>
    /// The scare director's incidents, made real (research/29). The sim decides when, where and what (Director.TryIncident,
    /// chosen without looking at her) and applies the consequence (she may hear it; a light dies; your radio gives you
    /// away). This stages it: sound first, 0-400 ms late; a physical event you can see (a gurney careering out of a
    /// doorway, a door slammed, files bursting out of a drawer, a bulb exploding into sparks); a short shake and one strong
    /// pulse for impacts near you. Never her body: incidents are the building, not her (CLAUDE.md rule 4).
    /// Omens (the director's quieter cards) get small far-off sounds.
    /// </summary>
    public sealed class IncidentView : MonoBehaviour
    {
        public SimRunner runner;
        public Transform player;
        public Transform cameraRig;
        [Header("Things that move")]
        public GameObject gurney;
        public GameObject[] papers = new GameObject[0];
        public Material sparkMaterial;
        [Header("Sound")]
        public AudioClip gurneyCrash, doorSlam, drawerBurst, paShriek, bulbBurst, fuseBlows, radioStatic, farDoor, farWhisper;

        private AudioSource _world, _near;

        private void Start()
        {
            _world = new GameObject("IncidentSound").AddComponent<AudioSource>();
            _world.transform.SetParent(transform, false);
            HollowLaws.Game.Audio.MatronAudio.Spatial(_world, 3f, 45f);
            _near = gameObject.AddComponent<AudioSource>();
            _near.spatialBlend = 0f;
            _near.playOnAwake = false;
            if (runner != null) runner.EventRaised += OnEvent;
            if (HollowLaws.Game.Perf.LaunchOptions.Has("-incidenttest")) StartCoroutine(TestAll());
        }

        /// <summary>Test only (-incidenttest): fires every incident in turn next to the player (as the sim would, with
        /// its consequence for lights) and saves a screenshot of each to the app's files folder.</summary>
        private IEnumerator TestAll()
        {
            yield return new WaitForSeconds(4f);
            var m = runner.Match;
            runner.Queue(x => x.PlayerById(runner.LocalPlayerId).Invulnerable = true);
            var here = m.RoomOf(m.PlayerById(runner.LocalPlayerId).Pos);
            var next = here.Doors.Where(d => !d.Backstage).Select(d => d.Other(here)).FirstOrDefault() ?? here;
            int n = 0;
            foreach (var pres in new[] { "scare.gurney_crash", "scare.door_slam", "scare.drawer_bursts", "scare.pa_shriek", "scare.bulb_burst", "scare.fuse_blows", "scare.radio_static" })
            {
                var room = pres == "scare.gurney_crash" ? next : here;
                if (pres == "scare.bulb_burst" || pres == "scare.fuse_blows") { string id = room.Id; runner.Queue(x => x.World.LightsOff.Add(id)); }
                Debug.Log("[IncidentTest] " + pres + " in " + room.Id);
                StartCoroutine(Incident(m, pres, room));
                yield return new WaitForSeconds(0.75f);
                ScreenCapture.CaptureScreenshot($"incident_{++n:00}_{pres.Replace("scare.", "")}.png");
                yield return new WaitForSeconds(3.5f);
                if (pres == "scare.bulb_burst") { string id = room.Id; runner.Queue(x => x.World.LightsOff.Remove(id)); }
            }
            Debug.Log("[IncidentTest] done");
        }

        /// <summary>Tests: stage an incident in a room now (as the sim's event would).</summary>
        public void Stage(string presentation, string roomId)
        {
            var m = runner.Match;
            if (m.Map.TryRoom(roomId, out var room)) StartCoroutine(Incident(m, presentation, room));
        }

        private void OnDestroy()
        {
            if (runner != null) runner.EventRaised -= OnEvent;
        }

        private void OnEvent(SimEvent e)
        {
            var m = runner.Match;
            if (e.Kind == "incident" && e.Detail != null)
            {
                var parts = e.Detail.Split(' ');
                if (parts.Length >= 3 && m.Map.TryRoom(parts[1], out var room)) StartCoroutine(Incident(m, parts[2], room));
            }
            else if (e.Kind == "director_event" && e.Detail != null) Omen(m, e.Detail);
        }

        // ---------------------------------------------------------------- incidents

        private IEnumerator Incident(Match m, string presentation, HollowLaws.Sim.World.Room room)
        {
            yield return new WaitForSeconds(Random.Range(0f, 0.4f));          // never on the beat
            var me = m.PlayerById(runner.LocalPlayerId);
            var myRoom = me != null ? m.RoomOf(me.Pos) : room;
            Vector3 centre = SimSpace.ToUnity(room.Center) + Vector3.up * 1.2f;
            // the doorway between where you are and where it happens (or the room itself)
            var door = room == myRoom ? null : room.Doors.FirstOrDefault(d => !d.Backstage && d.Other(room) == myRoom);
            Vector3 doorway = door != null ? SimSpace.ToUnity(new HollowLaws.Sim.Core.Vec2(door.Def.Pos[0], door.Def.Pos[1], myRoom.Floor)) : centre;
            switch (presentation)
            {
                case "scare.gurney_crash": GurneyCrash(room, door != null, doorway); break;
                case "scare.door_slam": DoorSlam(room, myRoom); break;
                case "scare.drawer_bursts": DrawerBurst(room); break;
                case "scare.pa_shriek": Play(paShriek, centre, 1f, 8f); Haptics.Buzz(0.5f); break;
                case "scare.bulb_burst": BulbBurst(room); break;
                case "scare.fuse_blows": FuseBlows(room); break;
                case "scare.radio_static": _near.PlayOneShot(radioStatic, 1f); Haptics.Buzz(0.35f); break;
            }
        }

        private void Play(AudioClip clip, Vector3 at, float volume = 1f, float minDistance = 3f)
        {
            if (clip == null) return;
            var src = Instantiate(_world, at, Quaternion.identity, transform);
            src.minDistance = minDistance;
            src.PlayOneShot(clip, volume);
            Destroy(src.gameObject, clip.length + 0.5f);
        }

        private void Impact(Vector3 at)
        {
            if (player == null) return;
            float d = Vector3.Distance(player.position, at);
            if (d > 12f) return;
            Haptics.Heavy();
            if (cameraRig != null) StartCoroutine(Shake(Mathf.Lerp(2.5f, 0.6f, d / 12f)));
        }

        private IEnumerator Shake(float degrees)
        {
            var rest = cameraRig.localRotation;
            for (float t = 0; t < 0.3f; t += Time.deltaTime)
            {
                float k = (1f - t / 0.3f) * degrees;
                cameraRig.localRotation = rest * Quaternion.Euler(Random.Range(-k, k), Random.Range(-k, k), 0f);
                yield return null;
            }
            cameraRig.localRotation = rest;
        }

        /// <summary>A gurney careers out of the doorway into your room and smashes into the far wall (or across the room).</summary>
        private void GurneyCrash(HollowLaws.Sim.World.Room room, bool throughDoor, Vector3 doorway)
        {
            // a shut door in the way is thrown open by the gurney a moment before it comes through
            var shut = DoorView.All.Where(d => !d.IsOpen && Vector3.Distance(new Vector3(d.Centre.x, doorway.y, d.Centre.z), doorway) < 1.2f).FirstOrDefault();
            if (shut != null && throughDoor) shut.Burst();
            Vector3 from, dir;
            if (throughDoor)
            {
                dir = player.position - doorway; dir.y = 0f; dir.Normalize();
                from = doorway - dir * 1.4f;
            }
            else
            {
                var side = Vector3.Cross(Vector3.up, player.forward).normalized * (Random.value < 0.5f ? 1f : -1f);
                from = player.position + player.forward * 3.5f - side * 2.5f;
                dir = side;
            }
            from.y = SimSpace.ToUnity(room.Center).y;
            if (gurney != null)
            {
                var g = Instantiate(gurney, from, Quaternion.LookRotation(dir) * Quaternion.Euler(0, 90f, 0));
                foreach (var c in g.GetComponentsInChildren<Collider>()) Destroy(c);
                var box = g.AddComponent<BoxCollider>();
                box.center = new Vector3(0, 0.5f, 0); box.size = new Vector3(1.9f, 1.0f, 0.75f);
                var rb = g.AddComponent<Rigidbody>();
                rb.mass = 60f;
                rb.linearVelocity = dir * 6.5f;
                rb.angularVelocity = new Vector3(0, Random.Range(-1.5f, 1.5f), 0);
                // owner 2026-10-15: "sudden table appears in the door and I can't get out of the room". The gurney kept its
                // collider for good and could come to rest in a doorway. It is the building's scare, not a wall: it never
                // pushes or stops a Warden, and once it settles it is scenery (no collider), gone if it ended in a doorway.
                NeverBlocks(box);
                StartCoroutine(Settle(g, rb, box));
            }
            Play(gurneyCrash, from + dir * 2.5f, 1f, 6f);
            Impact(from + dir * 2.5f);
        }

        /// <summary>A thing the building throws never collides with the player's body (it can bounce off walls only).</summary>
        private void NeverBlocks(Collider c)
        {
            if (c == null || player == null) return;
            foreach (var body in player.GetComponentsInChildren<Collider>()) Physics.IgnoreCollision(c, body, true);
        }

        /// <summary>Once it stops: scenery without a collider; if it came to rest in or by a doorway, it is taken away.</summary>
        private System.Collections.IEnumerator Settle(GameObject g, Rigidbody rb, Collider box)
        {
            yield return new WaitForSeconds(3.5f);
            if (g == null) yield break;
            if (rb != null) Destroy(rb);
            if (box != null) Destroy(box);
            if (InADoorway(g.transform.position))
            {
                // slide it out of sight quickly (it was a sound and a shape in the dark; nobody watches it vanish)
                var from = g.transform.position;
                for (float t = 0; t < 0.6f && g != null; t += Time.deltaTime)
                {
                    g.transform.position = from + Vector3.down * (t / 0.6f) * 1.2f;
                    yield return null;
                }
                if (g != null) Destroy(g);
            }
        }

        /// <summary>Within 1.6 m (on the ground plan) of any doorway's centre on this level.</summary>
        public static bool InADoorway(Vector3 at)
        {
            foreach (var d in DoorView.All)
            {
                var c = d.Centre;
                if (Mathf.Abs(c.y - 1.1f - at.y) < 2f && new Vector2(c.x - at.x, c.z - at.z).magnitude < 1.6f) return true;
            }
            var runner = FindAnyObjectByType<SimRunner>();
            var m = runner != null ? runner.Match : null;
            if (m == null) return false;
            var sim = SimSpace.ToSim(at);
            foreach (var door in m.Map.Doors)
            {
                if (door.Backstage) continue;
                if (door.A.Floor != sim.Floor && door.B.Floor != sim.Floor) continue;
                if (HollowLaws.Sim.Core.Vec2.Distance(new HollowLaws.Sim.Core.Vec2(door.Def.Pos[0], door.Def.Pos[1], sim.Floor), sim) < 1.6f) return true;
            }
            return false;
        }

        /// <summary>The door nearest you in that room slams; if it is already shut, it bangs in its frame as if struck.</summary>
        private void DoorSlam(HollowLaws.Sim.World.Room room, HollowLaws.Sim.World.Room myRoom)
        {
            var centre = SimSpace.ToUnity(room.Center);
            var door = DoorView.All.OrderBy(d => Vector3.Distance(d.Centre, player.position) + Vector3.Distance(d.Centre, centre) * 0.5f).FirstOrDefault();
            if (door == null) { Play(doorSlam, centre); return; }
            door.Slam();
            Play(doorSlam, door.Centre, 1f, 5f);
            Impact(door.Centre);
        }

        /// <summary>Files burst out of a drawer at the room's wall nearest you and spill across the floor.</summary>
        private void DrawerBurst(HollowLaws.Sim.World.Room room)
        {
            var c = SimSpace.ToUnity(room.Center);
            var toMe = player.position - c; toMe.y = 0f;
            var wall = c - toMe.normalized * Mathf.Min(room.W, room.D) * 0.4f + Vector3.up * 1.1f;
            for (int i = 0; i < 5 && papers.Length > 0; i++)
            {
                var p = Instantiate(papers[i % papers.Length], wall + Random.insideUnitSphere * 0.2f, Random.rotation);
                foreach (var col in p.GetComponentsInChildren<Collider>()) Destroy(col);
                var paperBox = p.AddComponent<BoxCollider>();
                NeverBlocks(paperBox);
                Destroy(paperBox, 5f);
                var rb = p.AddComponent<Rigidbody>();
                rb.mass = 0.4f;
                rb.linearVelocity = (toMe.normalized * Random.Range(2.5f, 4f) + Vector3.up * Random.Range(0.5f, 2f) + Random.insideUnitSphere);
                rb.angularVelocity = Random.insideUnitSphere * 8f;
                Destroy(rb, 5f);
            }
            Play(drawerBurst, wall, 1f, 4f);
            Impact(wall);
        }

        private void BulbBurst(HollowLaws.Sim.World.Room room)
        {
            var lights = RoomLights.For(room.Id);
            var at = lights != null ? lights.BulbPosition : SimSpace.ToUnity(room.Center) + Vector3.up * 2.6f;
            if (lights != null) StartCoroutine(lights.Burst());
            Sparks(at, 60, new Color(1f, 0.9f, 0.7f));
            Play(bulbBurst, at, 1f, 4f);
            Impact(at);
        }

        private void FuseBlows(HollowLaws.Sim.World.Room room)
        {
            var fuse = FindObjectsByType<Transform>(FindObjectsSortMode.None).Where(t => t.name.StartsWith("SM_FuseBox"))
                .OrderBy(t => Vector3.Distance(t.position, SimSpace.ToUnity(room.Center))).FirstOrDefault();
            var at = fuse != null && Vector3.Distance(fuse.position, SimSpace.ToUnity(room.Center)) < Mathf.Max(room.W, room.D)
                ? fuse.position + Vector3.up * 0.9f : SimSpace.ToUnity(room.Center) + Vector3.up * 1.5f;
            var lights = RoomLights.For(room.Id);
            if (lights != null) StartCoroutine(lights.Burst());
            Sparks(at, 90, new Color(0.7f, 0.85f, 1f));
            Play(fuseBlows, at, 1f, 4f);
            Impact(at);
        }

        /// <summary>A burst of hot sparks that fall and die (built in code; cheap).</summary>
        private void Sparks(Vector3 at, int count, Color colour)
        {
            var go = new GameObject("Sparks");
            go.transform.position = at;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.duration = 0.3f; main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 1.1f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.012f, 0.03f);
            main.startColor = colour;
            main.gravityModifier = 1.4f;
            main.maxParticles = count;
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.05f;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = sparkMaterial;
            main.startColor = colour * 3f;
            ps.Play();
            Destroy(go, 2f);
        }

        // ---------------------------------------------------------------- omens

        private void Omen(Match m, string card)
        {
            var far = m.Map.Rooms.OrderByDescending(r => Vector3.Distance(SimSpace.ToUnity(r.Center), player.position)).First();
            var at = SimSpace.ToUnity(far.Center) + Vector3.up * 1.5f;
            switch (card)
            {
                case "door_slam": Play(farDoor, at, 1f, 8f); break;
                case "radio_jam": _near.PlayOneShot(radioStatic, 0.35f); break;
                case "distant_omen": Play(farWhisper, at, 1f, 10f); break;
            }
        }
    }
}
