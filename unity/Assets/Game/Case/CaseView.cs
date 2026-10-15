using System.Collections.Generic;
using HollowLaws.Game.Player;
using HollowLaws.Game.Sim;
using HollowLaws.Sim;
using HollowLaws.Sim.Model;
using UnityEngine;
using UnityEngine.UI;

namespace HollowLaws.Game.Case
{
    /// <summary>
    /// The case in the world: each clue the sim placed becomes an object in its room (files, photos, boxes, tapes), each
    /// binding item too. When you are close and looking at one, a button sits on it (READ / TAKE, like the door button).
    /// Reading sends Match.Inspect through the runner's command queue; taking is the sim's own rule (you carry anything
    /// once you know what binding needs: at least one Law marked). Presentation only: the sim decides what is found.
    /// </summary>
    public sealed class CaseView : MonoBehaviour
    {
        public SimRunner runner;
        public WardenHud hud;
        public Camera playerCamera;
        public Transform player;
        [Header("Models (scanned props) per clue type")]
        public GameObject documentModel, photoModel, physicalModel, recordingModel, itemModel;
        public Sprite icRead, icTake;
        public float reach = 3.2f;
        [Tooltip("The faint warm edge on clues (ClueGlow); Resources/ClueGlowSettings when unset.")]
        public ClueGlowSettings glow;

        private sealed class Marker { public int Index; public bool IsClue; public GameObject Go; public Vector3 Focus; }
        private readonly List<Marker> _markers = new List<Marker>();
        private Match _built;
        private RectTransform _button;
        private Image _icon;
        private Text _label;
        private CanvasGroup _group;
        private Marker _focus;
        private float _alpha;

        /// <summary>Raised when the local player cannot take an item yet (the board explains why).</summary>
        public System.Action<string> Hint;

        private void LateUpdate()
        {
            var m = runner != null ? runner.Match : null;
            if (m == null) return;
            if (m != _built) Rebuild(m);
            if (_button == null && hud != null && hud.Canvas != null) BuildButton();
            Sync(m);
            UpdateFocus(m);
        }

        // ---------------------------------------------------------------- objects in the world

        private void Rebuild(Match m)
        {
            foreach (var mk in _markers) if (mk.Go != null) Destroy(mk.Go);
            _markers.Clear();
            _built = m;
            for (int i = 0; i < m.Clues.Count; i++)
            {
                var c = m.Clues[i];
                if (c.NeedsWitness) continue;                    // behaviour clues are seen, not picked up
                var model = c.Clue.Type switch
                {
                    "document" => documentModel, "photo" => photoModel, "physical" => physicalModel, _ => recordingModel,
                };
                _markers.Add(Spawn(m, model, c.RoomId, "clue:" + c.Clue.Id, i, true));
            }
            for (int i = 0; i < m.Components.Count; i++)
                _markers.Add(Spawn(m, itemModel, m.Components[i].RoomId, "item:" + m.Components[i].ItemId, i, false));
        }

        private Marker Spawn(Match m, GameObject model, string roomId, string key, int index, bool clue)
        {
            var room = m.Map.Room(roomId);
            var pos = Spot(m, room, key);
            GameObject go = model != null ? Instantiate(model, pos, Quaternion.Euler(0, Hash(key, 3) * 360f, 0), transform) : new GameObject(key);
            go.name = key;
            if (!clue) go.transform.localScale = Vector3.one * 0.7f;
            var g = glow != null ? glow : ClueGlowSettings.Load();
            if (model != null && g != null && (clue || g.items)) ClueGlow.Attach(go, g, playerCamera);
            return new Marker { Index = index, IsClue = clue, Go = go, Focus = pos + Vector3.up * 0.25f };
        }

        /// <summary>A stable spot for a thing in a room: near a wall, clear of doors (sim space -> Unity).</summary>
        private static Vector3 Spot(Match m, HollowLaws.Sim.World.Room room, string key)
        {
            for (int attempt = 0; attempt < 40; attempt++)
            {
                float t = Hash(key, attempt * 2 + 1), side = Mathf.Floor(Hash(key, attempt * 2 + 2) * 4f);
                float x = room.X + 0.7f + t * (room.W - 1.4f), y = room.Y + 0.7f + t * (room.D - 1.4f);
                if (side == 0) y = room.Y + 0.55f; else if (side == 1) y = room.Y + room.D - 0.55f;
                else if (side == 2) x = room.X + 0.55f; else x = room.X + room.W - 0.55f;
                bool clear = true;
                foreach (var d in room.Doors)
                    if (Vector2.Distance(new Vector2(d.Def.Pos[0], d.Def.Pos[1]), new Vector2(x, y)) < 1.6f) { clear = false; break; }
                if (room.Id == "room.stairwell" || room.Id == "room.matron_office")
                    if (x < 42f && y > 2.3f) clear = false;     // the stair and its opening
                // never inside or against furniture (the sim's footprints, grown by a walker's radius)
                if (clear && m.Map.Blocked(new HollowLaws.Sim.Core.Vec2(x, y, room.Floor))) clear = false;
                if (clear) return SimSpace.ToUnity(new HollowLaws.Sim.Core.Vec2(x, y, room.Floor)) + Vector3.up * 0.002f;
            }
            return SimSpace.ToUnity(room.Center);
        }

        private static float Hash(string s, int salt)
        {
            uint h = 2166136261u ^ (uint)salt * 16777619u;
            foreach (char ch in s) { h ^= ch; h *= 16777619u; }
            return (h % 10007u) / 10007f;
        }

        /// <summary>Found clues and taken or delivered items leave the world.</summary>
        private void Sync(Match m)
        {
            foreach (var mk in _markers)
            {
                if (mk.Go == null) continue;
                bool gone = mk.IsClue ? m.Clues[mk.Index].Found : (m.Components[mk.Index].CarriedBy != null || m.Components[mk.Index].Delivered);
                bool hidden = mk.IsClue && !m.Clues[mk.Index].AvailableFromStart;    // the hidden Law's clues appear at its reveal
                bool show = !gone && !hidden;
                if (mk.Go.activeSelf != show) mk.Go.SetActive(show);
            }
        }

        /// <summary>Where a still-unread clue for this Law lies (the tutorial points at it).</summary>
        public bool TryClueOf(string lawId, out Vector3 at)
        {
            var m = runner != null ? runner.Match : null;
            foreach (var mk in _markers)
                if (m != null && mk.IsClue && mk.Go != null && mk.Go.activeSelf && m.Clues[mk.Index].LawId == lawId) { at = mk.Focus; return true; }
            at = Vector3.zero;
            return false;
        }

        /// <summary>Where a binding item still lies (the tutorial points at it).</summary>
        public bool TryItem(out Vector3 at)
        {
            foreach (var mk in _markers) if (!mk.IsClue && mk.Go != null && mk.Go.activeSelf) { at = mk.Focus; return true; }
            at = Vector3.zero;
            return false;
        }

        /// <summary>Test only: where the first readable clue lies (for -readtest).</summary>
        public bool TryFirstClue(out Vector3 at)
        {
            foreach (var mk in _markers) if (mk.IsClue && mk.Go != null && mk.Go.activeSelf) { at = mk.Focus; return true; }
            at = Vector3.zero;
            return false;
        }

        // ---------------------------------------------------------------- the button on the object

        private void BuildButton()
        {
            _button = Ui.Img("CasePrompt", hud.Canvas, hud.DiscSprite, WardenHud.Glass);
            _button.sizeDelta = new Vector2(170, 170);
            // it sits on the object (WorldPrompt), kept in the middle band of the screen: when it floated freely it once
            // landed on the stick or the crouch button and could not be tapped
            Ui.Anchor(_button, new Vector2(1f, 0.5f), new Vector2(-330f, 60f), new Vector2(170, 170));
            _group = _button.gameObject.AddComponent<CanvasGroup>();
            _group.alpha = 0f;
            _group.blocksRaycasts = false;
            Ui.Img("Ring", _button, hud.RingSprite, new Color(1, 1, 1, 0.75f), stretch: true);
            _icon = Ui.Img("Icon", _button, icRead, WardenHud.Line, inset: 0.26f).GetComponent<Image>();
            _label = Ui.Label("Label", _button, hud.font, "READ", 30, TextAnchor.UpperCenter, WardenHud.Amber);
            Ui.Anchor((RectTransform)_label.transform, new Vector2(0.5f, 0f), new Vector2(0, -30), new Vector2(260, 40));
            Ui.AddButton(_button, Use);
            hud.RegisterButton(_button);
        }

        private void UpdateFocus(Match m)
        {
            if (_button == null || playerCamera == null) return;
            _focus = null;
            float best = float.MaxValue;
            var cam = playerCamera.transform;
            foreach (var mk in _markers)
            {
                if (mk.Go == null || !mk.Go.activeSelf) continue;
                var to = mk.Focus - cam.position;
                float d = to.magnitude;
                if (d > reach || !WorldPrompt.Sees(playerCamera, mk.Focus, reach, 50f, 0.5f)) continue;   // not through walls
                if (d < best) { best = d; _focus = mk; }
            }
            bool show = _focus != null && !hud.SettingsOpen;
            if (show) show = WorldPrompt.Place(_button, playerCamera, _focus.Focus, hud.DoorPrompt);   // on the thing, clear of the thumbs
            _alpha = Mathf.MoveTowards(_alpha, show ? 1f : 0f, Time.unscaledDeltaTime * 6f);
            _group.alpha = _alpha;
            _group.blocksRaycasts = _alpha > 0.5f;
            if (!show) return;
            _icon.sprite = _focus.IsClue ? icRead : icTake;
            _label.text = _focus.IsClue ? "READ" : "TAKE";
        }

        private void Use()
        {
            var mk = _focus;
            var m = runner != null ? runner.Match : null;
            if (mk == null || m == null) return;
            string me = runner.LocalPlayerId;
            if (mk.IsClue)
            {
                runner.Command(new MatchCommand(CommandKind.Inspect, me, index: mk.Index));
                Haptics.Tap();
            }
            else if (m.MarkedLaws.Count == 0 && !m.HiddenLawRevealed)
                Hint?.Invoke("You don't know what this is for yet. Mark a Law on the case board first.");
            else Hint?.Invoke("Carry it to her lair. You take it as you pass.");
        }
    }
}
