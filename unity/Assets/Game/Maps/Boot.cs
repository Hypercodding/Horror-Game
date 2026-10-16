using System.Collections;
using HollowLaws.Game.Perf;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.ResourceProviders;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HollowLaws.Game.Maps
{
    /// <summary>
    /// The only scene in the base install. Normally: the splash (title out of the dark while the office bundle loads),
    /// then the Warden's office (the home screen). Test launches skip both and go straight to a map:
    /// -benchmark, -sandbox, -selftest (the playable map unless -sandbox), -play. Maps are never in the build's scene list.
    /// </summary>
    public sealed class Boot : MonoBehaviour
    {
        public Font font;
        [Tooltip("Played once as the title appears.")]
        public AudioClip sting;

        /// <summary>-map harrow [-state tomorrow|today]: straight into the Harrow Court greybox (Tomorrow's Files, P2).</summary>
        public static bool HarrowRequested => LaunchOptions.Value("-map") == "harrow";

        public static bool SkipsOffice => HarrowRequested || LaunchOptions.Has("-benchmark") || LaunchOptions.Has("-sandbox") || LaunchOptions.Has("-selftest") || LaunchOptions.Has("-play");

        public static string RequestedMap => HarrowRequested ? MapKeys.Harrow(LaunchOptions.Value("-state") ?? "tomorrow")
            : LaunchOptions.Has("-benchmark") ? MapKeys.Benchmark : LaunchOptions.Has("-sandbox") ? MapKeys.Sandbox
            : LaunchOptions.Has("-selftest") && !LaunchOptions.Has("-play") ? MapKeys.LookTest   // the scripted checks know the corridor's layout
            : SkipsOffice ? MapKeys.Playable : MapKeys.Office;

        private const float SplashSeconds = 3.2f;

        private IEnumerator Start()
        {
            if (font != null) SceneFlow.Font = font;
            // a player standing still (hiding, reading a note, waiting in a lobby) touches nothing for minutes: the phone
            // must not dim and sleep (that pauses the app and drops it out of an online case; lead QA 2026-10-16)
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            string key = RequestedMap;
            float started = Time.realtimeSinceStartup;
            bool splash = key == MapKeys.Office && !GameSession.SplashShown;
            CanvasGroup group = null;
            if (splash)
            {
                GameSession.SplashShown = true;
                DontDestroyOnLoad(gameObject);   // the splash outlives the Boot scene: it fades off over the office
                group = BuildSplash();
            }
            var load = Addressables.LoadSceneAsync(key, LoadSceneMode.Single, activateOnLoad: !splash);
            if (splash) yield return PlaySplash(group, load);
            else yield return load;
            if (load.Status != AsyncOperationStatus.Succeeded)
            {
                Debug.LogError($"[Boot] could not load {key}: {load.OperationException}");
                yield break;
            }
            SceneFlow.Track(load);                     // so the next transition can release this map properly
            Debug.Log($"[Boot] loaded {key} in {(Time.realtimeSinceStartup - started) * 1000f:0} ms");
        }

        // ---------------------------------------------------------------- splash

        private Text _title, _tag;

        private CanvasGroup BuildSplash()
        {
            var go = new GameObject("Splash", typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup));
            DontDestroyOnLoad(go);
            var c = go.GetComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = 900;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 1f;
            var black = new GameObject("Black", typeof(RectTransform), typeof(Image));
            black.transform.SetParent(go.transform, false);
            var br = (RectTransform)black.transform;
            br.anchorMin = Vector2.zero; br.anchorMax = Vector2.one; br.offsetMin = br.offsetMax = Vector2.zero;
            black.GetComponent<Image>().color = Color.black;
            _title = Label(go.transform, "HOLLOW LAWS", 150, new Vector2(0, 40), new Color(0.92f, 0.88f, 0.8f, 0f));
            _tag = Label(go.transform, "Learn what it obeys.  Bind it.  Get out.", 34, new Vector2(0, -70), new Color(0.91f, 0.64f, 0.24f, 0f));
            return go.GetComponent<CanvasGroup>();
        }

        private Text Label(Transform parent, string text, int size, Vector2 pos, Color color)
        {
            var go = new GameObject(text, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var r = (RectTransform)go.transform;
            r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
            r.anchoredPosition = pos;
            r.sizeDelta = new Vector2(1800, size * 1.4f);
            var t = go.GetComponent<Text>();
            t.font = font != null ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.text = text; t.fontSize = size; t.color = color;
            t.alignment = TextAnchor.MiddleCenter;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }

        /// <summary>The title flickers on like a failing tube, holds, the line under it fades in; then everything fades
        /// once the office is ready (and at least SplashSeconds have passed).</summary>
        private IEnumerator PlaySplash(CanvasGroup group, AsyncOperationHandle<SceneInstance> load)
        {
            var title = _title.color;
            var rng = new System.Random(1979);
            float t0 = Time.realtimeSinceStartup;
            yield return new WaitForSecondsRealtime(0.5f);
            if (sting != null)
            {
                var src = group.gameObject.AddComponent<AudioSource>();
                src.spatialBlend = 0f;
                src.PlayOneShot(sting, 0.9f);
            }
            for (float t = 0; t < 1.2f; t += Time.unscaledDeltaTime)
            {
                float a = t < 0.5f ? (rng.NextDouble() < 0.45 ? (float)rng.NextDouble() * 0.9f : 0f) : Mathf.Clamp01((t - 0.5f) / 0.5f);
                _title.color = new Color(title.r, title.g, title.b, a);
                _tag.color = new Color(_tag.color.r, _tag.color.g, _tag.color.b, Mathf.Clamp01((t - 0.8f) / 0.4f));
                yield return null;
            }
            _title.color = new Color(title.r, title.g, title.b, 1f);
            while (!load.IsDone || Time.realtimeSinceStartup - t0 < SplashSeconds) yield return null;
            for (float t = 0; t < 0.8f; t += Time.unscaledDeltaTime)
            {
                _title.color = new Color(title.r, title.g, title.b, 1f - t / 0.8f);
                _tag.color = new Color(_tag.color.r, _tag.color.g, _tag.color.b, 1f - t / 0.8f);
                yield return null;
            }
            if (load.Status == AsyncOperationStatus.Succeeded) yield return load.Result.ActivateAsync();
            for (float t = 0; t < 1.2f; t += Time.unscaledDeltaTime)
            {
                group.alpha = 1f - t / 1.2f;
                yield return null;
            }
            Destroy(group.gameObject);
            Destroy(gameObject);
        }
    }
}
