using System.Collections;
using HollowLaws.Game.Perf;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.SceneManagement;

namespace HollowLaws.Game.Maps
{
    /// <summary>
    /// The only scene in the base install. Loads the map scene from its Addressables bundle:
    /// the playable map normally, the benchmark with -benchmark, the grey sandbox with -sandbox. Maps are never in the build's scene list.
    /// </summary>
    public sealed class Boot : MonoBehaviour
    {
        public static string RequestedMap => LaunchOptions.Has("-benchmark") ? MapKeys.Benchmark : LaunchOptions.Has("-sandbox") ? MapKeys.Sandbox : MapKeys.Playable;

        private IEnumerator Start()
        {
            string key = RequestedMap;
            float started = Time.realtimeSinceStartup;
            var load = Addressables.LoadSceneAsync(key, LoadSceneMode.Single);
            yield return load;
            if (load.Status != AsyncOperationStatus.Succeeded)
            {
                Debug.LogError($"[Boot] could not load {key}: {load.OperationException}");
                yield break;
            }
            Debug.Log($"[Boot] loaded {key} in {(Time.realtimeSinceStartup - started) * 1000f:0} ms");
        }
    }
}
