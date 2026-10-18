using System.Collections.Generic;
using HollowLaws.Sim.World;
using UnityEngine;
using UnityEngine.UI;

namespace HollowLaws.Game.Story.Unease
{
    /// <summary>
    /// unease.lamp_dies: the lamp left on in your corridor stutters with its buzz and dies, and stays dead. Its bulbs (the
    /// renderers named "Bulb" over the room, as the Harrow builder names them) go to a dark material and are renamed so
    /// EchoView's flicker (the Echo's own tell, near it) never lights them again. The lamp's light is baked, so while you
    /// stand under it a screen dark rises (as RoomLights does for the Matron's map). It is the Echo's tell that bulbs
    /// flicker near it; this is different on purpose: one long stutter and then dark for good, and the scheduler never
    /// plays it while the Echo is near. Presentation only; no allocation per frame (the bulbs are found when it fires).
    /// </summary>
    public sealed class UneaseLamp : MonoBehaviour
    {
        public StoryStage stage;

        // on/off seconds of the stutter, in step with inc_lamp_die's gated buzz
        private static readonly float[] Pattern = { 0.16f, 0.1f, 0.07f, 0.09f, 0.22f, 0.08f, 0.05f, 0.07f, 0.04f, 0.06f, 0.11f, 0.05f, 0.03f, 0.04f, 0.03f, 0.05f, 0.09f };
        private readonly List<Renderer> _bulbs = new List<Renderer>(4);
        private readonly List<Material> _on = new List<Material>(4);
        private Material _off;
        private float _start = -1f;
        private int _step = -1;
        private Room _room;
        private Image _dark;
        private float _darkK;

        public int Bulbs => _bulbs.Count;
        public bool Dead { get; private set; }

        /// <summary>Find the room's bulbs and start the stutter. False when the room shows no bulb (it still buzzes).</summary>
        public bool Kill(Room room)
        {
            _room = room;
            if (_off == null) _off = HollowLaws.Game.Echo.EchoKit.Mat(new Color(0.04f, 0.04f, 0.04f));
            float y0 = stage.ToUnity(room.Center).y;
            foreach (var r in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            {
                if (r.name != "Bulb") continue;
                var p = r.transform.position;
                if (p.x < room.X || p.x > room.X + room.W || p.z < room.Y || p.z > room.Y + room.D || p.y < y0 || p.y > y0 + stage.Storey) continue;
                _bulbs.Add(r);
                _on.Add(r.sharedMaterial);
                r.gameObject.name = "BulbDead";                                 // EchoView flickers renderers named Bulb
            }
            _start = Time.time;
            _step = 0;
            return _bulbs.Count > 0;
        }

        private void Set(bool lit)
        {
            for (int i = 0; i < _bulbs.Count; i++) if (_bulbs[i] != null) _bulbs[i].sharedMaterial = lit ? _on[i] : _off;
        }

        private void Update()
        {
            if (_step >= 0)
            {
                float t = Time.time - _start, at = 0f;
                int k = 0;
                while (k < Pattern.Length && at + Pattern[k] <= t) { at += Pattern[k]; k++; }
                if (k >= Pattern.Length) { Set(false); _step = -1; Dead = true; }
                else if (k != _step) { _step = k; Set(k % 2 == 1); }        // even steps dark, odd lit: it starts by going out
            }
            if (!Dead || _room == null || stage.player == null) return;
            var p = stage.player.position;
            bool under = p.x > _room.X && p.x < _room.X + _room.W && p.z > _room.Y && p.z < _room.Y + _room.D
                         && Mathf.Abs(p.y - stage.ToUnity(_room.Center).y) < stage.Storey * 0.6f;
            _darkK = Mathf.MoveTowards(_darkK, under ? 1f : 0f, Time.deltaTime * (under ? 1.2f : 0.6f));
            if (_darkK > 0f && _dark == null) _dark = Overlay();
            if (_dark != null) { _dark.color = new Color(0f, 0f, 0f, 0.42f * _darkK); _dark.enabled = _darkK > 0.001f; }
        }

        private static Image Overlay()
        {
            var go = new GameObject("UneaseDark", typeof(Canvas));
            var c = go.GetComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = 5;                                                 // under the HUD (10)
            var img = new GameObject("Dark", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            img.transform.SetParent(go.transform, false);
            var rt = (RectTransform)img.transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            img.raycastTarget = false;
            return img;
        }

        private void OnDestroy()
        {
            if (_dark != null) Destroy(_dark.transform.parent.gameObject);
        }
    }
}
