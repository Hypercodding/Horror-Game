using System.Collections;
using HollowLaws.Game.Maps;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.Profiling;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.ResourceProviders;
using UnityEngine.SceneManagement;

namespace HollowLaws.Game.Harrow
{
    /// <summary>
    /// Floor streaming for Harrow Court (research/31 §3.2): the core scene (stairwell, lift, player) is always loaded;
    /// each level is its own Addressables scene and bundle, loaded additively while the player is on it or a floor next
    /// to it, unloaded (bundle released) when two or more floors away. One load at a time, so a phone never holds two
    /// sections' worth of loading memory at once. The player is held still until its own floor and the ones beside it
    /// are in. Logs "[HarrowStream]" lines with memory after each change.
    /// </summary>
    public sealed class HarrowStreamer : MonoBehaviour
    {
        public const int Levels = 6;
        public Transform player;
        [Tooltip("Floors either side of the player's that stay loaded.")]
        public int radius = 1;

        private readonly AsyncOperationHandle<SceneInstance>[] _handles = new AsyncOperationHandle<SceneInstance>[Levels];
        private readonly bool[] _loaded = new bool[Levels];
        private bool _busy;
        private float _next;
        private CharacterController _body;
        private MonoBehaviour _walker;

        public int PlayerFloor { get; private set; } = -1;
        public bool Ready { get; private set; }
        public static HarrowStreamer Instance { get; private set; }

        public bool IsLoaded(int floor) => floor >= 0 && floor < Levels && _loaded[floor];

        private void Awake()
        {
            Instance = this;
            // a streamed level brings its own light probes; Unity only uses them once they are merged into the loaded set.
            // Without this, people, the Echo and the furniture in a flat were lit by the core's corridor probes (owner QA
            // 2026-10-17: furniture and curtains near-black in lit rooms). Async: no hitch on the main thread.
            LightProbes.needsRetetrahedralization += Retetrahedralize;
        }

        private static void Retetrahedralize() => LightProbes.TetrahedralizeAsync();

        private void Start()
        {
            if (player == null) return;
            _body = player.GetComponent<CharacterController>();
            _walker = player.GetComponent<HollowLaws.Game.Player.WardenController>();
            Hold(true);
        }

        private void Hold(bool hold)
        {
            if (_body != null) _body.enabled = !hold;
            if (_walker != null) _walker.enabled = !hold;
        }

        private void Update()
        {
            if (player == null || _busy || _reloading || Time.unscaledTime < _next) return;
            _next = Time.unscaledTime + 0.2f;
            var rt = HarrowRuntime.Instance;
            int floor = rt != null ? rt.FloorAt(player.position.y) : Mathf.Clamp(Mathf.FloorToInt((player.position.y + 0.5f) / 3f), 0, Levels - 1);
            PlayerFloor = floor;
            // nearest first: the player's own floor, then the ones beside it
            for (int d = 0; d <= radius; d++)
                for (int s = -1; s <= 1; s += 2)
                {
                    int f = floor + s * d;
                    if (f >= 0 && f < Levels && !_loaded[f]) { StartCoroutine(Load(f)); return; }
                }
            for (int f = 0; f < Levels; f++)
                if (_loaded[f] && Mathf.Abs(f - floor) > radius) { StartCoroutine(Unload(f)); return; }
            if (!Ready)
            {
                Ready = true;
                Hold(false);
                Debug.Log($"[HarrowStream] ready on floor {floor}: {Memory()}");
            }
        }

        /// <summary>Swap every loaded level for the runtime's current variant (Today's time jump to night): hold the player,
        /// unload all, and let Update stream the new set back in around them.</summary>
        public void ReloadAll()
        {
            // QA 2026-10-17 (C1): Update must not see the old floors as loaded between unloads (it would set Ready and let
            // go of the player over a floor about to vanish), nor load one while another unloads (one at a time on LOW)
            _reloading = true;
            Expect(PlayerFloor);
            StartCoroutine(UnloadEverything());
        }

        private bool _reloading;

        private IEnumerator UnloadEverything()
        {
            while (_busy) yield return null;
            // far floors first, the player's own last: the floor under their feet goes only once nothing else is pending
            for (int d = Levels; d >= 0; d--)
                for (int f = 0; f < Levels; f++)
                    if (_loaded[f] && Mathf.Abs(f - PlayerFloor) == d) yield return Unload(f);
            _reloading = false;                       // Update streams the new set back in and sets Ready when it is all in
        }

        /// <summary>Make sure a floor and its neighbours are in before a jump there (tests teleport the player).</summary>
        public void Expect(int floor)
        {
            Ready = false;
            Hold(true);
            PlayerFloor = floor;
        }

        private IEnumerator Load(int f)
        {
            _busy = true;
            string key = MapKeys.HarrowLevel(HarrowRuntime.Instance != null ? HarrowRuntime.Instance.LevelVariant : "tomorrow", f);
            float t0 = Time.realtimeSinceStartup;
            var h = Addressables.LoadSceneAsync(key, LoadSceneMode.Additive);
            yield return h;
            if (h.Status == AsyncOperationStatus.Succeeded)
            {
                _handles[f] = h;
                _loaded[f] = true;
                Debug.Log($"[HarrowStream] +L{f} {key} in {(Time.realtimeSinceStartup - t0) * 1000f:0} ms: {Memory()}");
            }
            else
            {
                Debug.LogError($"[HarrowStream] could not load {key}: {h.OperationException?.Message}");
                _loaded[f] = true;   // do not retry every 0.2 s; the floor stays empty
            }
            _busy = false;
        }

        private IEnumerator Unload(int f)
        {
            _busy = true;
            _loaded[f] = false;
            if (_handles[f].IsValid())
            {
                var u = Addressables.UnloadSceneAsync(_handles[f]);
                yield return u;
                _handles[f] = default;
            }
            yield return Resources.UnloadUnusedAssets();
            Debug.Log($"[HarrowStream] -L{f}: {Memory()}");
            _busy = false;
        }

        /// <summary>Unity's own counters (the device's PSS is read with adb dumpsys meminfo).</summary>
        public static string Memory() =>
            $"allocated {Profiler.GetTotalAllocatedMemoryLong() / 1048576} MB, reserved {Profiler.GetTotalReservedMemoryLong() / 1048576} MB, " +
            $"mono {Profiler.GetMonoUsedSizeLong() / 1048576} MB, gfx {Profiler.GetAllocatedMemoryForGraphicsDriver() / 1048576} MB";

        private void OnDestroy()
        {
            LightProbes.needsRetetrahedralization -= Retetrahedralize;
            if (Instance == this) Instance = null;
            // the core is leaving (SceneFlow unloads it): take the level sections with it, or they would stay behind
            for (int f = 0; f < Levels; f++)
                if (_handles[f].IsValid()) Addressables.UnloadSceneAsync(_handles[f]);
        }
    }
}
