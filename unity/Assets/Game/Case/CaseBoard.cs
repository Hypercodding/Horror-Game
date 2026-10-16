using System.Collections.Generic;
using System.Linq;
using HollowLaws.Game.Player;
using HollowLaws.Game.Sim;
using HollowLaws.Sim;
using HollowLaws.Sim.Model;
using UnityEngine;
using UnityEngine.UI;

namespace HollowLaws.Game.Case
{
    /// <summary>
    /// The case, as the player handles it:
    ///   - a clue card when you read something (the clue's own words, on paper), filed to the board
    ///   - the case board (a button by the map): what you have found on the left, every Law she might obey on the right;
    ///     mark the ones you believe. The sim judges (Match.MarkLaw): a wrong mark rules that Law out and makes her
    ///     angrier. One Law stays hidden until its sign (about ten minutes in).
    ///   - short lines at the top for what just happened (an item taken, her lair found, the binding)
    /// The board never says which clue points to which Law: deducing that is the game. Decoys are in the evidence too.
    /// </summary>
    public sealed class CaseBoard : MonoBehaviour
    {
        public SimRunner runner;
        public WardenHud hud;
        public CaseView view;
        public ClueInspect inspect;
        public Sprite icBoard, icClose, icCheck;
        public AudioSource paperSource;
        public AudioClip paperClip, wrongClip;

        public static bool Open { get; private set; }

        private RectTransform _panel, _evidence, _laws, _card;
        private Text _cardTitle, _cardText, _toast, _status;
        private CanvasGroup _toastGroup;
        private RectTransform _toastBar;
        private float _toastUntil, _cardUntil;
        private readonly List<(string law, Image tick, Text name, Image row)> _rows = new List<(string, Image, Text, Image)>();
        private readonly List<string> _found = new List<string>();
        private Match _match;

        private static readonly Color Paper = new Color(0.86f, 0.82f, 0.72f, 0.98f), Ink = new Color(0.1f, 0.08f, 0.06f);

        private void Start()
        {
            if (runner != null) runner.EventRaised += OnEvent;
            if (view != null) view.Hint = Toast;
            CaughtView.CaptureFinished += CloseAll;
            StartCoroutine(BuildWhenReady());
        }

        private void OnDestroy()
        {
            if (runner != null) runner.EventRaised -= OnEvent;
            CaughtView.CaptureFinished -= CloseAll;
            Open = false;
        }

        private System.Collections.IEnumerator BuildWhenReady()
        {
            while (hud == null || hud.Canvas == null) yield return null;
            hud.RoundButton("CaseBoard", hud.Canvas, new Vector2(1, 1), new Vector2(-312, -80), 96, icBoard, ShowBoard);
            BuildToast();
            BuildCard();
        }

        // ---------------------------------------------------------------- events

        private void OnEvent(SimEvent e)
        {
            var m = runner.Match;
            if (m != _match) { _match = m; _found.Clear(); }
            string me = runner.LocalPlayerId;
            switch (e.Kind)
            {
                case "clue_found":
                    string clueId = e.Detail?.Split(' ')[0] ?? "";
                    var placed = m.Clues.FirstOrDefault(c => c.Clue.Id == clueId);
                    if (placed == null) break;
                    _found.Add(placed.Clue.Text);
                    string where = m.Map.Room(placed.RoomId).Def.Name;
                    string title = placed.NeedsWitness ? "YOU SAW IT  ·  in the " + where : Heading(placed.Clue.Type) + "  ·  found in the " + where;
                    if (e.Actor == me && !placed.NeedsWitness && inspect != null)
                        inspect.Show(placed, where, m.Content.Laws.TryGetValue(placed.LawId, out var law) ? law.TestHint : null);   // the thing itself, in your hands
                    else if (e.Actor == me || placed.NeedsWitness) ShowCard(title, placed.Clue.Text);
                    // a teammate's find: their radio line says it (TeamRadio)
                    break;
                case "law_marked": Toast("Marked on the board: " + LawName(m, e.Detail)); Refresh(); break;
                case "wrong_mark":
                    Toast("Wrong. " + LawName(m, e.Detail) + " is ruled out, and she is angrier.");
                    if (paperSource != null && wrongClip != null) paperSource.PlayOneShot(wrongClip, 0.8f);
                    Refresh();
                    break;
                case "hidden_law_reveal": Toast("Something has changed in the building. A hidden Law can be named now."); break;
                case "component_picked": if (e.Actor == me) Toast("You took the " + ItemName(m, e.Detail) + ". Bring it to her lair."); break;
                case "component_delivered": Toast("The " + ItemName(m, e.Detail) + " is in the lair."); break;
                case "anchor_found": Toast("This is where she sleeps. Her lair: " + m.Map.Room(m.LairRoomId).Def.Name + "."); break;
                case "binding_started": Toast("The binding has begun. Stay in the room."); break;
                case "escaped": if (e.Actor == me) CloseAll(); break;
                case "injured": if (e.Actor == me) { if (inspect != null) inspect.Close(); Toast("You are hurt. Another hit and she has you."); } break;
                case "downed": if (e.Actor == me && inspect != null) inspect.Close(); break;
            }
        }

        private static string Heading(string type) => type switch
        {
            "document" => "A FILE", "photo" => "A PHOTOGRAPH", "physical" => "SOMETHING LEFT BEHIND",
            "recording" => "A RECORDING", "radio" => "THE RADIO", "behaviour" => "YOU SAW IT", _ => "EVIDENCE",
        };

        private static string LawName(Match m, string id) => id != null && m.Content.Laws.TryGetValue(id, out var l) ? "\"" + l.Name + "\"" : "that Law";
        private static string ItemName(Match m, string id) => id != null && m.Content.Items.TryGetValue(id, out var i) ? i.Name.ToLowerInvariant() : "item";

        // ---------------------------------------------------------------- the clue card

        private void BuildCard()
        {
            _card = Ui.Img("ClueCard", hud.Canvas, hud.RoundedSprite, Paper, sliced: true);
            Ui.Anchor(_card, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1100, 480));
            _cardTitle = Ui.Label("Title", _card, hud.font, "", 30, TextAnchor.UpperLeft, new Color(0.55f, 0.12f, 0.1f));
            Ui.Anchor((RectTransform)_cardTitle.transform, new Vector2(0, 1), new Vector2(520, -60), new Vector2(960, 50));
            _cardText = Ui.Label("Text", _card, hud.font, "", 40, TextAnchor.UpperLeft, Ink);
            Ui.Anchor((RectTransform)_cardText.transform, new Vector2(0, 1), new Vector2(520, -230), new Vector2(960, 260));
            _cardText.horizontalOverflow = HorizontalWrapMode.Wrap;
            var hint = Ui.Label("Hint", _card, hud.font, "Filed to the case board.  Tap to close.", 24, TextAnchor.LowerRight, new Color(0.1f, 0.08f, 0.06f, 0.55f));
            Ui.Anchor((RectTransform)hint.transform, new Vector2(1, 0), new Vector2(-300, 40), new Vector2(560, 40));
            Ui.AddButton(_card, () => _card.gameObject.SetActive(false));
            _card.gameObject.SetActive(false);
        }

        private void ShowCard(string title, string text)
        {
            if (_card == null) return;
            _cardTitle.text = title;
            _cardText.text = text;
            _card.gameObject.SetActive(true);
            _card.SetAsLastSibling();
            _cardUntil = Time.unscaledTime + 7f;     // never left over the screen while she is coming: it files itself
            if (paperSource != null && paperClip != null) paperSource.PlayOneShot(paperClip, 1f);
        }

        // ---------------------------------------------------------------- toasts

        private void BuildToast()
        {
            var bar = Ui.Img("Toast", hud.Canvas, hud.RoundedSprite, new Color(0.04f, 0.045f, 0.05f, 0.82f), sliced: true);
            Ui.Anchor(bar, new Vector2(0.5f, 1f), new Vector2(0, -HudLayout.ToastY(TutorialGuide.Active)), new Vector2(1100, HudLayout.ToastH));   // below the tutorial card
            _toastBar = bar;
            _toastGroup = bar.gameObject.AddComponent<CanvasGroup>();
            _toastGroup.alpha = 0f;
            _toastGroup.blocksRaycasts = false;
            _toast = Ui.Label("Text", bar, hud.font, "", 30, TextAnchor.MiddleCenter, new Color(1, 1, 1, 0.92f));
            var tr = (RectTransform)_toast.transform;
            Ui.Stretch(tr);
            tr.offsetMin = new Vector2(24, 4); tr.offsetMax = new Vector2(-24, -4);
            _toast.horizontalOverflow = HorizontalWrapMode.Wrap;
            _toast.resizeTextForBestFit = true; _toast.resizeTextMinSize = 22; _toast.resizeTextMaxSize = 30;   // narrower beside the case panel
        }

        private void CloseAll()
        {
            if (inspect != null) inspect.Close();
            if (_card != null) _card.gameObject.SetActive(false);
            if (_panel != null) _panel.gameObject.SetActive(false);
            if (_toastGroup != null) _toastGroup.alpha = 0f;
            _toastUntil = 0f;
            Open = false;
        }

        public void Toast(string text)
        {
            if (_toast == null) return;
            _toast.text = text;
            _toastUntil = Time.unscaledTime + 4.5f;
        }

        private void Update()
        {
            if (_card != null && _card.gameObject.activeSelf && Time.unscaledTime > _cardUntil) _card.gameObject.SetActive(false);
            if (_toastGroup != null && (_toastGroup.alpha > 0f || Time.unscaledTime < _toastUntil))
                HudLayout.Apply(_toastBar, HudLayout.FitTop(HudLayout.Current, HudLayout.ToastY(TutorialGuide.Active), HudLayout.ToastH, 1100f, HudLayout.PanelShown), HudLayout.Current);
            if (_toastGroup != null)
                _toastGroup.alpha = Mathf.MoveTowards(_toastGroup.alpha, Time.unscaledTime < _toastUntil ? 1f : 0f, Time.unscaledDeltaTime * 3f);
        }

        // ---------------------------------------------------------------- the board

        private void ShowBoard()
        {
            if (runner == null || runner.Match == null) return;
            if (_panel == null) BuildBoard(runner.Match);
            Refresh();
            _panel.gameObject.SetActive(true);
            _panel.SetAsLastSibling();
            Open = true;
            if (paperSource != null && paperClip != null) paperSource.PlayOneShot(paperClip, 0.8f);
        }

        private void HideBoard()
        {
            _panel.gameObject.SetActive(false);
            Open = false;
        }

        private void BuildBoard(Match m)
        {
            _panel = Ui.Img("CaseBoardPanel", hud.Canvas, null, new Color(0.02f, 0.02f, 0.025f, 0.97f), stretch: true);
            _panel.GetComponent<Image>().raycastTarget = true;
            var title = Ui.Label("Title", _panel, hud.font, "Case board", 48, TextAnchor.MiddleLeft, Color.white);
            Ui.Anchor((RectTransform)title.transform, new Vector2(0, 1), new Vector2(380, -70), new Vector2(640, 60));
            _status = Ui.Label("Status", _panel, hud.font, "", 26, TextAnchor.MiddleLeft, WardenHud.Amber);
            Ui.Anchor((RectTransform)_status.transform, new Vector2(0, 1), new Vector2(560, -122), new Vector2(1000, 40));
            var close = Ui.Img("Close", _panel, hud.DiscSprite, WardenHud.Glass);
            Ui.Anchor(close, new Vector2(1, 1), new Vector2(-80 - HudLayout.Current.SafeRight, -80), new Vector2(96, 96));   // off a cutout
            Ui.Img("Ring", close, hud.RingSprite, new Color(1, 1, 1, 0.55f), stretch: true);
            Ui.Img("Icon", close, icClose, WardenHud.Line, inset: 0.3f);
            Ui.AddButton(close, HideBoard);

            var evHead = Ui.Label("EvidenceHead", _panel, hud.font, "WHAT YOU HAVE FOUND", 24, TextAnchor.MiddleLeft, WardenHud.Amber);
            Ui.Anchor((RectTransform)evHead.transform, new Vector2(0, 1), new Vector2(380, -190), new Vector2(640, 36));
            _evidence = new GameObject("Evidence", typeof(RectTransform)).GetComponent<RectTransform>();
            _evidence.SetParent(_panel, false);
            Ui.Anchor(_evidence, new Vector2(0, 1), new Vector2(420, -560), new Vector2(760, 700));

            var lawHead = Ui.Label("LawHead", _panel, hud.font, "WHAT SHE MIGHT OBEY  (tap to mark)", 24, TextAnchor.MiddleLeft, WardenHud.Amber);
            Ui.Anchor((RectTransform)lawHead.transform, new Vector2(0, 1), new Vector2(1240, -190), new Vector2(760, 36));
            _laws = new GameObject("Laws", typeof(RectTransform)).GetComponent<RectTransform>();
            _laws.SetParent(_panel, false);
            Ui.Anchor(_laws, new Vector2(0, 1), new Vector2(1280, -560), new Vector2(840, 700));
            var pool = m.Body.LawPool.Where(id => m.Content.Laws.ContainsKey(id)).ToList();
            for (int i = 0; i < pool.Count; i++)
            {
                string id = pool[i];
                var row = Ui.Img(id, _laws, hud.RoundedSprite, new Color(1, 1, 1, 0.06f), sliced: true);
                Ui.Anchor(row, new Vector2(0, 1), new Vector2(420, -28 - i * 58), new Vector2(840, 52));
                var tick = Ui.Img("Tick", row, icCheck, WardenHud.Amber, inset: -1f).GetComponent<Image>();
                Ui.Anchor((RectTransform)tick.transform, new Vector2(0, 0.5f), new Vector2(30, 0), new Vector2(30, 30));
                var name = Ui.Label("Name", row, hud.font, m.Content.Laws[id].Name, 28, TextAnchor.MiddleLeft, new Color(1, 1, 1, 0.9f));
                Ui.Anchor((RectTransform)name.transform, new Vector2(0, 0.5f), new Vector2(430, 0), new Vector2(760, 50));
                Ui.AddButton(row, () => Mark(id));
                _rows.Add((id, tick, name, row.GetComponent<Image>()));
            }
            _panel.gameObject.SetActive(false);
        }

        private void Mark(string lawId)
        {
            var m = runner.Match;
            if (m == null || m.MarkedLaws.Contains(lawId) || (m.BoardConfidence.TryGetValue(lawId, out var v) && v < 0f)) return;
            runner.Command(new MatchCommand(CommandKind.MarkLaw, runner.LocalPlayerId, lawId));
        }

        private void Refresh()
        {
            var m = runner?.Match;
            if (m == null || _panel == null) return;
            foreach (Transform t in _evidence) Destroy(t.gameObject);
            var found = m.Clues.Where(c => c.Found).ToList();
            if (found.Count == 0)
            {
                var none = Ui.Label("None", _evidence, hud.font, "Nothing yet. Search the rooms: files, photographs, things left behind.", 28, TextAnchor.UpperLeft, new Color(1, 1, 1, 0.5f));
                Ui.Anchor((RectTransform)none.transform, new Vector2(0, 1), new Vector2(380, -40), new Vector2(760, 80));
                none.horizontalOverflow = HorizontalWrapMode.Wrap;
            }
            float y = -10f;
            foreach (var c in found.Take(6))
            {
                var card = Ui.Img("Clue", _evidence, hud.RoundedSprite, Paper, sliced: true);
                var text = Ui.Label("Text", card, hud.font, (c.NeedsWitness ? "You saw it: " : m.Map.Room(c.RoomId).Def.Name + ": ") + c.Clue.Text, 22, TextAnchor.MiddleLeft, Ink);
                text.horizontalOverflow = HorizontalWrapMode.Wrap;
                Ui.Anchor((RectTransform)text.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(720, 96));
                Ui.Anchor(card, new Vector2(0, 1), new Vector2(380, y - 55), new Vector2(760, 106));
                y -= 116f;
            }
            int needed = m.Laws.Count;
            int marked = m.MarkedLaws.Count;
            _status.text = $"Laws marked {marked}/{needed}" + (m.HiddenLawRevealed ? "" : "   ·   one Law is still hidden: wait for its sign") +
                           (m.WrongMarks > 0 ? $"   ·   wrong marks {m.WrongMarks}" : "");
            foreach (var r in _rows)
            {
                bool isMarked = m.MarkedLaws.Contains(r.law);
                bool ruledOut = m.BoardConfidence.TryGetValue(r.law, out var v) && v < 0f;
                r.tick.enabled = isMarked;
                r.name.color = ruledOut ? new Color(1, 1, 1, 0.25f) : isMarked ? WardenHud.Amber : new Color(1, 1, 1, 0.9f);
                r.row.color = isMarked ? new Color(0.91f, 0.64f, 0.24f, 0.16f) : new Color(1, 1, 1, ruledOut ? 0.02f : 0.06f);
            }
        }
    }
}
