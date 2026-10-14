using System.Collections.Generic;
using HollowLaws.Game.Sim;
using HollowLaws.Sim;
using HollowLaws.Sim.Core;
using HollowLaws.Sim.Model;
using UnityEngine;

namespace HollowLaws.Game.Presentation
{
    /// <summary>
    /// The night shift: every AI warden in the sim gets a body with a torch and footsteps (owner's build order step 4,
    /// "AI teammates"). The sim's bots decide everything (where to search, when to flee, hide, salt a door, pull you up);
    /// this only shows them, between 20 Hz ticks, like MatronView. Hidden wardens vanish into their hiding place, a downed
    /// one lies on the floor, an escaped or lost one is gone. Their torches join the tier light budget (nearest first).
    /// </summary>
    public sealed class TeammateView : MonoBehaviour
    {
        public SimRunner runner;
        public TierLightBudget lightBudget;
        [Tooltip("The warden body (rigged FBX, or null for a stand-in).")]
        public GameObject model;
        public RuntimeAnimatorController animator;
        public Material standInMaterial;
        [Tooltip("The hand torch they carry (SM_HandTorch); the beam comes out of its lens.")]
        public GameObject torchModel;
        public AudioClip[] steps = new AudioClip[0];

        public static readonly string[] Names = { "Mara", "Eli", "Ruth", "Tomas" };

        private sealed class Mate
        {
            public HollowLaws.Sim.Model.Player P;
            public string Name = "";
            public Transform Body;
            public Animator Anim;
            public Light Torch;
            public Transform HandTorch, Hand, Fingers;
            public AudioSource Feet;
            public Vector3 Prev, Cur;
            public float PrevYaw, CurYaw, StepT;
        }

        private readonly List<Mate> _mates = new List<Mate>();
        private Match _match;
        private int _lastTick = -1;
        private static readonly int SpeedId = Animator.StringToHash("Speed");
        private static readonly int DownedId = Animator.StringToHash("Downed");
        private static readonly int CrouchId = Animator.StringToHash("Crouch");

        /// <summary>The display name of a sim player id (bots only; the local player is "you").</summary>
        public static string NameOf(Match m, string id)
        {
            if (m == null || id == null) return "Someone";
            var p = m.PlayerById(id);
            if (p == null || !p.IsBot) return "You";
            int i = 0;
            foreach (var o in m.Players) { if (o == p) break; if (o.IsBot) i++; }
            return Names[i % Names.Length];
        }

        private void LateUpdate()
        {
            var m = runner != null ? runner.Match : null;
            if (m == null) return;
            if (m != _match) Rebuild(m);
            if (m.Tick != _lastTick)
            {
                foreach (var t in _mates)
                {
                    t.Prev = t.Cur; t.PrevYaw = t.CurYaw;
                    t.Cur = SimSpace.ToUnity(t.P.Pos); t.CurYaw = SimSpace.FacingToYaw(t.P.Facing);
                    if (_lastTick < 0) { t.Prev = t.Cur; t.PrevYaw = t.CurYaw; }
                }
                _lastTick = m.Tick;
            }
            float a = runner.Alpha;
            foreach (var t in _mates) Show(m, t, a);
        }

        private void Rebuild(Match m)
        {
            foreach (var t in _mates) if (t.Body != null) Destroy(t.Body.gameObject);
            _mates.Clear();
            _match = m;
            _lastTick = -1;
            var torches = new List<Light>(lightBudget != null ? lightBudget.flashlights : new Light[0]);
            if (torches.Count > 1) torches.RemoveRange(1, torches.Count - 1);       // keep the player's own torch first
            foreach (var p in m.Players)
            {
                if (!p.IsBot) continue;
                var t = new Mate { P = p, Name = NameOf(m, p.Id) };
                t.Body = Body(t.Name).transform;
                t.Body.SetParent(transform, false);
                t.Anim = t.Body.GetComponentInChildren<Animator>();
                t.Torch = Torch(t.Body);
                t.Hand = FindBone(t.Body, "hand.R");
                t.Fingers = FindBone(t.Body, "fingers.R");
                if (torchModel != null && t.Hand != null)
                {
                    // in the right hand; the light rides on its lens, not on the chest (owner: "not holding a torch but
                    // showing torch light")
                    t.HandTorch = Instantiate(torchModel, t.Body).transform;
                    t.HandTorch.name = "HandTorch";
                    foreach (var col in t.HandTorch.GetComponentsInChildren<Collider>()) Destroy(col);
                    foreach (var r in t.HandTorch.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    t.Torch.transform.SetParent(t.HandTorch, false);
                    t.Torch.transform.localPosition = new Vector3(0f, 0.034f, 0.125f);      // the lens (model origin is its bottom)
                    t.Torch.transform.localRotation = Quaternion.identity;
                }
                var doors = t.Body.gameObject.AddComponent<MatronDoors>();               // they open doors as they reach them
                doors.reach = 1.8f;
                t.Feet = t.Body.gameObject.AddComponent<AudioSource>();
                HollowLaws.Game.Audio.MatronAudio.Spatial(t.Feet, 1.5f, 18f);
                t.Feet.playOnAwake = false;
                torches.Add(t.Torch);
                _mates.Add(t);
            }
            if (lightBudget != null)
            {
                lightBudget.flashlights = torches.ToArray();
                lightBudget.Apply(TierBudget.CurrentTier);
            }
        }

        private GameObject Body(string name)
        {
            GameObject go;
            if (model != null)
            {
                go = Instantiate(model);
                var anim = go.GetComponentInChildren<Animator>();
                if (anim == null) anim = go.AddComponent<Animator>();
                if (animator != null) anim.runtimeAnimatorController = animator;
                anim.applyRootMotion = false;
                anim.cullingMode = AnimatorCullingMode.CullCompletely;
            }
            else
            {
                // stand-in until the warden model lands: a dark work-coat silhouette with a pale face
                go = new GameObject();
                var torso = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                Destroy(torso.GetComponent<Collider>());
                torso.transform.SetParent(go.transform, false);
                torso.transform.localPosition = new Vector3(0f, 0.86f, 0f);
                torso.transform.localScale = new Vector3(0.42f, 0.86f, 0.3f);
                var head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(head.GetComponent<Collider>());
                head.transform.SetParent(go.transform, false);
                head.transform.localPosition = new Vector3(0f, 1.62f, 0f);
                head.transform.localScale = new Vector3(0.21f, 0.25f, 0.23f);
                if (standInMaterial != null)
                {
                    torso.GetComponent<MeshRenderer>().sharedMaterial = standInMaterial;
                    head.GetComponent<MeshRenderer>().sharedMaterial = standInMaterial;
                }
            }
            go.name = "Warden_" + name;
            return go;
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
            bool gone = p.Life == LifeState.Escaped || p.Life == LifeState.Echo || p.HiddenIn != null;
            if (t.Body.gameObject.activeSelf == gone) t.Body.gameObject.SetActive(!gone);
            if (gone) return;
            var pos = Vector3.Lerp(t.Prev, t.Cur, a);
            if (m.Map.Def.Id == "map.saltmarsh_slice" && SaltmarshStairs.OnFlight(pos.x, pos.z) && pos.y < SimSpace.FloorHeight * 1.5f)
            {
                pos.x = Mathf.Max(pos.x, SaltmarshStairs.X0 + 0.45f);
                pos.y = SaltmarshStairs.HeightAt(pos.z);
            }
            bool downed = p.Life == LifeState.Downed;
            float yaw = Mathf.LerpAngle(t.PrevYaw, t.CurYaw, a);
            t.Body.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));
            float speed = (t.Cur - t.Prev).magnitude / SimTime.Dt;
            if (t.Anim != null && t.Anim.runtimeAnimatorController != null)
            {
                t.Anim.SetFloat(SpeedId, downed ? 0f : speed, 0.15f, Time.deltaTime);
                t.Anim.SetBool(DownedId, downed);
                t.Anim.SetBool(CrouchId, p.Crouching);
            }
            else if (downed)
                t.Body.rotation = Quaternion.Euler(-90f, yaw, 0f) ;         // the stand-in simply lies down
            if (t.HandTorch != null)
            {
                // held at the hand (after the animator has posed it), pointed where he walks, dipping a little to the floor
                var grip = t.Fingers != null ? Vector3.Lerp(t.Hand.position, t.Fingers.position, 0.6f) : t.Hand.position;   // in the fist
                var aim = Quaternion.Euler(downed ? 50f : 10f, yaw + Mathf.Sin(Time.time * 1.7f + p.Index) * 4f, 0f);
                t.HandTorch.SetPositionAndRotation(grip - aim * new Vector3(0f, 0.034f, 0f), aim);
            }
            else if (t.Torch != null) t.Torch.transform.localRotation = Quaternion.Euler(downed ? 60f : 8f, 0f, 0f);
            // footsteps: a step every ~0.55 m walked
            if (!downed && speed > 0.3f && steps.Length > 0)
            {
                t.StepT += speed * Time.deltaTime;
                if (t.StepT > (p.Sprinting ? 0.75f : 0.55f))
                {
                    t.StepT = 0f;
                    t.Feet.PlayOneShot(steps[Random.Range(0, steps.Length)], p.Sprinting ? 0.9f : p.Crouching ? 0.25f : 0.55f);
                }
            }
        }
    }
}
