using System.Collections.Generic;
using HollowLaws.Game.Story;
using HollowLaws.Sim.Data;
using UnityEngine;

namespace HollowLaws.Game.Audio.Harrow
{
    /// <summary>
    /// Your steps by what is underfoot (data/audio surfaces): terrazzo in the lobby and on the stairs, polished lino in the
    /// corridors and kitchens, parquet in the flats, concrete in the basement and on the roof. It hands the Warden's
    /// FootstepAudio the surface's clips when the room changes (adding one if the stage's player has none); the stride
    /// and the loudness stay FootstepAudio's. Presentation only, nothing per frame but a room check every 0.2 s.
    /// </summary>
    public sealed class HarrowFootsteps : MonoBehaviour
    {
        public StoryStage stage;

        private SoundscapeDef _def;
        private FootstepAudio _feet;
        private readonly Dictionary<string, AudioClip[]> _bySurface = new Dictionary<string, AudioClip[]>();
        private string _room = "";
        private float _next;

        /// <summary>For tests and the device check.</summary>
        public string Surface { get; private set; } = "";
        public FootstepAudio Feet => _feet;

        private void Start()
        {
            var m = stage != null ? stage.Match : null;
            if (m == null || stage.player == null) { enabled = false; return; }
            _def = HarrowSounds.For(m.Map.Def.Id);
            if (_def == null) { enabled = false; return; }
            foreach (var kv in _def.Surfaces.Steps) _bySurface[kv.Key] = HarrowSounds.All(kv.Value);
            _feet = stage.player.GetComponentInChildren<FootstepAudio>();
            if (_feet == null)
            {
                _feet = stage.player.gameObject.AddComponent<FootstepAudio>();          // RequireComponent adds its AudioSource
                _feet.warden = stage.warden;
                var src = _feet.GetComponent<AudioSource>();
                src.playOnAwake = false;
                src.spatialBlend = 0f;
                src.priority = 32;
            }
        }

        private void Update()
        {
            if (Time.time < _next) return;
            _next = Time.time + 0.2f;
            if (!stage.PlayerPos(stage.LocalId, out var p)) return;
            var r = stage.Match.Map.RoomAt(p);
            if (r == null || r.Id == _room) return;                       // a doorway keeps the floor you came from
            _room = r.Id;
            var surface = Soundscape.Surface(_def, r.Id, r.Floor);
            if (surface == Surface) return;
            Surface = surface;
            if (_bySurface.TryGetValue(surface, out var clips) && clips.Length > 0) _feet.steps = clips;
        }
    }
}
