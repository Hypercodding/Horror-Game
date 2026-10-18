using System.Collections.Generic;
using HollowLaws.Sim.Core;
using HollowLaws.Sim.Story;
using UnityEngine;

namespace HollowLaws.Game.Story
{
    /// <summary>
    /// Greybox markers for the mode shell (P3): where each of the case's clues lies in Tomorrow (until P6 dresses the
    /// rooms with the real teacup, tape and hatch), and where each intervention is done in Today (the milk crate, the
    /// hatch). Positions come from the case data (the clue's or the intervention's room); the spot inside the room is a
    /// fixed layout so every phone puts it in the same place. Presentation only.
    /// </summary>
    public sealed class StoryMarkers : MonoBehaviour
    {
        private bool _actsBuilt;
        public StoryStage stage;

        private readonly Dictionary<string, GameObject> _clues = new Dictionary<string, GameObject>();
        private readonly Dictionary<string, GameObject> _acts = new Dictionary<string, GameObject>();
        private Material _clueMat, _actMat;

        /// <summary>A clue's spot: in its room, spread round the centre by its order among the room's clues.</summary>
        public static bool ClueSpot(StoryMatch m, string clueId, out Vec2 at)
        {
            at = default;
            int k = 0, n = 0;
            string room = null;
            foreach (var c in m.Scenario.Def.Clues) if (c.Id == clueId) room = c.Room;
            if (room == null || !m.Map.TryRoom(room, out var r)) return false;
            foreach (var c in m.Scenario.Def.Clues)
            {
                if (c.Room != room) continue;
                if (c.Id == clueId) k = n;
                n++;
            }
            float rad = Mathf.Min(r.W, r.D) * 0.3f;
            float ang = n <= 1 ? 0f : k * Mathf.PI * 2f / n + 0.4f;
            var ctr = r.Center;
            at = new Vec2(ctr.X + (n <= 1 ? 0f : Mathf.Cos(ang) * rad), ctr.Y + (n <= 1 ? 0f : Mathf.Sin(ang) * rad), r.Floor);
            return true;
        }

        /// <summary>Where an "act" intervention is done that is nearest the Warden on its floor (its room, or the nearest of its rooms).</summary>
        public static bool InterventionSpot(StoryMatch m, string interventionId, Vec2 me, out Vec2 at)
        {
            at = default;
            int i = m.Scenario.InterventionIndex(interventionId);
            if (i < 0) return false;
            var iv = m.Scenario.Def.Interventions[i];
            float best = float.MaxValue;
            bool found = false;
            foreach (var roomId in iv.Rooms)
            {
                if (!m.Map.TryRoom(roomId, out var r) || r.Floor != me.Floor) continue;
                var spot = Spot(m, r, iv.Id);
                float d = Vec2.Distance(spot, me);
                if (d < best) { best = d; at = spot; found = true; }
            }
            return found;
        }

        private static Vec2 Spot(StoryMatch m, HollowLaws.Sim.World.Room r, string ivId)
        {
            int k = 0, n = 0;
            foreach (var iv in m.Scenario.Def.Interventions)
            {
                if (iv.Kind != "act" || !iv.Rooms.Contains(r.Id)) continue;
                if (iv.Id == ivId) k = n;
                n++;
            }
            var c = r.Center;
            float step = Mathf.Min(1.1f, r.W / (n + 1));
            return new Vec2(r.X + Mathf.Min(0.6f, r.W * 0.2f) + step * k, c.Y - r.D * 0.25f, r.Floor);
        }

        private void Start()
        {
            _clueMat = StoryActors.Mat(new Color(1f, 0.82f, 0.5f), 2.5f);
            _actMat = StoryActors.Mat(new Color(0.91f, 0.64f, 0.24f), 0.6f);
        }

        private void Update()
        {
            var m = stage != null ? stage.Match : null;
            if (m == null) return;
            if (m.Tomorrow != null)
            {
                foreach (var c in m.Scenario.Def.Clues)
                {
                    if (!_clues.TryGetValue(c.Id, out var go))
                    {
                        if (!ClueSpot(m, c.Id, out var at)) continue;
                        go = Make("Clue_" + c.Id, stage.ToUnity(at), _clueMat, new Vector3(0.22f, 0.04f, 0.3f), 0.85f, PrimitiveType.Cube);
                        _clues[c.Id] = go;
                    }
                    bool show = !m.Progress.Clues.Contains(c.Id);
                    if (go.activeSelf != show) go.SetActive(show);
                }
            }
            else if (!_actsBuilt)
            {
                _actsBuilt = true;                         // the case's acts and rooms never change: build once (audit L1)
                foreach (var iv in m.Scenario.Def.Interventions)
                {
                    if (iv.Kind != "act") continue;
                    foreach (var roomId in iv.Rooms)
                    {
                        string key = iv.Id + "@" + roomId;
                        if (_acts.ContainsKey(key) || !m.Map.TryRoom(roomId, out var r)) continue;
                        _acts[key] = Make("Act_" + key, stage.ToUnity(Spot(m, r, iv.Id)), _actMat, new Vector3(0.55f, 0.004f, 0.55f), 0.012f, PrimitiveType.Cylinder);   // a faint warm pool on the floor, not a post (audit: "orange placeholder blocks")
                    }
                }
            }
        }

        private GameObject Make(string name, Vector3 at, Material mat, Vector3 size, float up, PrimitiveType shape)
        {
            var go = GameObject.CreatePrimitive(shape);
            go.name = name;
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(transform, false);
            go.transform.position = at + Vector3.up * up;
            go.transform.localScale = size;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            go.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }
    }
}
