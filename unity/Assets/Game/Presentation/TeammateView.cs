using System.Collections.Generic;
using HollowLaws.Game.Sim;
using HollowLaws.Sim;
using HollowLaws.Sim.Core;
using HollowLaws.Sim.Model;
using UnityEngine;

namespace HollowLaws.Game.Presentation
{
    /// <summary>
    /// The night shift: every AI warden in the sim gets a body with a torch and footsteps. The sim's bots decide
    /// everything (where to search, when to flee, hide, salt a door, pull you up); this only shows them.
    /// Owner QA 2026-10-14 shaped it: no clones (a different body per warden where models exist, otherwise their own
    /// height, cloth tint, gait pace and animation phase), smooth paths and turns (no grid zig-zag, no snapping), the
    /// torch in the hand (on the model's torch socket when it has one), a fallen warden laid out along open floor (never
    /// through a pillar), and torch light only where it can reach you (no glow through walls).
    /// </summary>
    public sealed class TeammateView : MonoBehaviour
    {
        public SimRunner runner;
        public TierLightBudget lightBudget;
        [Tooltip("Warden bodies (rigged prefabs sharing one rig and animator); teammates take them in turn.")]
        public GameObject[] models = new GameObject[0];
        [Tooltip("Single model (older scenes); used when 'models' is empty.")]
        public GameObject model;
        public RuntimeAnimatorController animator;
        public Material standInMaterial;
        [Tooltip("The hand torch they carry (SM_HandTorch); the beam comes out of its lens.")]
        public GameObject torchModel;
        public AudioClip[] steps = new AudioClip[0];

        /// <summary>The night shift's AI names (TeamLooks.BotNames; the radio's voices follow this order).</summary>
        public static readonly string[] Names = HollowLaws.Net.TeamLooks.BotNames;

        private sealed class Mate
        {
            public HollowLaws.Sim.Model.Player P;
            public string Name = "";
            public Transform Body, Visual;
            public Animator Anim;
            public Light Torch;
            public Transform HandTorch, Hand, Fingers, Socket;
            public AudioSource Feet;
            public Vector3 Prev, Cur, Shown, Vel;
            public float PrevYaw, CurYaw, ShownYaw, StepT, Speed, Forward;
            public float Pace = 1f;
            public bool WasDowned;
            public Vector3 DownPos;
            public float DownYaw, TorchOn = 1f, BaseIntensity;
            public bool CanSeeYou = true;
            /// <summary>How the body moves (captured clips, human pacing, turns, gaze); null for a stand-in.</summary>
            public TeammateLocomotion Loco;
            public bool WasBusy;
            public float SlideSeen, MoveSeen;
            public SkinnedMeshRenderer[] Skins = new SkinnedMeshRenderer[0];
        }

        private readonly List<Mate> _mates = new List<Mate>();
        private Match _match;
        private int _lastTick = -1;
        private float _nextLos;
        private static readonly int SpeedId = Animator.StringToHash("Speed");
        /// <summary>Test metric: metres walked sideways (relative to facing) per metre walked, across all teammates.</summary>
        public static float SlideSum, MoveSum;
        public static float SlideRatio => MoveSum > 0.01f ? SlideSum / MoveSum : 0f;
        private static readonly int DownedId = Animator.StringToHash("Downed");
        private static readonly int CrouchId = Animator.StringToHash("Crouch");
        private static readonly int RevivingId = Animator.StringToHash("Reviving");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private static string LocalId => _instance != null && _instance.runner != null ? _instance.runner.LocalPlayerId : "p1";

        /// <summary>The display name of a sim player id: their chosen name online, the AI's name, "You" for the local player.</summary>
        public static string NameOf(Match m, string id)
        {
            if (m == null || id == null || m.PlayerById(id) == null) return "Someone";
            if (id == LocalId) return "You";
            return TeamIdentity.Of(m, id, LocalId).Name;
        }

        /// <summary>The local player's own chosen name (radio lines that address you).</summary>
        public static string LocalName(Match m) => m != null ? TeamIdentity.Of(m, LocalId, LocalId).Name : "";

        /// <summary>Where a teammate's body is drawn (smoothed), for markers and name tags.</summary>
        public static bool TryShownPosition(string id, out Vector3 pos)
        {
            if (_instance != null)
                foreach (var t in _instance._mates)
                    if (t.P.Id == id && t.Body != null && t.Body.gameObject.activeSelf) { pos = t.WasDowned ? t.DownPos : t.Shown; return true; }
            pos = Vector3.zero;
            return false;
        }

        /// <summary>Which way a teammate's body faces (degrees), for tests and capture tools.</summary>
        public static bool TryShownYaw(string id, out float yaw)
        {
            if (_instance != null)
                foreach (var t in _instance._mates)
                    if (t.P.Id == id && t.Body != null && t.Body.gameObject.activeSelf) { yaw = t.ShownYaw; return true; }
            yaw = 0f;
            return false;
        }

        /// <summary>The body's locomotion state as text, for capture tools (allocates: never per frame in play).</summary>
        public static string DebugState(string id)
        {
            if (_instance != null)
                foreach (var t in _instance._mates)
                    if (t.P.Id == id && t.Loco != null) return t.Loco.Describe();
            return "";
        }

        private static TeammateView _instance;
        private void Awake() => _instance = this;

        private void LateUpdate()
        {
            var m = runner != null ? runner.Match : null;
            if (m == null) return;
            int seats = runner.Net != null ? runner.Net.SlotsVersion : 0;
            if (m != _match || m.Players.Count != _builtFor || BotsChanged(m) || seats != _builtSeats) Rebuild(m);   // online: seats come and go
            if (m.Tick != _lastTick)
            {
                foreach (var t in _mates)
                {
                    t.Prev = t.Cur; t.PrevYaw = t.CurYaw;
                    t.Cur = SimSpace.ToUnity(t.P.Pos); t.CurYaw = SimSpace.FacingToYaw(t.P.Facing);
                    if (_lastTick < 0) { t.Prev = t.Cur; t.PrevYaw = t.CurYaw; t.Shown = t.Cur; t.ShownYaw = t.CurYaw; }
                }
                _lastTick = m.Tick;
            }
            if (Time.time >= _nextLos) { _nextLos = Time.time + 0.2f; UpdateSightLines(m); }
            float a = runner.Alpha;
            foreach (var t in _mates) Show(m, t, a);
        }

        /// <summary>
        /// Their torches light only what they can see of your part of the building: a warden behind walls (no sight line
        /// through open doors, the sim's own rule) has their light faded out, so it never glows through a wall.
        /// </summary>
        private void UpdateSightLines(Match m)
        {
            var me = m.PlayerById(runner.LocalPlayerId);
            if (me == null) return;
            foreach (var t in _mates)
                t.CanSeeYou = t.P.Pos.Floor == me.Pos.Floor && m.Map.LineOfSight(t.P.Pos, me.Pos, m.World.DoorOpenForPlayers)
                              && Vec2.Distance(t.P.Pos, me.Pos) < 24f;
        }

        private int _builtFor = -1;
        private int _builtSeats = -1;
        private int _builtBots = -1;

        private bool BotsChanged(Match m)
        {
            int bots = 0;
            foreach (var p in m.Players) if (p.IsBot) bots++;
            return bots != _builtBots;
        }

        private void Rebuild(Match m)
        {
            _builtFor = m.Players.Count;
            _builtSeats = runner.Net != null ? runner.Net.SlotsVersion : 0;
            _builtBots = 0;
            foreach (var p in m.Players) if (p.IsBot) _builtBots++;
            foreach (var t in _mates) if (t.Body != null) Destroy(t.Body.gameObject);
            _mates.Clear();
            _match = m;
            _lastTick = -1;
            var torches = new List<Light>(lightBudget != null ? lightBudget.flashlights : new Light[0]);
            if (torches.Count > 1) torches.RemoveRange(1, torches.Count - 1);       // keep the player's own torch first
            int i = 0;
            foreach (var p in m.Players)
            {
                if (p.Id == runner.LocalPlayerId) continue;          // everyone but you: AI teammates and, online, the others
                var who = TeamIdentity.Of(m, p.Id, runner.LocalPlayerId);
                var t = new Mate { P = p, Name = who.Name };
                t.Body = new GameObject("Warden_" + t.Name).transform;
                t.Body.SetParent(transform, false);
                t.Visual = Body(who.Character).transform;           // the body they chose (AI: one nobody chose)
                t.Visual.SetParent(t.Body, false);
                Individualise(t, i, who);
                t.Torch = Torch(t.Body);
                t.BaseIntensity = t.Torch.intensity;
                t.Hand = FindBone(t.Visual, "hand.R");
                t.Fingers = FindBone(t.Visual, "fingers.R");
                t.Socket = FindBone(t.Visual, "torch_socket.R");
                if (torchModel != null && (t.Socket != null || t.Hand != null))
                {
                    // in the right hand; the light rides on its lens (owner: "not holding a torch but showing torch light")
                    t.HandTorch = Instantiate(torchModel).transform;
                    t.HandTorch.name = "HandTorch";
                    foreach (var col in t.HandTorch.GetComponentsInChildren<Collider>()) Destroy(col);
                    foreach (var r in t.HandTorch.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    if (t.Socket != null)
                    {
                        // the rig's own grip: the torch rides the hand exactly, its beam where the animation points it
                        t.HandTorch.SetParent(t.Socket, false);
                        t.HandTorch.localPosition = new Vector3(0f, -0.034f, 0f);              // grip axis (model origin is its bottom)
                        t.HandTorch.localRotation = Quaternion.identity;
                    }
                    else t.HandTorch.SetParent(t.Body, false);
                    t.Torch.transform.SetParent(t.HandTorch, false);
                    t.Torch.transform.localPosition = new Vector3(0f, 0.034f, 0.125f);           // the lens
                    t.Torch.transform.localRotation = Quaternion.identity;
                }
                var doors = t.Body.gameObject.AddComponent<MatronDoors>();               // they open doors as they reach them
                doors.reach = 1.8f;
                t.Feet = t.Body.gameObject.AddComponent<AudioSource>();
                HollowLaws.Game.Audio.MatronAudio.Spatial(t.Feet, 1.5f, 18f);
                t.Feet.playOnAwake = false;
                t.Feet.pitch = 0.94f + 0.05f * i;                                         // their own boots
                torches.Add(t.Torch);
                _mates.Add(t);
                i++;
            }
            if (lightBudget != null)
            {
                lightBudget.flashlights = torches.ToArray();
                lightBudget.Apply(TierBudget.CurrentTier);
            }
        }

        private GameObject Body(int i)
        {
            var pick = models != null && models.Length > 0 ? models[i % models.Length] : model;
            GameObject go;
            if (pick != null)
            {
                go = Instantiate(pick);
                var anim = go.GetComponentInChildren<Animator>();
                if (anim == null) anim = go.AddComponent<Animator>();
                if (animator != null) anim.runtimeAnimatorController = animator;
                anim.applyRootMotion = false;
                anim.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            }
            else
            {
                // stand-in until the warden model lands
                go = new GameObject("StandIn");
                var torso = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                Destroy(torso.GetComponent<Collider>());
                torso.transform.SetParent(go.transform, false);
                torso.transform.localPosition = new Vector3(0f, 0.86f, 0f);
                torso.transform.localScale = new Vector3(0.42f, 0.86f, 0.3f);
                if (standInMaterial != null) torso.GetComponent<MeshRenderer>().sharedMaterial = standInMaterial;
            }
            return go;
        }

        /// <summary>No two alike: their own height, a slightly different worn uniform, their own pace and a different
        /// moment in the walk cycle (owner: "the teammates are showing identical movements").</summary>
        private void Individualise(Mate t, int i, TeamIdentity.Who who)
        {
            var rng = new System.Random(7919 * (i + 1));
            float r() => (float)rng.NextDouble();
            t.Visual.localScale = Vector3.one * (0.965f + 0.07f * r());
            t.Pace = 0.93f + 0.14f * r();
            t.Anim = t.Visual.GetComponentInChildren<Animator>();
            if (t.Anim != null)
            {
                t.Anim.Update(0f);
                t.Anim.Play(0, 0, r());                                                  // a different moment in the cycle
            }
            // the captured clips' own speeds on this body (WardenGait): the feet are played at the speed they walk, so
            // pace differs by body and build, not by a global speed-up; each Warden moves, turns and looks in their own way
            var gait = t.Visual.GetComponentInChildren<WardenGait>();
            if (t.Anim != null && gait != null)
                t.Loco = new TeammateLocomotion(t.Visual, t.Anim, gait, who.Human, t.Visual.localScale.x, 7919 * (i + 1) + 17);
            t.Skins = t.Visual.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            // people wear the uniform tint they chose; the AI a slightly different worn one each
            var tint = who.Human ? HollowLaws.Game.Player.PlayerProfile.TintColor(who.Tint)
                                 : Color.HSVToRGB(0.25f + 0.06f * (r() - 0.5f), 0.08f * r(), 0.86f + 0.16f * r());
            TintUniform(t.Visual.gameObject, tint);
        }

        /// <summary>Tint the uniform (materials named *Outfit*) of a Warden body; skin is never touched. Per renderer
        /// property blocks: the shared materials stay as they are.</summary>
        public static void TintUniform(GameObject body, Color tint)
        {
            var mpb = new MaterialPropertyBlock();
            foreach (var smr in body.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var mats = smr.sharedMaterials;
                for (int k = 0; k < mats.Length; k++)
                {
                    if (mats[k] == null || !mats[k].name.Contains("Outfit")) continue;          // cloth only, never skin
                    smr.GetPropertyBlock(mpb, k);
                    mpb.SetColor(BaseColorId, tint);
                    smr.SetPropertyBlock(mpb, k);
                }
            }
        }

        private static Transform FindBone(Transform root, string name)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) if (t.name == name) return t;
            return null;
        }

        private static Light Torch(Transform body)
        {
            var l = new GameObject("Torch").AddComponent<Light>();
            l.transform.SetParent(body, false);
            l.transform.localPosition = new Vector3(0.18f, 1.35f, 0.25f);
            l.transform.localRotation = Quaternion.Euler(8f, 0f, 0f);
            l.type = LightType.Spot;
            l.spotAngle = 46f; l.innerSpotAngle = 20f; l.range = 14f; l.intensity = 9f;
            l.color = new Color(1f, 0.93f, 0.8f);
            l.shadows = LightShadows.None;
            return l;
        }

        private void Show(Match m, Mate t, float a)
        {
            var p = t.P;
            // out of the world: got out, gone quiet, hiding, away (lost connection: out of play) or left the case for good
            bool gone = p.Life == LifeState.Escaped || p.Life == LifeState.Echo || p.Life == LifeState.Left || p.Away || p.HiddenIn != null;
            if (t.Body.gameObject.activeSelf == gone) t.Body.gameObject.SetActive(!gone);
            if (gone) { t.WasDowned = false; return; }
            bool downed = p.Life == LifeState.Downed;
            var target = Vector3.Lerp(t.Prev, t.Cur, a);
            // online on a non-master phone: their pose ~100 ms back, interpolated between digests
            if (runner.Net != null && runner.Net.PlayerPose(p.Index, out var pp, out _)) target = SimSpace.ToUnity(pp);
            if (m.Map.Def.Id == "map.saltmarsh_slice" && SaltmarshStairs.OnFlight(target.x, target.z) && target.y < SimSpace.FloorHeight * 0.5f)   // floor 0 only: on floor 1 that is the office
            {
                target.x = Mathf.Max(target.x, SaltmarshStairs.X0 + 0.45f);
                target.y = SaltmarshStairs.HeightAt(target.z);
            }
            if (t.Loco != null) { ShowMoving(m, t, target, downed); return; }
            if ((target - t.Shown).sqrMagnitude > 9f) { t.Shown = target; t.Vel = Vector3.zero; }   // a floor change or a respawn: no glide
            // a smooth path through the sim's 20 Hz points (no grid zig-zag); vertical follows at once (steps, stairs).
            // A person turning sharply slows, pivots, then walks on: while facing and travel disagree the glide eases off
            // (the shown body lags the sim a little and catches up), so feet do not skate sideways through turns.
            var to = new Vector3(target.x - t.Shown.x, 0f, target.z - t.Shown.z);
            float misalign = to.sqrMagnitude > 0.0025f ? Mathf.Abs(Mathf.DeltaAngle(t.ShownYaw, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg)) : 0f;
            float smooth = 0.12f + 0.3f * Mathf.InverseLerp(35f, 110f, misalign);
            var flat = Vector3.SmoothDamp(new Vector3(t.Shown.x, 0f, t.Shown.z), new Vector3(target.x, 0f, target.z), ref t.Vel, smooth);
            t.Shown = new Vector3(flat.x, target.y, flat.z);
            float speed = new Vector2(t.Vel.x, t.Vel.z).magnitude;
            t.Speed = Mathf.Lerp(t.Speed, speed, Time.deltaTime * 8f);

            if (downed)
            {
                if (!t.WasDowned) LayOut(t, m);
                t.WasDowned = true;
                t.Body.SetPositionAndRotation(t.DownPos, Quaternion.Euler(0f, t.DownYaw, 0f));
            }
            else
            {
                t.WasDowned = false;
                // turn like a person: toward where they are going, at a human rate, easing in
                float want = t.Speed > 0.25f ? Mathf.Atan2(t.Vel.x, t.Vel.z) * Mathf.Rad2Deg : Mathf.LerpAngle(t.PrevYaw, t.CurYaw, a);
                float rate = (p.Sprinting ? 420f : 240f) * (1f + misalign / 90f) * Time.deltaTime;   // pivot faster when far off
                t.ShownYaw = Mathf.MoveTowardsAngle(t.ShownYaw, want, Mathf.Max(rate * Mathf.Clamp01(Mathf.Abs(Mathf.DeltaAngle(t.ShownYaw, want)) / 45f), rate * 0.25f));
                t.Body.SetPositionAndRotation(t.Shown, Quaternion.Euler(0f, t.ShownYaw, 0f));
                // feet step only for the part of the motion that is forward; the sideways part is what reads as sliding
                var fwd = t.Body.forward;
                t.Forward = Mathf.Max(0f, t.Vel.x * fwd.x + t.Vel.z * fwd.z);
                float side = Mathf.Abs(t.Vel.x * fwd.z - t.Vel.z * fwd.x);
                if (speed > 0.25f) { SlideSum += side * Time.deltaTime; MoveSum += speed * Time.deltaTime; }
            }

            if (t.Anim != null && t.Anim.runtimeAnimatorController != null)
            {
                // the clip's own pace: play speed follows ground speed so feet do not slide
                t.Anim.SetFloat(SpeedId, downed ? 0f : Mathf.Lerp(t.Speed, t.Forward, 0.7f) / t.Pace, 0.12f, Time.deltaTime);
                t.Anim.SetBool(DownedId, downed);
                t.Anim.SetBool(CrouchId, p.Crouching);
                t.Anim.SetBool(RevivingId, !downed && Reviving(m, p));
            }
            else if (downed) t.Body.rotation = Quaternion.Euler(-90f, t.DownYaw, 0f);

            if (t.HandTorch != null && t.Socket == null)
            {
                // no socket in this rig: held at the fist, pointed where they walk, dipping a little to the floor
                var grip = t.Fingers != null ? Vector3.Lerp(t.Hand.position, t.Fingers.position, 0.6f) : t.Hand.position;
                var aim = Quaternion.Euler(downed ? 50f : 10f, t.ShownYaw + Mathf.Sin(Time.time * 1.7f * t.Pace + p.Index * 1.3f) * 4f, 0f);
                t.HandTorch.SetPositionAndRotation(grip - aim * new Vector3(0f, 0.034f, 0f), aim);
            }
            else if (t.HandTorch == null && t.Torch != null) t.Torch.transform.localRotation = Quaternion.Euler(downed ? 60f : 8f, 0f, 0f);

            // no glow through walls: fade the torch out when they cannot see your part of the building
            t.TorchOn = Mathf.MoveTowards(t.TorchOn, t.CanSeeYou ? 1f : 0f, Time.deltaTime * 3f);
            if (t.Torch != null)
            {
                t.Torch.intensity = t.BaseIntensity * t.TorchOn;
                t.Torch.enabled = t.TorchOn > 0.01f;
            }

            // footsteps: a step every ~0.62 m walked (stride), their own boots
            if (!downed && t.Speed > 0.3f && steps.Length > 0)
            {
                t.StepT += t.Speed * Time.deltaTime;
                if (t.StepT > (p.Sprinting ? 0.85f : 0.62f))
                {
                    t.StepT = 0f;
                    t.Feet.PlayOneShot(steps[Random.Range(0, steps.Length)], p.Sprinting ? 0.9f : p.Crouching ? 0.25f : 0.55f);
                }
            }
        }

        /// <summary>
        /// A Warden body with captured clips: TeammateLocomotion walks it after the sim's position (human pacing, turns,
        /// stops, gaze); fallen, it lies as before; kneeling to pull someone up, it holds still.
        /// </summary>
        private void ShowMoving(Match m, Mate t, Vector3 target, bool downed)
        {
            var p = t.P;
            bool reviving = !downed && Reviving(m, p);
            bool busy = downed || reviving;
            if (downed)
            {
                if (!t.WasDowned) LayOut(t, m);
                t.WasDowned = true;
                t.Shown = target;
                t.Body.SetPositionAndRotation(t.DownPos, Quaternion.Euler(0f, t.DownYaw, 0f));
            }
            else
            {
                if (t.WasBusy && !busy) t.Loco.Interrupted(t.WasDowned ? t.DownPos : t.Shown, t.ShownYaw);       // up again
                t.WasDowned = false;
                float facing = SimSpace.FacingToYaw(p.Facing);
                if (runner.Net != null && runner.Net.PlayerPose(p.Index, out _, out var f)) facing = SimSpace.FacingToYaw(f);
                if (!reviving)
                {
                    var room = m.Map.RoomAt(SimSpace.ToSim(target));
                    Vector3? me = null;
                    var lp = m.PlayerById(runner.LocalPlayerId);
                    if (lp != null && lp.Pos.Floor == p.Pos.Floor) me = SimSpace.ToUnity(lp.Pos) + Vector3.up * 1.55f;
                    t.Loco.Step(target, facing, room != null ? room.Index : -1, p.Crouching, p.Sprinting, me, Time.deltaTime);
                }
                t.Shown = t.Loco.Pos;
                t.ShownYaw = t.Loco.Yaw;
                t.Speed = t.Loco.Speed;
                t.Body.SetPositionAndRotation(t.Shown, Quaternion.Euler(0f, t.ShownYaw, 0f));
                // the slide metric (sideways travel against the facing, per metre walked)
                SlideSum += t.Loco.SlideAcc - t.SlideSeen; MoveSum += t.Loco.MoveAcc - t.MoveSeen;
                t.SlideSeen = t.Loco.SlideAcc; t.MoveSeen = t.Loco.MoveAcc;
            }
            t.WasBusy = busy;
            if (t.Anim != null && t.Anim.runtimeAnimatorController != null)
            {
                t.Anim.SetBool(DownedId, downed);
                t.Anim.SetBool(RevivingId, reviving);
            }
            // the additive pose (gaze, lean, feet on steps) only on a body the animator posed this frame
            if (!busy && Visible(t)) t.Loco.Late(TierBudget.CurrentTier, t.Body);

            t.TorchOn = Mathf.MoveTowards(t.TorchOn, t.CanSeeYou ? 1f : 0f, Time.deltaTime * 3f);
            if (t.Torch != null)
            {
                t.Torch.intensity = t.BaseIntensity * t.TorchOn;
                t.Torch.enabled = t.TorchOn > 0.01f;
            }
            // footsteps: one per step of their stride (longer when running), their own boots
            if (!busy && t.Speed > 0.3f && steps.Length > 0)
            {
                t.StepT += t.Speed * Time.deltaTime;
                float stride = 0.45f + 0.2f * t.Speed;
                if (t.StepT > stride)
                {
                    t.StepT = 0f;
                    t.Feet.PlayOneShot(steps[Random.Range(0, steps.Length)], p.Sprinting ? 0.9f : p.Crouching ? 0.25f : 0.55f);
                }
            }
        }

        private static bool Visible(Mate t)
        {
            foreach (var r in t.Skins) if (r != null && r.isVisible) return true;
            return false;
        }

        /// <summary>Kneeling to pull someone up: beside a fallen warden and standing still (the sim's revive rule).</summary>
        private static bool Reviving(Match m, HollowLaws.Sim.Model.Player p)
        {
            foreach (var o in m.Players)
                if (o != p && o.Life == LifeState.Downed && o.WakeAtTick < 0 && Vec2.Distance(o.Pos, p.Pos) < 1.5f) return true;
            return false;
        }

        /// <summary>
        /// A fallen warden lies along open floor (owner: the body went through a pillar): of eight headings, the one with
        /// the most clear floor at head and feet; if they fell against something, the body slides out from it.
        /// </summary>
        private void LayOut(Mate t, Match m)
        {
            var origin = t.Shown + Vector3.up * 0.25f;
            float bestScore = -1f, bestYaw = t.ShownYaw;
            for (int k = 0; k < 8; k++)
            {
                float yaw = t.ShownYaw + k * 45f;
                var dir = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
                float ahead = Clear(origin, dir, 1.3f), behind = Clear(origin, -dir, 1.3f);
                float score = Mathf.Min(ahead, 1.05f) + Mathf.Min(behind, 1.05f) + (k == 0 ? 0.05f : 0f);
                if (score > bestScore) { bestScore = score; bestYaw = yaw; }
            }
            var d = Quaternion.Euler(0f, bestYaw, 0f) * Vector3.forward;
            float f = Clear(origin, d, 1.3f), b = Clear(origin, -d, 1.3f);
            var shift = d * Mathf.Clamp((Mathf.Min(f, 1.05f) - Mathf.Min(b, 1.05f)) * 0.5f, -0.6f, 0.6f);
            // sideways too: a body is shoulder-wide
            var side = Vector3.Cross(Vector3.up, d);
            float l = Clear(origin, side, 0.6f), r = Clear(origin, -side, 0.6f);
            shift += side * Mathf.Clamp((Mathf.Min(l, 0.45f) - Mathf.Min(r, 0.45f)) * 0.5f, -0.3f, 0.3f);
            t.DownYaw = bestYaw;
            t.DownPos = t.Shown + new Vector3(shift.x, 0f, shift.z);
        }

        private static float Clear(Vector3 from, Vector3 dir, float max)
        {
            return Physics.SphereCast(from, 0.18f, dir, out var hit, max, ~0, QueryTriggerInteraction.Ignore) ? hit.distance : max;
        }
    }
}
