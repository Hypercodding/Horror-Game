using System.Collections;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace HollowLaws.Game.Maps
{
    /// <summary>
    /// Moves between the office and the maps: fade to black (with a line of text), load the map's bundle, fade in.
    /// Lives across scene loads. One place for every transition so they all look the same.
    /// </summary>
    public sealed class SceneFlow : MonoBehaviour
    {
        private static SceneFlow _instance;
        private Image _black;
        private Text _line;
        private bool _busy;
        private float _busySince;

        public static Font Font;

        private static SceneFlow Instance
        {
            get
            {
                if (_instance != null) return _instance;
                var go = new GameObject("SceneFlow", typeof(Canvas), typeof(CanvasScaler));
                DontDestroyOnLoad(go);
                var c = go.GetComponent<Canvas>();
                c.renderMode = RenderMode.ScreenSpaceOverlay;
                c.sortingOrder = 1000;
                var scaler = go.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920, 1080);
                scaler.matchWidthOrHeight = 1f;
                _instance = go.AddComponent<SceneFlow>();
                var black = new GameObject("Black", typeof(RectTransform), typeof(Image));
                black.transform.SetParent(go.transform, false);
                var r = (RectTransform)black.transform;
                r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero;
                _instance._black = black.GetComponent<Image>();
                _instance._black.color = new Color(0, 0, 0, 0);
                _instance._black.raycastTarget = false;
                var line = new GameObject("Line", typeof(RectTransform), typeof(Text));
                line.transform.SetParent(go.transform, false);
                var lr = (RectTransform)line.transform;
                lr.anchorMin = lr.anchorMax = new Vector2(0.5f, 0.12f);
                lr.sizeDelta = new Vector2(1400, 60);
                _instance._line = line.GetComponent<Text>();
                _instance._line.font = Font != null ? Font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                _instance._line.fontSize = 30;
                _instance._line.alignment = TextAnchor.MiddleCenter;
                _instance._line.color = new Color(0.85f, 0.82f, 0.75f, 0f);
                _instance._line.raycastTarget = false;
                // this Text outlives scene loads; when the next scene's text grows the shared font atlas, the line must
                // rebuild its glyphs or it shows as blocks (owner's phone screenshot, 2026-10-13)
                Font.textureRebuilt += f => { if (_instance != null && _instance._line != null && f == _instance._line.font) _instance._line.SetAllDirty(); };
                return _instance;
            }
        }

        /// <summary>Fade out, load the map with this Addressables key, fade in.</summary>
        public static void Go(string mapKey, string line)
        {
            Debug.Log($"[SceneFlow] go {mapKey}");
            Instance.StartCoroutine(Instance.Run(mapKey, line));
        }

        private IEnumerator Run(string key, string line)
        {
            // a transition that never finished (a failed load) must not lock every later button (owner: Office did nothing)
            if (_busy && Time.unscaledTime - _busySince < 12f) yield break;
            _busy = true;
            _busySince = Time.unscaledTime;
            _black.raycastTarget = true;
            _line.text = line;
            _line.gameObject.SetActive(true);
            _line.font.RequestCharactersInTexture(line, _line.fontSize);
            _line.SetAllDirty();
            yield return Fade(0f, 1f, 0.6f);
            var load = Addressables.LoadSceneAsync(key, LoadSceneMode.Single);
            yield return load;
            if (load.Status != AsyncOperationStatus.Succeeded)
            {
                Debug.LogError($"[SceneFlow] could not load {key}: {load.OperationException}; restarting from Boot");
                SceneManager.LoadScene(0);            // Boot is the build's only scene: it brings the player back to the office
            }
            // the new scene's text may have rebuilt the shared font atlas: re-request our glyphs and redraw
            _line.font.RequestCharactersInTexture(line, _line.fontSize);
            _line.SetAllDirty();
            yield return new WaitForSecondsRealtime(0.4f);
            yield return Fade(1f, 0f, 1.0f);
            _black.raycastTarget = false;
            _line.text = "";
            _line.gameObject.SetActive(false);   // gone, not just transparent
            _busy = false;
        }

        private IEnumerator Fade(float from, float to, float seconds)
        {
            for (float t = 0; t < seconds; t += Time.unscaledDeltaTime)
            {
                float a = Mathf.Lerp(from, to, t / seconds);
                _black.color = new Color(0, 0, 0, a);
                _line.color = new Color(0.85f, 0.82f, 0.75f, a * a);
                yield return null;
            }
            _black.color = new Color(0, 0, 0, to);
            _line.color = new Color(0.85f, 0.82f, 0.75f, to);
        }
    }
}
