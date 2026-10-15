using HollowLaws.Game.Perf;
using HollowLaws.Game.Player;
using HollowLaws.Game.Sim;
using UnityEngine;
using UnityEngine.UI;

namespace HollowLaws.Game.Case
{
    /// <summary>
    /// How a case works, on the case file you read before going in (owner 2026-10-14: "getting clues like salt on a door
    /// but I don't know what to do with it"; 2026-10-15: "it's very hard to get what I have to do"). Three cards of two
    /// plain steps each, typed on aged paper: find and work out her Laws; test and mark them; bind her and get out.
    /// Shown by itself at the start of your first real case (skippable); "How to play" in the case panel opens it again.
    /// She sleeps for the first moments of a case, so reading it costs nothing.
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
        private int _page;
        private Text _pageHead, _pageNum, _nextLabel;
        private readonly Text[] _stepTexts = new Text[2];
        /// <summary>PlayerPrefs: the first real case has shown how a case works.</summary>
        public const string SeenKey = "hl.howto.seen.v1";
        private static readonly string[] Titles = { "FIND OUT HER LAWS", "TEST AND MARK THEM", "BIND HER, THEN GET OUT" };

        /// <summary>The card showing (0-2), for tests.</summary>
        public int Page => _page;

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
            if (PlayerPrefs.GetInt(SeenKey, 0) == 1) return;    // once; the case panel's "How to play" brings it back
            PlayerPrefs.SetInt(SeenKey, 1);
            PlayerPrefs.Save();
            Show();
        }

        public void Show()
        {
            if (_root != null) return;
            Open = true;
            _root = new GameObject("Briefing", typeof(RectTransform));
            _root.transform.SetParent(hud.Canvas, false);
            var root = (RectTransform)_root.transform;
            root.SetAsLastSibling();
            Ui.Stretch(root);
            var dim = Ui.Img("Dim", root, null, new Color(0, 0, 0, 0.82f), stretch: true);
            dim.GetComponent<Image>().raycastTarget = true;
            Ui.AddButton(dim, Next);

            var sheet = new GameObject("Sheet", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            sheet.transform.SetParent(root, false);
            Ui.Anchor((RectTransform)sheet.transform, new Vector2(0.5f, 0.5f), new Vector2(0, 30), new Vector2(1240, 760));
            sheet.texture = paper;
            sheet.color = new Color(0.93f, 0.9f, 0.82f);
            sheet.transform.localRotation = Quaternion.Euler(0, 0, -0.8f);
            sheet.raycastTarget = false;
            var s = (RectTransform)sheet.transform;

            var head = Ui.Label("Head", s, typed, "HOW A CASE WORKS  ·  SALTMARSH SANATORIUM", 30, TextAnchor.UpperLeft, new Color(0.15f, 0.12f, 0.1f));
            Ui.Anchor((RectTransform)head.transform, new Vector2(0, 1), new Vector2(620, -64), new Vector2(1080, 50));
            var sub = Ui.Label("Sub", s, handwriting, "Something is still on the wards. It has rules. Learn them, and you can bind it.", 38, TextAnchor.UpperLeft, new Color(0.1f, 0.12f, 0.3f));
            Ui.Anchor((RectTransform)sub.transform, new Vector2(0, 1), new Vector2(620, -118), new Vector2(1080, 60));
            _pageHead = Ui.Label("Title", s, typed, "", 48, TextAnchor.UpperLeft, new Color(0.45f, 0.12f, 0.08f));
            Ui.Anchor((RectTransform)_pageHead.transform, new Vector2(0, 1), new Vector2(620, -220), new Vector2(1080, 70));
            for (int i = 0; i < 2; i++)
            {
                var t = Ui.Label("Step" + i, s, typed, "", 32, TextAnchor.UpperLeft, new Color(0.13f, 0.11f, 0.09f));
                Ui.Anchor((RectTransform)t.transform, new Vector2(0, 1), new Vector2(620, -330 - i * 150), new Vector2(1080, 140));
                t.horizontalOverflow = HorizontalWrapMode.Wrap;
                t.lineSpacing = 1.12f;
                _stepTexts[i] = t;
            }
            _pageNum = Ui.Label("Page", s, typed, "", 26, TextAnchor.LowerRight, new Color(0.15f, 0.12f, 0.1f, 0.6f));
            Ui.Anchor((RectTransform)_pageNum.transform, new Vector2(1, 0), new Vector2(-120, 60), new Vector2(200, 40));

            var skip = Ui.Img("Skip", root, hud.RoundedSprite, new Color(1, 1, 1, 0.12f), sliced: true);
            Ui.Anchor(skip, new Vector2(0.5f, 0f), new Vector2(-250, 70), new Vector2(300, 86));
            var sl = Ui.Label("Label", skip, hud.font, "SKIP", 32, TextAnchor.MiddleCenter, Color.white);
            Ui.Stretch((RectTransform)sl.transform);
            Ui.AddButton(skip, Close);
            var next = Ui.Img("Next", root, hud.RoundedSprite, WardenHud.Amber, sliced: true);
            Ui.Anchor(next, new Vector2(0.5f, 0f), new Vector2(250, 70), new Vector2(300, 86));
            _nextLabel = Ui.Label("Label", next, hud.font, "NEXT", 32, TextAnchor.MiddleCenter, new Color(0.08f, 0.06f, 0.03f));
            Ui.Stretch((RectTransform)_nextLabel.transform);
            Ui.AddButton(next, Next);
            _page = 0;
            ShowPage();
        }

        /// <summary>The next card, or in after the last one.</summary>
        public void Next()
        {
            if (_root == null) return;
            if (_page >= Titles.Length - 1) { Close(); return; }
            _page++;
            ShowPage();
        }

        private void ShowPage()
        {
            _pageHead.text = Titles[_page];
            for (int i = 0; i < 2; i++) _stepTexts[i].text = $"{_page * 2 + i + 1}.  {Steps[_page * 2 + i]}";
            _pageNum.text = $"{_page + 1} / {Titles.Length}";
            _nextLabel.text = _page == Titles.Length - 1 ? "GO IN" : "NEXT";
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
