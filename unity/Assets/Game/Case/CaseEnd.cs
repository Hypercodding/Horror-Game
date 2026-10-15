using HollowLaws.Game.Maps;
using HollowLaws.Game.Player;
using HollowLaws.Game.Sim;
using HollowLaws.Sim;
using HollowLaws.Sim.Model;
using UnityEngine;
using UnityEngine.UI;

namespace HollowLaws.Game.Case
{
    /// <summary>
    /// How a case ends, in the same cold voice as the capture: you got out (she is bound); she took you (after the capture
    /// has played: CaughtView.CaptureFinished); or dawn came first. Then: try again (a new case: new Laws, new lair) or back
    /// to the office. Reads the sim's outcome; decides nothing.
    /// </summary>
    public sealed class CaseEnd : MonoBehaviour
    {
        public SimRunner runner;
        public Font font, fontBold;

        private bool _shown;
        private float _startTime;

        private void Start()
        {
            _startTime = Time.time;
            if (runner != null) runner.EventRaised += OnEvent;
            CaughtView.CaptureFinished += OnTaken;
        }

        private void OnDestroy()
        {
            if (runner != null) runner.EventRaised -= OnEvent;
            CaughtView.CaptureFinished -= OnTaken;
        }

        private void OnEvent(SimEvent e)
        {
            if (_shown) return;
            var m = runner.Match;
            if (e.Kind == "escaped" && e.Actor == runner.LocalPlayerId)
                Show("BOUND", "You got out of Saltmarsh. Behind you, the ward is quiet for the first time in forty years.", m, true);
            else if (e.Kind == "match_end" && e.Detail == "TimedOut")
                Show("DAWN", "The light came and she was still there. The case stays open.", m, false);
            else if (e.Kind == "match_end" && e.Detail == "Bound")
                // the crew bound her and got out while you were down (or away): the case is won, without you at the door
                Show("BOUND", "Your crew bound her and got out. You did not walk out with them.", m, true);
            else if (e.Kind == "match_end" && e.Detail == "Wiped")
                Invoke(nameof(OnTaken), 4f);                // after the capture has played (CaughtView usually says it first)
        }

        /// <summary>Test only (-endtest): show the end screen as if she had taken you.</summary>
        public void TestShow() => OnTaken();

        /// <summary>True once the end screen is up.</summary>
        public bool Shown => _shown;

        private void OnTaken()
        {
            if (_shown) return;
            Show("TAKEN", "The Matron finished her round. Nobody signed the ledger after you.", runner.Match, false);
        }

        private void Show(string title, string line, Match m, bool won)
        {
            _shown = true;
            var go = new GameObject("CaseEnd", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(transform, false);
            var c = go.GetComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = 200;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 1f;
            var root = (RectTransform)go.transform;
            var bg = Ui.Img("Black", root, null, new Color(0, 0, 0, won ? 0.88f : 0.96f), stretch: true);
            bg.GetComponent<Image>().raycastTarget = true;
            var t = Ui.Label("Title", root, fontBold, title, 120, TextAnchor.MiddleCenter, won ? WardenHud.Amber : new Color(0.75f, 0.12f, 0.1f));
            Ui.Anchor((RectTransform)t.transform, new Vector2(0.5f, 0.5f), new Vector2(0, 230), new Vector2(1600, 150));
            var l = Ui.Label("Line", root, font, line, 34, TextAnchor.MiddleCenter, new Color(0.85f, 0.82f, 0.75f));
            Ui.Anchor((RectTransform)l.transform, new Vector2(0.5f, 0.5f), new Vector2(0, 110), new Vector2(1500, 90));
            l.horizontalOverflow = HorizontalWrapMode.Wrap;
            if (m != null)
            {
                int clues = 0; foreach (var cl in m.Clues) if (cl.Found) clues++;
                int minutes = Mathf.FloorToInt((Time.time - _startTime) / 60f), seconds = Mathf.FloorToInt(Time.time - _startTime) % 60;
                string laws = string.Join("   ·   ", System.Linq.Enumerable.Select(m.Laws, x => (m.MarkedLaws.Contains(x.Def.Id) ? "" : "unmarked: ") + x.Def.Name));
                var s = Ui.Label("Stats", root, font, $"{minutes}:{seconds:00}   ·   clues {clues}   ·   wrong marks {m.WrongMarks}\nHer Laws were:  {laws}", 26, TextAnchor.MiddleCenter, new Color(1, 1, 1, 0.55f));
                Ui.Anchor((RectTransform)s.transform, new Vector2(0.5f, 0.5f), new Vector2(0, 0), new Vector2(1700, 110));
                s.horizontalOverflow = HorizontalWrapMode.Wrap;
            }
            var rounded = HudSprites.RoundedRect(96, 28);
            bool tutorial = TutorialGuide.Active;
            if (runner != null && runner.Net != null)
            {
                // online: the room goes back to its lobby for the next case (the host starts it); or leave the crew
                Button(root, rounded, "BACK TO LOBBY", new Vector2(-260, -200), true, () =>
                {
                    OfficeReturn.ToLobby = true;
                    SceneFlow.Go(MapKeys.Office, "Back to the lobby");
                });
                Button(root, rounded, "LEAVE ROOM", new Vector2(260, -200), false, () =>
                {
                    HollowLaws.Game.Online.NetService.Instance?.LeaveRoom();
                    SceneFlow.Go(MapKeys.Office, "Back to the office");
                });
            }
            else
            {
                Button(root, rounded, won ? (tutorial ? "PLAY A REAL CASE" : "ANOTHER CASE") : "TRY AGAIN", new Vector2(-260, -200), true, () =>
                {
                    // after the tutorial, the real thing: three Laws, she wakes on her own
                    if (won && tutorial) GameSession.Mode = GameMode.Solo;
                    SceneFlow.Go(MapKeys.Playable, "Saltmarsh Sanatorium  ·  a new case");
                });
                Button(root, rounded, "OFFICE", new Vector2(260, -200), false, () => SceneFlow.Go(MapKeys.Office, "Back to the office"));
            }
            Time.timeScale = 1f;
        }

        private void Button(RectTransform root, Sprite sprite, string text, Vector2 pos, bool primary, System.Action onClick)
        {
            var b = Ui.Img(text, root, sprite, primary ? WardenHud.Amber : new Color(1, 1, 1, 0.12f), sliced: true);
            Ui.Anchor(b, new Vector2(0.5f, 0.5f), pos, new Vector2(440, 104));
            var l = Ui.Label("Label", b, fontBold, text, 40, TextAnchor.MiddleCenter, primary ? new Color(0.08f, 0.06f, 0.03f) : Color.white);
            Ui.Stretch((RectTransform)l.transform);
            // a clear answer to the tap, and one tap only (a second tap must not start a second load)
            bool pressed = false;
            Ui.AddButton(b, () => { if (pressed) return; pressed = true; l.text = "LOADING…"; onClick(); });
        }
    }
}
