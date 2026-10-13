using HollowLaws.Game.Sim;
using HollowLaws.Sim.Model;
using UnityEngine;

namespace HollowLaws.Game.Audio
{
    /// <summary>
    /// The Matron's sound, all driven by what the sim says she is doing (data/bodies/matron.yaml tells):
    /// heel clicks per stride, starched rustle with speed, breathing that quickens in a chase, whispers now and then,
    /// a gurney squeak far off (her far tell), a sting the moment she starts chasing, the windup cry timed to the sim's
    /// windup, the hit, and a tension music layer that swells while she chases and dies away after.
    /// </summary>
    public sealed class MatronAudio : MonoBehaviour
    {
        public SimRunner runner;
        public AudioSource voice, steps, loops;            // 3D sources on her
        public AudioSource sting;                          // 2D: stings and the hit are for the player
        public AudioSource music;                          // 2D: the chase layer
        public AudioClip[] heels = new AudioClip[0];
        public AudioClip[] whispers = new AudioClip[0];
        public AudioClip rustle, breath, gurney, spotted, windup, hit, chase;

        private Vector3 _last;
        private float _travelled, _nextWhisper = 10f, _nextGurney = 25f;
        private EntityState _shownState = EntityState.Dormant;
        private AudioSource _rustleSrc;

        private void Start()
        {
            _last = transform.position;
            _rustleSrc = gameObject.AddComponent<AudioSource>();
            Spatial(_rustleSrc, 1f, 12f);
            _rustleSrc.clip = rustle;
            _rustleSrc.loop = true;
            _rustleSrc.volume = 0f;
            _rustleSrc.Play();
            loops.clip = breath;
            loops.loop = true;
            loops.Play();
            if (music != null && chase != null)
            {
                music.clip = chase;
                music.loop = true;
                music.volume = 0f;
                music.Play();
            }
            if (runner != null) runner.EventRaised += OnSimEvent;
        }

        private void OnDestroy()
        {
            if (runner != null) runner.EventRaised -= OnSimEvent;
        }

        public static void Spatial(AudioSource s, float min, float max)
        {
            s.spatialBlend = 1f;
            s.rolloffMode = AudioRolloffMode.Logarithmic;
            s.minDistance = min;
            s.maxDistance = max;
            s.dopplerLevel = 0f;
            s.playOnAwake = false;
        }

        private void Update()
        {
            var m = runner != null ? runner.Match : null;
            if (m == null) return;
            var state = m.Entity.State;
            if (HollowLaws.Game.Player.CaughtView.Holding)
            {
                loops.volume = 0f; _rustleSrc.volume = 0f;
                if (music != null) music.volume = 0f;
                return;
            }
            bool chasing = state == EntityState.Chase;
            bool dormant = state == EntityState.Dormant;

            // heels: one click per stride she actually covers
            var p = transform.position;
            float step = new Vector2(p.x - _last.x, p.z - _last.z).magnitude;
            _last = p;
            float speed = step / Mathf.Max(Time.deltaTime, 1e-4f);
            if (step < 1f) _travelled += step;
            float stride = chasing ? 1.25f : 0.9f;
            if (_travelled >= stride && heels.Length > 0)
            {
                _travelled = 0f;
                steps.pitch = Random.Range(0.95f, 1.05f);
                steps.PlayOneShot(heels[Random.Range(0, heels.Length)], chasing ? 1f : 0.85f);
            }
            _rustleSrc.volume = Mathf.MoveTowards(_rustleSrc.volume, Mathf.Clamp01(speed / 3f) * 0.8f, Time.deltaTime * 2f);
            loops.volume = Mathf.MoveTowards(loops.volume, dormant ? 0f : chasing ? 1f : 0.6f, Time.deltaTime);
            loops.pitch = Mathf.MoveTowards(loops.pitch, chasing ? 1.35f : 1f, Time.deltaTime * 0.5f);

            // whispers when she is near but not chasing; the gurney far off, now and then
            float now = Time.time;
            if (!dormant && !chasing && now >= _nextWhisper && whispers.Length > 0)
            {
                _nextWhisper = now + Random.Range(9f, 22f);
                voice.PlayOneShot(whispers[Random.Range(0, whispers.Length)], 1f);
            }
            if (!dormant && !chasing && now >= _nextGurney && gurney != null)
            {
                _nextGurney = now + Random.Range(28f, 50f);
                voice.PlayOneShot(gurney, 1f);
            }

            // the moment she starts chasing
            if (chasing && _shownState != EntityState.Chase && spotted != null) sting.PlayOneShot(spotted, 1f);
            _shownState = state;

            // the chase layer: in fast, out slowly so the silence after feels earned
            if (music != null) music.volume = Mathf.MoveTowards(music.volume, chasing ? 0.85f : 0f, Time.deltaTime * (chasing ? 1.5f : 0.25f));
        }

        private void OnSimEvent(SimEvent e)
        {
            if (e.Actor != "entity") return;
            // the windup and the hit on the local player are CaughtView's (research/30: silence and her inhale, not a riser);
            // these clips are kept for teammates' captures seen from outside (co-op, later)
            if (e.Kind == "attack_hit" && hit != null && runner != null && e.Detail != null && !e.Detail.EndsWith(" " + runner.LocalPlayerId))
                sting.PlayOneShot(hit, 0.8f);
        }
    }
}
