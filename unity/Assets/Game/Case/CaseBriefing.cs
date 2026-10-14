using HollowLaws.Game.Perf;
using HollowLaws.Game.Player;
using HollowLaws.Game.Sim;
using UnityEngine;
using UnityEngine.UI;

namespace HollowLaws.Game.Case
{
    /// <summary>
    /// The case file you read in the ambulance before going in (owner 2026-10-14: "getting clues like salt on a door but
    /// I don't know what to do with it; what's the actual use case?"). Six plain steps, typed on a sheet of aged paper:
    /// find what she left, work out her Laws, test a hunch with what the building holds, mark the Law on the board, carry
    /// what binds her to her lair, get out. She sleeps for the first moments of the case, so reading it costs nothing.
    /// Tap anywhere to begin; the board's "?" opens it again.
    /// </summary>
    public sealed class CaseBriefing : MonoBehaviour
    {
        public SimRunner runner;
        public WardenHud hud;
        public Font typed, handwriting;
        public Texture paper;

        public static bool Open { get; private set; }

        private GameObject _root;
        private bool _shownOnce;

        private static readonly string[] Steps =
        {
            "FIND what she left behind. Notes, photographs, tapes. Tap READ.",
            "WORK OUT her Laws: the rules she cannot break. Each clue points at one. Some lie.",
            "TEST a hunch with what the building holds: salt from the linen store, candles, the call bell, the valves in the baths.",
            "MARK a Law on the case board when you are sure. A wrong mark makes her angrier.",
            "BRING what binds her to her lair, then hold the room while the binding takes.",
            "GET OUT through the ambulance bay. If she sees you, run, or hide: under a bed, in a wardrobe.",
        };

        private void LateUpdate()
        {
            if (_shownOnce || runner == null || runner.Match == null || hud == null || hud.Canvas == null) return;
            _shownOnce = true;
            if (TutorialGuide.Active) return;                      // the tutorial guides you step by step instead
            if (LaunchOptions.Has("-casetest") || LaunchOptions.Has("-tour") || LaunchOptions.Has("-readtest") || LaunchOptions.Has("-hidetest")
                || LaunchOptions.Has("-stairtest") || LaunchOptions.Has("-inspecttest") || LaunchOptions.Has("-countertest")
                || LaunchOptions.Has("-takentest") || LaunchOptions.Has("-endtest") || LaunchOptions.Has("-teamtest") || LaunchOptions.Has("-looktest") || LaunchOptions.Has("-reportshots") || LaunchOptions.Has("-tutorialtest") || LaunchOptions.Has("-incidenttest")) return;
            Show();
        }

        public void Show()
        {
            if (_root != null) return;
            Open = true;
            _root = new GameObject("Briefing", typeof(RectTransform));
            _root.transform.SetParent(hud.Canvas, false);
            var root = (RectTransform)_root.transform;
            Ui.Stretch(root);
            var dim = Ui.Img("Dim", root, null, new Color(0, 0, 0, 0.82f), stretch: true);
            dim.GetComponent<Image>().raycastTarget = true;
            Ui.AddButton(dim, Close);

            var sheet = new GameObject("Sheet", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            sheet.transform.SetParent(root, false);
            Ui.Anchor((RectTransform)sheet.transform, new Vector2(0.5f, 0.5f), new Vector2(0, 10), new Vector2(1240, 900));
            sheet.texture = paper;
            sheet.color = new Color(0.93f, 0.9f, 0.82f);
            sheet.transform.localRotation = Quaternion.Euler(0, 0, -0.8f);
            sheet.raycastTarget = false;
            var s = (RectTransform)sheet.transform;

            var head = Ui.Label("Head", s, typed, "CASE 01  ·  SALTMARSH SANATORIUM", 34, TextAnchor.UpperLeft, new Color(0.15f, 0.12f, 0.1f));
            Ui.Anchor((RectTransform)head.transform, new Vector2(0, 1), new Vector2(620, -70), new Vector2(1080, 50));
            var sub = Ui.Label("Sub", s, handwriting, "Something is still on the wards. It has rules. Learn them, and you can bind it.", 40, TextAnchor.UpperLeft, new Color(0.1f, 0.12f, 0.3f));
            Ui.Anchor((RectTransform)sub.transform, new Vector2(0, 1), new Vector2(620, -130), new Vector2(1080, 60));
            for (int i = 0; i < Steps.Length; i++)
            {
                var t = Ui.Label("Step" + i, s, typed, $"{i + 1}.  {Steps[i]}", 27, TextAnchor.UpperLeft, new Color(0.13f, 0.11f, 0.09f));
                Ui.Anchor((RectTransform)t.transform, new Vector2(0, 1), new Vector2(620, -225 - i * 102), new Vector2(1080, 96));
                t.horizontalOverflow = HorizontalWrapMode.Wrap;
                t.lineSpacing = 1.1f;
            }
            var go = Ui.Label("Go", root, hud.font, "TAP TO GO IN", 30, TextAnchor.MiddleCenter, WardenHud.Amber);
            Ui.Anchor((RectTransform)go.transform, new Vector2(0.5f, 0f), new Vector2(0, 50), new Vector2(800, 50));
        }

        public void Close()
        {
            if (_root != null) Destroy(_root);
            _root = null;
            Open = false;
        }

        private void OnDisable() => Open = false;
    }
}
