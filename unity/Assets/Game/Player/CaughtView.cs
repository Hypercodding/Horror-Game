using System.Collections;
using HollowLaws.Game.Audio;
using HollowLaws.Game.Sim;
using HollowLaws.Sim.Model;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace HollowLaws.Game.Player
{
    /// <summary>
    /// The Matron's attack as the player lives it (research/30_CAPTURE_SPEC.md). Owner: the old one was "boring, odd".
    /// Presentation only: the sim decides windup, hit and miss; everything here follows those events.
    ///   windup (aimed at you): the world goes quiet, her wet inhale, your torch stutters, a soft double pulse
    ///   miss:  she slams the wall where you were and hisses; the world comes back
    ///   hit:   a flash, her hand, you are yanked into her; a stare at her hair, breath on your face; the hair gives a
    ///          glimpse of her face, lit by a torch stutter; the scream; a hard cut to black mid-scream; silence and an
    ///          ear ring; a ledger line; the hunt restarts
    /// Variety: stare length is random; four screams, never the last two again; about 1 in 14 is the silent one.
    /// </summary>
    public sealed class CaughtView : MonoBehaviour
    {
        public SimRunner runner;
        public LocalPlayerFeed player;
        public WardenInput input;
        [Tooltip("The player's camera transform (the capture moves it in world space, then puts it back).")]
        public Transform shake;
        public LookTestObjectives objectives;
        public Transform matron;
        public Camera playerCamera;
        public Light torch;
        public Font font;
        public Vector3 spawn = new Vector3(-0.3f, 0.05f, 1.6f);
        [Header("Sound (tools/hl/sfx_pick.py)")]
        public AudioClip inhale, grab, breath, quiet, hiss, slam, tinnitus;
        public AudioClip[] screams = new AudioClip[0];

        /// <summary>True from contact until the restart: her view holds still and keeps her distance rule off.</summary>
        public static bool Holding { get; private set; }
        /// <summary>Raised after the cut and the ledger line when the match does not restart (a real case: CaseEnd shows
        /// what happened).</summary>
        public static event System.Action CaptureFinished;
        [Tooltip("Look test: the hunt restarts after a capture. A real case ends instead (CaseEnd).")]
        public bool restartAfterCapture = true;
        [Tooltip("Her swipe (an injury, not a capture).")]
        public AudioClip swipeHit;
        // arm's length, not a kiss: up close her hair cards and veil break down; in the dark at 0.6-0.75 m she reads as a
        // figure, and the strobe hides the rest (FNAF/Outlast practice: never hold a long, lit look at the monster)
        private const float StareDistance = 0.75f, GlimpseDistance = 0.58f;
        /// <summary>0..1: how far her chin lifts at the glimpse (MatronView applies it).</summary>
        public static float HeadLift { get; private set; }

        private static readonly string[] Ledger =
        {
            "Ward ledger, 2:14 a.m.  Night warden did not finish the round.",
            "Ward ledger, 2:31 a.m.  East corridor lamp out. Warden not found.",
            "Ward ledger, 3:02 a.m.  Matron seen on the ward. No further entries.",
            "Ward ledger, 2:47 a.m.  Someone answered the bell. It was not the warden.",
        };

        private Image _black, _flash;
        private Text _caption;
        private AudioSource _her, _near;
        private bool _busy, _windup;
        private ulong _seed = 1;
        private int _last1 = -1, _last2 = -1;
        private float _torchBase, _vignetteBase, _grainBase, _nearClipBase = 0.05f;
        private Vignette _vignette;
        private ChromaticAberration _chroma;
        private FilmGrain _grain;
        private Coroutine _windupRoutine;

        private void Start()
        {
            var go = new GameObject("CaughtOverlay", typeof(Canvas), typeof(CanvasScaler));
            go.transform.SetParent(transform, false);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 1f;
            _black = Layer(go.transform, "Black", new Color(0, 0, 0, 0));
            _flash = Layer(go.transform, "Flash", new Color(0.92f, 0.9f, 0.86f, 0));
            var cap = new GameObject("Caption", typeof(RectTransform), typeof(Text));
            cap.transform.SetParent(go.transform, false);
            var cr = (RectTransform)cap.transform;
            cr.anchorMin = cr.anchorMax = new Vector2(0.5f, 0.5f);
            cr.sizeDelta = new Vector2(1600, 80);
            _caption = cap.GetComponent<Text>();
            _caption.font = font != null ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _caption.fontSize = 34;
            _caption.alignment = TextAnchor.MiddleCenter;
            _caption.color = new Color(0.78f, 0.74f, 0.66f, 0f);
            _caption.raycastTarget = false;

            // her voice up close (3D, at her head) and the capture's own sounds (2D, right in your ears)
            _her = new GameObject("HerVoice").AddComponent<AudioSource>();
            HollowLaws.Game.Audio.MatronAudio.Spatial(_her, 1.5f, 25f);
            _near = gameObject.AddComponent<AudioSource>();
            _near.spatialBlend = 0f;
            _near.playOnAwake = false;

            if (torch != null) _torchBase = torch.intensity;
            if (playerCamera != null) _nearClipBase = playerCamera.nearClipPlane;
            var volume = FindAnyObjectByType<Volume>();
            if (volume != null)
            {
                var p = volume.profile;
                if (p.TryGet(out _vignette)) _vignetteBase = _vignette.intensity.value;
                if (!p.TryGet(out _chroma)) _chroma = p.Add<ChromaticAberration>(true);
                _chroma.intensity.Override(0f);
                if (p.TryGet(out _grain)) _grainBase = _grain.intensity.value;
            }
            if (input != null) Haptics.Enabled = input.Settings.haptics;
            AudioDuck.Reset();
            if (runner != null) runner.EventRaised += OnSimEvent;
            if (HollowLaws.Game.Perf.LaunchOptions.Has("-capturetest")) StartCoroutine(StageForTest());
        }

        /// <summary>Test only (-capturetest): every 14 s, stand the player 1.4 m in front of her and play the windup and
        /// the capture, so the sequence can be filmed and judged without waiting for a real catch. The sim is untouched.</summary>
        private IEnumerator StageForTest()
        {
            while (true)
            {
                yield return new WaitForSeconds(8f);
                if (_busy || matron == null || player == null) continue;
                var m = matron.position;
                var away = new Vector3(0f, 0f, -1f);                 // towards the corridor's start
                var spot = m + away * 1.4f;
                player.Respawn(spot, 0f);
                yield return new WaitForSeconds(0.6f);
                _windupRoutine = StartCoroutine(Windup());
                yield return new WaitForSeconds(0.9f);
                yield return Taken();
                yield return new WaitForSeconds(6f);
            }
        }


        private static Image Layer(Transform parent, string name, Color c)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var r = (RectTransform)go.transform;
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero;
            var img = go.GetComponent<Image>();
            img.color = c;
            img.raycastTarget = false;
            return img;
        }

        private void OnDestroy()
        {
            if (runner != null) runner.EventRaised -= OnSimEvent;
            Holding = false;
            AudioDuck.Reset();
        }

        private bool IsMe(SimEvent e) => e.Detail != null && runner != null && e.Detail.EndsWith(" " + runner.LocalPlayerId);

        private void OnSimEvent(SimEvent e)
        {
            if (_busy || e.Actor != "entity") return;
            if (e.Kind == "attack_windup" && IsMe(e))
            {
                if (_windupRoutine != null) StopCoroutine(_windupRoutine);
                _windupRoutine = StartCoroutine(Windup());
            }
            else if (e.Kind == "attack_miss" && _windup) StartCoroutine(Missed());
            else if (e.Kind == "attack_hit" && IsMe(e))
            {
                // the capture plays only when the sim actually downed you; any other hit (a swipe, or a grab you were
                // protected from) is a hit you survive
                var me = runner.Match.PlayerById(runner.LocalPlayerId);
                if (me != null && me.Life == LifeState.Downed) StartCoroutine(Taken());
                else { StartCoroutine(Swiped()); StartCoroutine(Stagger()); }
            }
        }

        private Transform Head()
        {
            if (matron == null) return null;
            foreach (var t in matron.GetComponentsInChildren<Transform>()) if (t.name == "head") return t;
            return matron;
        }

        // ---------------------------------------------------------------- windup and miss

        private IEnumerator Windup()
        {
            _windup = true;
            Debug.Log("[Caught] windup");
            AudioDuck.To(0.12f, 0.35f);                    // the world holds its breath
            var head = Head();
            if (head != null) _her.transform.position = head.position;
            if (inhale != null) _her.PlayOneShot(inhale, 1f);
            Haptics.DoublePulse();
            // the torch stutters once, then stays weak
            float[] pattern = { 0.15f, 1f, 0.05f, 0.8f, 0.2f, 0.6f };
            foreach (float k in pattern)
            {
                if (torch != null) torch.intensity = _torchBase * k;
                yield return new WaitForSeconds(0.045f);
            }
            for (float t = 0; t < 0.4f && _windup; t += Time.deltaTime)
            {
                if (_vignette != null) _vignette.intensity.value = Mathf.Lerp(_vignetteBase, _vignetteBase + 0.22f, t / 0.4f);
                yield return null;
            }
        }

        private IEnumerator Missed()
        {
            _windup = false;
            if (_windupRoutine != null) StopCoroutine(_windupRoutine);
            var head = Head();
            if (head != null) _her.transform.position = head.position;
            if (slam != null) _her.PlayOneShot(slam, 1f);
            if (hiss != null) _her.PlayOneShot(hiss, 0.9f);
            Haptics.Tap();
            AudioDuck.To(1f, 0.6f);
            if (torch != null) torch.intensity = _torchBase;
            // a 2-degree flinch away from the impact
            if (shake != null)
            {
                var rest = shake.localRotation;
                for (float t = 0; t < 0.25f; t += Time.deltaTime)
                {
                    shake.localRotation = rest * Quaternion.Euler(0, 0, Mathf.Sin(t / 0.25f * Mathf.PI) * 2f);
                    yield return null;
                }
                shake.localRotation = rest;
            }
            for (float t = 0; t < 0.6f; t += Time.deltaTime)
            {
                if (_vignette != null) _vignette.intensity.value = Mathf.Lerp(_vignette.intensity.value, _vignetteBase, t / 0.6f);
                yield return null;
            }
        }

        // ---------------------------------------------------------------- the capture

        private IEnumerator Taken()
        {
            _busy = true;
            Debug.Log("[Caught] taken");
            _windup = false;
            if (_windupRoutine != null) StopCoroutine(_windupRoutine);
            Holding = true;
            if (input != null) input.enabled = false;
            var controller = player != null ? player.GetComponent<WardenController>() : null;
            if (controller != null) controller.enabled = false;
            var head = Head();
            Vector3 camHomeLocal = shake != null ? shake.localPosition : Vector3.zero;
            Quaternion camHomeRot = shake != null ? shake.localRotation : Quaternion.identity;
            float fov0 = playerCamera != null ? playerCamera.fieldOfView : 60f;
            if (playerCamera != null) playerCamera.nearClipPlane = 0.02f;
            bool silent = Random.value < 0.07f;
            var hud = FindAnyObjectByType<WardenHud>();
            if (hud != null && hud.Canvas != null) hud.Canvas.gameObject.SetActive(false);   // nothing between you and her

            // 0.00 contact: one flash frame, everything cut, her hand closes on you
            AudioDuck.To(0f, 0f);
            _flash.color = new Color(0.92f, 0.9f, 0.86f, 0.85f);
            if (grab != null) _near.PlayOneShot(grab, 1f);
            Haptics.Heavy();
            yield return null;
            _flash.color = new Color(0.92f, 0.9f, 0.86f, 0f);

            // where the stare happens: 40 cm in front of her face, a little below her eyes
            // the head bone sits at the base of the skull: her eyes are about 10 cm above it
            Vector3 face = head != null ? head.position + Vector3.up * 0.1f : shake.position + shake.forward;
            Vector3 toMe = shake != null ? shake.position - face : Vector3.back;
            toMe.y = 0f;
            if (toMe.sqrMagnitude < 1e-4f) toMe = matron != null ? matron.forward : Vector3.back;
            Vector3 starePos = face + toMe.normalized * StareDistance;
            Vector3 fromPos = shake != null ? shake.position : starePos;
            Quaternion fromRot = shake != null ? shake.rotation : Quaternion.identity;
            float roll = Random.value < 0.5f ? 8f : -8f;

            // 0.00-0.35 the yank: pulled into her, not cut; the view forced onto her face with a small overshoot
            for (float t = 0; t < 0.35f; t += Time.deltaTime)
            {
                float k = EaseOutBack(Mathf.Clamp01(t / 0.35f));
                if (shake != null)
                {
                    shake.position = Vector3.LerpUnclamped(fromPos, starePos, k);
                    var look = Quaternion.LookRotation(face - shake.position, Vector3.up) * Quaternion.Euler(0, 0, roll * Mathf.Clamp01(t / 0.2f));
                    shake.rotation = Quaternion.SlerpUnclamped(fromRot, look, k);
                }
                if (playerCamera != null) playerCamera.fieldOfView = Mathf.Lerp(fov0, 38f, Mathf.Clamp01(t / 0.3f));
                if (torch != null) torch.intensity = _torchBase * (0.5f + 0.5f * Random.value);
                yield return null;
            }

            // the stare: her hair a hand's width away, her breath, nothing else
            Vector3 Face() => head != null ? head.position + Vector3.up * 0.1f : face;
            float stare = silent ? 1.6f : Random.Range(0.5f, 1.1f);
            if (breath != null) _near.PlayOneShot(breath, 0.8f);
            float nextPulse = 0f;
            for (float t = 0; t < stare; t += Time.deltaTime)
            {
                float k = t / stare;
                if (shake != null)
                {
                    var jitter = new Vector3(Mathf.PerlinNoise(t * 7f, 0f) - 0.5f, Mathf.PerlinNoise(0f, t * 7f) - 0.5f, 0f) * 0.008f;
                    face = Vector3.Lerp(face, Face(), Time.deltaTime * 8f);
                    starePos = face + toMe.normalized * StareDistance;
                    shake.position = starePos + shake.rotation * jitter;
                    shake.rotation = Quaternion.LookRotation(face - shake.position, Vector3.up) * Quaternion.Euler(0, 0, roll + Mathf.Sin(t * 1.3f) * 3f * k);
                }
                if (_chroma != null) _chroma.intensity.value = 0.6f * k;
                if (_grain != null) _grain.intensity.value = Mathf.Lerp(_grainBase, 0.65f, k);
                if (_vignette != null) _vignette.intensity.value = Mathf.Lerp(_vignetteBase + 0.22f, 0.55f, k);
                // the torch is dying: she is a shape in the dark, lit only by its gasps
                if (torch != null) torch.intensity = _torchBase * (Mathf.PerlinNoise(t * 9f, 3f) > 0.62f ? 0.5f : 0.06f);
                if (t >= nextPulse) { nextPulse = t + 0.7f; Haptics.Pulse(); }
                yield return null;
            }

            // the glimpse: the view drops under the hair and tips up; the torch flares on her face; the scream
            AudioClip scream = silent ? quiet : PickScream();
            if (scream != null) _near.PlayOneShot(scream, 1f);
            Haptics.Buzz(0.45f);
            // the glimpse: pushed in closer, level with her eyes, while the torch flares through the gaps in her hair
            Vector3 under = face + toMe.normalized * GlimpseDistance;
            for (float t = 0; t < 0.36f; t += Time.deltaTime)
            {
                if (shake != null)
                {
                    face = Vector3.Lerp(face, Face(), Time.deltaTime * 8f);
                    under = face + toMe.normalized * GlimpseDistance;
                    shake.position = Vector3.Lerp(starePos, under, Mathf.Clamp01(t / 0.08f)) + Random.insideUnitSphere * 0.012f;
                    shake.rotation = Quaternion.LookRotation(face - shake.position, Vector3.up) * Quaternion.Euler(0, 0, roll);
                }
                // stutter frames: the torch flares and dies, twice
                HeadLift = Mathf.Clamp01(t / 0.07f);   // her head snaps up
                // strobe: her face exists only in three single flashes of the torch, black in between
                bool flare = (t > 0.05f && t < 0.09f) || (t > 0.16f && t < 0.2f) || (t > 0.27f && t < 0.31f);
                if (torch != null) torch.intensity = _torchBase * (flare ? 2.6f : 0f);
                _black.color = new Color(0, 0, 0, flare ? 0f : 0.55f);
                if (playerCamera != null) playerCamera.fieldOfView = 38f - 6f * (t / 0.36f);
                if (_chroma != null) _chroma.intensity.value = 1f;
                yield return null;
            }

            // the cut: black mid-scream, then real silence
            _black.color = Color.black;
            HeadLift = 0f;
            _near.Stop();
            _her.Stop();
            AudioDuck.To(0f, 0f);
            if (torch != null) torch.intensity = _torchBase;
            yield return new WaitForSeconds(0.4f);
            if (tinnitus != null) _near.PlayOneShot(tinnitus, 0.6f);
            yield return new WaitForSeconds(0.4f);

            // aftermath: a ledger line, cold
            _caption.text = Ledger[Random.Range(0, Ledger.Length)];
            for (float t = 0; t < 0.6f; t += Time.deltaTime) { _caption.color = new Color(0.78f, 0.74f, 0.66f, t / 0.6f); yield return null; }
            yield return new WaitForSeconds(1.6f);

            if (!restartAfterCapture)
            {
                var me = runner.Match.PlayerById(runner.LocalPlayerId);
                if (me != null && me.WakeAtTick >= 0)
                {
                    // alone, not the end yet (Granny-style): you come round at the entry, hurt, with a night gone
                    while (me.Life == LifeState.Downed) yield return null;
                    int night = runner.Match.DirectorDef.SoloWakeUps - me.WakeUpsLeft + 1, nights = runner.Match.DirectorDef.SoloWakeUps + 1;
                    _caption.text = me.WakeUpsLeft == 0
                        ? $"You wake up in the ambulance bay. Night {night} of {nights}. She will not let you go again."
                        : $"You wake up in the ambulance bay. Night {night} of {nights}.";
                    if (shake != null) { shake.localPosition = camHomeLocal; shake.localRotation = camHomeRot; }
                    if (playerCamera != null) { playerCamera.fieldOfView = fov0; playerCamera.nearClipPlane = _nearClipBase; }
                    if (_chroma != null) _chroma.intensity.value = 0f;
                    if (_grain != null) _grain.intensity.value = _grainBase;
                    if (_vignette != null) _vignette.intensity.value = _vignetteBase;
                    if (player != null) player.Respawn(SimSpace.ToUnity(me.Pos) + Vector3.up * 0.05f, 90f);
                    yield return new WaitForSeconds(2.2f);
                    if (controller != null) controller.enabled = true;
                    if (input != null) input.enabled = true;
                    Holding = false;
                    if (hud != null && hud.Canvas != null) hud.Canvas.gameObject.SetActive(true);
                    AudioDuck.To(1f, 2.5f);
                    for (float t = 0; t < 2f; t += Time.deltaTime)
                    {
                        _caption.color = new Color(0.78f, 0.74f, 0.66f, 1f - t / 1f);
                        _black.color = new Color(0, 0, 0, 1 - t / 2f);
                        yield return null;
                    }
                    _caption.text = "";
                    _black.color = new Color(0, 0, 0, 0);
                    _busy = false;
                    yield break;
                }
                if (me != null && System.Linq.Enumerable.Any(runner.Match.Players, o => o != me && o.Active))
                {
                    // not alone: you are down, not gone. A teammate can pull you up (Match: 4 s beside you) before you
                    // bleed out; the screen stays dark and red at the edges, a heartbeat, your teammates' voices
                    _caption.text = "You are down. Hold on. Someone is coming.";
                    // on the floor, on your side: the room tilted, her hem leaving
                    if (shake != null) { shake.localPosition = camHomeLocal + Vector3.down * 1.35f; shake.localRotation = camHomeRot * Quaternion.Euler(-8f, 20f, 78f); }
                    if (playerCamera != null) { playerCamera.fieldOfView = fov0; playerCamera.nearClipPlane = _nearClipBase; }
                    for (float t = 0; t < 1.5f; t += Time.deltaTime) { _black.color = new Color(0.12f, 0, 0, 1f - 0.45f * t / 1.5f); yield return null; }
                    // (and if the case ends while you lie there, e.g. the others bound her and got out, the end screen comes)
                    while (me.Life == LifeState.Downed && runner.Match != null && runner.Match.Outcome == HollowLaws.Sim.MatchOutcome.Running)
                    {
                        float left = me.BleedOutTicks * HollowLaws.Sim.Core.SimTime.Dt;
                        _caption.text = me.ReviveProgressTicks > 0 ? "Someone has you. Stay with them." : $"You are down. Hold on. ({Mathf.CeilToInt(left)})";
                        yield return null;
                    }
                    if (me.Life == LifeState.Injured)
                    {
                        _caption.text = "They pulled you up. Move.";
                        if (shake != null) { shake.localPosition = camHomeLocal; shake.localRotation = camHomeRot; }
                        if (_chroma != null) _chroma.intensity.value = 0f;
                        if (_grain != null) _grain.intensity.value = _grainBase;
                        if (_vignette != null) _vignette.intensity.value = _vignetteBase;
                        if (controller != null) controller.enabled = true;
                        if (input != null) input.enabled = true;
                        Holding = false;
                        if (hud != null && hud.Canvas != null) hud.Canvas.gameObject.SetActive(true);
                        AudioDuck.To(1f, 2.0f);
                        for (float t = 0; t < 1.5f; t += Time.deltaTime)
                        {
                            _caption.color = new Color(0.78f, 0.74f, 0.66f, 1f - t / 1.5f);
                            _black.color = new Color(0, 0, 0, 0.55f * (1 - t / 1.5f));
                            yield return null;
                        }
                        _caption.text = "";
                        _black.color = new Color(0, 0, 0, 0);
                        _busy = false;
                        yield break;
                    }
                    _black.color = Color.black;            // bled out: the case is over for you
                }
                Holding = false;
                _caption.text = "";
                CaptureFinished?.Invoke();
                yield break;                           // stay in the dark: the case is over
            }
            // put the world back and start the hunt again
            if (shake != null) { shake.localPosition = camHomeLocal; shake.localRotation = camHomeRot; }
            if (playerCamera != null) { playerCamera.fieldOfView = fov0; playerCamera.nearClipPlane = _nearClipBase; }
            if (_chroma != null) _chroma.intensity.value = 0f;
            if (_grain != null) _grain.intensity.value = _grainBase;
            if (_vignette != null) _vignette.intensity.value = _vignetteBase;
            runner.Restart(++_seed);
            if (objectives != null) objectives.ResetSurvival();
            if (player != null) player.Respawn(spawn, 0f);
            if (controller != null) controller.enabled = true;
            if (input != null) input.enabled = true;
            Holding = false;
            if (hud != null && hud.Canvas != null) hud.Canvas.gameObject.SetActive(true);
            AudioDuck.To(1f, 1.5f);
            for (float t = 0; t < 1.2f; t += Time.deltaTime)
            {
                _caption.color = new Color(0.78f, 0.74f, 0.66f, 1f - t / 0.6f);
                _black.color = new Color(0, 0, 0, 1 - t / 1.2f);
                yield return null;
            }
            _caption.text = "";
            _black.color = new Color(0, 0, 0, 0);
            _busy = false;
        }

        /// <summary>Her swipe: a red flash, the view knocked aside, her hiss, and the world back at once. You are hurt
        /// (the sim's Injured state); the edges of your sight stay red until you are healed.</summary>
        private IEnumerator Swiped()
        {
            _windup = false;
            if (_windupRoutine != null) StopCoroutine(_windupRoutine);
            if (torch != null) torch.intensity = _torchBase;
            AudioDuck.To(1f, 0.3f);
            _flash.color = new Color(0.6f, 0.05f, 0.04f, 0.6f);
            if (swipeHit != null) _near.PlayOneShot(swipeHit, 0.8f);
            if (hiss != null) _her.PlayOneShot(hiss, 1f);
            Haptics.Heavy();
            if (shake != null)
            {
                var rest = shake.localRotation;
                float dir = Random.value < 0.5f ? -1f : 1f;
                for (float t = 0; t < 0.35f; t += Time.deltaTime)
                {
                    float k = Mathf.Sin(Mathf.Clamp01(t / 0.35f) * Mathf.PI);
                    shake.localRotation = rest * Quaternion.Euler(-3f * k, 7f * dir * k, 9f * dir * k);
                    _flash.color = new Color(0.6f, 0.05f, 0.04f, 0.6f * (1f - t / 0.35f));
                    yield return null;
                }
                shake.localRotation = rest;
            }
            _flash.color = new Color(0, 0, 0, 0);
            if (_vignette != null) _vignette.intensity.value = _vignetteBase;
        }

        /// <summary>The stagger the sim applies (StunnedUntilTick): you cannot move until it passes; the view sags.</summary>
        private IEnumerator Stagger()
        {
            var me = runner.Match.PlayerById(runner.LocalPlayerId);
            var controller = player != null ? player.GetComponent<WardenController>() : null;
            if (me == null || controller == null) yield break;
            controller.enabled = false;
            var rest = shake != null ? shake.localPosition : Vector3.zero;
            while (runner.Match != null && runner.Match.Tick < me.StunnedUntilTick)
            {
                if (shake != null) shake.localPosition = Vector3.Lerp(shake.localPosition, rest + Vector3.down * 0.35f, Time.deltaTime * 6f);
                yield return null;
            }
            for (float t = 0; t < 0.4f && shake != null; t += Time.deltaTime) { shake.localPosition = Vector3.Lerp(shake.localPosition, rest, t / 0.4f); yield return null; }
            if (shake != null) shake.localPosition = rest;
            if (!_busy) controller.enabled = true;
        }

        private void Update()
        {
            // hurt: the edges of your sight go red and pulse, until the sim says you are healthy again
            if (_vignette == null || _busy || _windup || runner == null || runner.Match == null) return;
            var me = runner.Match.PlayerById(runner.LocalPlayerId);
            bool hurt = me != null && me.Life == LifeState.Injured;
            var target = hurt ? new Color(0.45f, 0.02f, 0.02f) : Color.black;
            _vignette.color.value = Color.Lerp(_vignette.color.value, target, Time.deltaTime * 3f);
            _vignette.intensity.value = Mathf.Lerp(_vignette.intensity.value, hurt ? _vignetteBase + 0.12f + 0.05f * Mathf.Sin(Time.time * 4f) : _vignetteBase, Time.deltaTime * 3f);
        }

        private AudioClip PickScream()
        {
            if (screams.Length == 0) return null;
            int i, guard = 0;
            do i = Random.Range(0, screams.Length);
            while ((i == _last1 || i == _last2) && screams.Length > 2 && ++guard < 20);
            _last2 = _last1;
            _last1 = i;
            return screams[i];
        }

        private static float EaseOutBack(float x)
        {
            const float c1 = 1.4f, c3 = c1 + 1f;
            return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
        }
    }
}
