using System.Collections.Generic;
using System.Text;
using HollowLaws.Game.Player;
using HollowLaws.Sim.Story;
using UnityEngine;
using UnityEngine.UI;

namespace HollowLaws.Game.Story
{
    /// <summary>
    /// Today's notebook (presentation only; the leads and their state are the sim's: StoryMatch.Leads). A NOTEBOOK
    /// button at the end of the task card opens a card listing the leads: the open ones most urgent first (each with
    /// where and by when), then the ones done, then the ones missed, each saying so. One tap on a lead reads it: what the
    /// clues you have mean, what could be changed, where and when, who can help or get in the way.
    /// Built in code (no prefabs). Text is built only when the card opens or the story's state changes while it is open,
    /// so a steady frame allocates nothing.
    /// </summary>
    public sealed class StoryNotebook : MonoBehaviour
    {
        public StoryStage stage;
        public Font font;

        public const int Rows = 6;
        private static readonly Color Paper = new Color(0.89f, 0.86f, 0.78f);
        private static readonly Color Ink = new Color(0.08f, 0.06f, 0.03f);
        private static readonly Color Red = new Color(0.55f, 0.14f, 0.1f);
        private static readonly Color Done = new Color(0.25f, 0.4f, 0.22f);
        private static readonly Color Grey = new Color(0.35f, 0.33f, 0.3f);

        private RectTransform _button, _modal, _box;
        private Text _buttonLabel, _head, _body;
        private readonly List<(RectTransform rect, Text label, Image img)> _rows = new List<(RectTransform, Text, Image)>();
        private RectTransform _back, _close;
        private readonly List<int> _order = new List<int>(8);
        private readonly List<int> _ranked = new List<int>(8);
        private readonly StringBuilder _sb = new StringBuilder(512);
        private int _lead = -1;
        private int _shownSig = int.MinValue, _shownCount = -1;
        private System.Func<bool> _backHandler;

        /// <summary>The notebook card is up (the HUD treats it as a card: no prompts, no nudge over it).</summary>
        public bool IsOpen => _modal != null && _modal.gameObject.activeSelf;
        public bool ButtonShown => _button != null && _button.gameObject.activeSelf;
        /// <summary>The lead being read (-1: the list).</summary>
        public int Reading => IsOpen ? _lead : -1;
        /// <summary>What the card shows (tests): the list's rows joined with '|', or the lead's head and text.</summary>
        public string CardText
        {
            get
            {
                if (!IsOpen) return "";
                if (_lead >= 0) return _head.text + "|" + _body.text;
                var s = new StringBuilder(_head.text);
                foreach (var r in _rows) if (r.rect.gameObject.activeSelf) s.Append('|').Append(r.label.text);
                return s.ToString();
            }
        }
        /// <summary>Rows listed now (tests).</summary>
        public int Listed { get { int n = 0; foreach (var r in _rows) if (r.rect.gameObject.activeSelf) n++; return n; } }

        /// <summary>Build the button (at the right end of <paramref name="taskCard"/>) and the card, under <paramref name="canvas"/>.</summary>
        public void Build(RectTransform canvas, RectTransform taskCard, Sprite rounded)
        {
            _button = Ui.Img("Notebook", taskCard, rounded, new Color(0.05f, 0.06f, 0.07f, 0.85f), sliced: true);
            _button.anchorMin = _button.anchorMax = new Vector2(1f, 0.5f);
            _button.pivot = new Vector2(0f, 0.5f);
            _button.anchoredPosition = new Vector2(14f, 0f);
            _button.sizeDelta = new Vector2(220f, 76f);
            var edge = Ui.Img("Edge", _button, null, WardenHud.Amber);
            edge.anchorMin = new Vector2(0, 0); edge.anchorMax = new Vector2(0, 1);
            edge.offsetMin = new Vector2(10, 14); edge.offsetMax = new Vector2(16, -14);
            _buttonLabel = Ui.Label("Label", _button, font, "NOTEBOOK", 26, TextAnchor.MiddleCenter, Paper);
            Ui.Stretch((RectTransform)_buttonLabel.transform);
            ((RectTransform)_buttonLabel.transform).offsetMin = new Vector2(20, 0);
            Ui.AddButton(_button, Toggle);
            if (stage.hud != null) stage.hud.RegisterButton(_button);
            _button.gameObject.SetActive(false);

            _modal = Ui.Img("NotebookModal", canvas, null, new Color(0, 0, 0, 0.6f), stretch: true);
            _modal.GetComponent<Image>().raycastTarget = true;
            if (stage.hud != null) stage.hud.RegisterButton(_modal);
            _box = Ui.Img("Page", _modal, rounded, new Color(0.88f, 0.84f, 0.74f, 0.97f), sliced: true);
            Ui.Anchor(_box, new Vector2(0.5f, 0.5f), new Vector2(0, 10), new Vector2(1240, 860));
            _head = Ui.Label("Head", _box, font, "", 30, TextAnchor.UpperLeft, Red);
            Ui.Anchor((RectTransform)_head.transform, new Vector2(0.5f, 1f), new Vector2(0, -46), new Vector2(1120, 44));
            _body = Ui.Label("Body", _box, font, "", 30, TextAnchor.UpperLeft, Ink);
            Ui.Anchor((RectTransform)_body.transform, new Vector2(0.5f, 1f), new Vector2(0, -410), new Vector2(1120, 640));
            _body.horizontalOverflow = HorizontalWrapMode.Wrap;
            _body.verticalOverflow = VerticalWrapMode.Truncate;
            _body.resizeTextForBestFit = true;
            _body.resizeTextMinSize = 18;
            _body.resizeTextMaxSize = 30;
            _body.supportRichText = true;
            for (int i = 0; i < Rows; i++)
            {
                var b = Ui.Img("Lead" + i, _box, rounded, new Color(0.1f, 0.08f, 0.06f, 0.92f), sliced: true);
                Ui.Anchor(b, new Vector2(0.5f, 1f), new Vector2(0, -140 - i * 104), new Vector2(1120, 92));
                var l = Ui.Label("Label", b, font, "", 26, TextAnchor.MiddleLeft, Paper);
                Ui.Stretch((RectTransform)l.transform);
                ((RectTransform)l.transform).offsetMin = new Vector2(28, 0);
                ((RectTransform)l.transform).offsetMax = new Vector2(-20, 0);
                l.horizontalOverflow = HorizontalWrapMode.Wrap;
                l.supportRichText = true;
                int k = i;
                Ui.AddButton(b, () => OpenRow(k));
                _rows.Add((b, l, b.GetComponent<Image>()));
            }
            _back = Button("Back", "BACK", new Vector2(-280, 54), () => ShowList());
            _close = Button("Close", "CLOSE", new Vector2(280, 54), Close);
            _modal.gameObject.SetActive(false);
            _backHandler = () => { if (!IsOpen) return false; if (_lead >= 0) ShowList(); else Close(); return true; };
            BackStack.Push(_backHandler, 160);
        }

        private RectTransform Button(string name, string label, Vector2 pos, System.Action act)
        {
            var b = Ui.Img(name, _box, HudSprites.RoundedRect(96, 28), WardenHud.Amber, sliced: true);
            Ui.Anchor(b, new Vector2(0.5f, 0f), pos, new Vector2(320, 76));
            var l = Ui.Label("Label", b, font, label, 28, TextAnchor.MiddleCenter, Ink);
            Ui.Stretch((RectTransform)l.transform);
            Ui.AddButton(b, act);
            return b;
        }

        private void OnDestroy()
        {
            if (_backHandler != null) BackStack.Remove(_backHandler);
        }

        // ---------------------------------------------------------------- the frame (StoryHud calls it)

        /// <summary>Show the button in Today and the Deadline when the case has leads; refresh the open card when the story
        /// changed (<paramref name="signature"/>: the HUD's state hash).</summary>
        public void Tick(StoryMatch m, int signature, bool canShow)
        {
            bool show = canShow && m.Living && !m.Finished && m.Leads.Leads.Count > 0;
            if (_button.gameObject.activeSelf != show) _button.gameObject.SetActive(show);
            if (!show) { if (IsOpen) Close(); return; }
            int open = 0;
            for (int i = 0; i < m.Leads.Leads.Count; i++)
            {
                var s = m.LeadState(i);
                if (s != LeadStatus.Unknown && s != LeadStatus.Done && s != LeadStatus.Failed) open++;
            }
            if (open != _shownCount)
            {
                _shownCount = open;
                _buttonLabel.text = open > 0 ? "NOTEBOOK  " + open : "NOTEBOOK";
            }
            if (IsOpen && signature != _shownSig) { _shownSig = signature; Refresh(m); }
        }

        public void Toggle() { if (IsOpen) Close(); else Open(); }

        public void Open()
        {
            var m = stage.Match;
            if (m == null || !m.Living) return;
            _modal.gameObject.SetActive(true);
            ShowList();
        }

        public void Close()
        {
            if (_modal != null) _modal.gameObject.SetActive(false);
            _lead = -1;
        }

        /// <summary>Read one lead (by its index in the case's notebook).</summary>
        public void OpenLead(int lead)
        {
            var m = stage.Match;
            if (m == null || lead < 0 || lead >= m.Leads.Leads.Count) return;
            if (!IsOpen) _modal.gameObject.SetActive(true);
            _lead = lead;
            Refresh(m);
        }

        private void ShowList()
        {
            _lead = -1;
            var m = stage.Match;
            if (m != null) Refresh(m);
        }

        private void OpenRow(int row)
        {
            if (row < _order.Count) OpenLead(_order[row]);
        }

        // ---------------------------------------------------------------- text (only on open or a change)

        private void Refresh(StoryMatch m)
        {
            bool reading = _lead >= 0;
            _back.gameObject.SetActive(reading);
            if (reading) { ShowLead(m, _lead); foreach (var r in _rows) r.rect.gameObject.SetActive(false); return; }
            // the open leads, most urgent first; then the done; then the missed
            m.RankLeads(_ranked);
            _order.Clear();
            _order.AddRange(_ranked);
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i < m.Leads.Leads.Count; i++)
                    if (m.LeadState(i) == (pass == 0 ? LeadStatus.Done : LeadStatus.Failed)) _order.Add(i);
            int known = 0;
            for (int i = 0; i < m.Leads.Leads.Count; i++) if (m.LeadKnown(i)) known++;
            _head.text = known == 0 ? "NOTEBOOK  ·  NOTHING FROM TOMORROW" : "NOTEBOOK  ·  " + _ranked.Count + " OPEN  ·  WHAT TO DO NEXT AT THE TOP";
            _body.text = known == 0 ? "You brought nothing back from the scene. Talk to people; the porter knows everyone." : "";
            for (int i = 0; i < _rows.Count; i++)
            {
                bool on = i < _order.Count;
                var row = _rows[i];
                if (row.rect.gameObject.activeSelf != on) row.rect.gameObject.SetActive(on);
                if (!on) continue;
                int li = _order[i];
                var st = m.LeadState(li);
                var def = m.Leads.Leads[li];
                _sb.Clear();
                if (st == LeadStatus.Done) _sb.Append("DONE  ·  ").Append(def.Title.ToUpperInvariant());
                else if (st == LeadStatus.Failed) _sb.Append("MISSED  ·  ").Append(def.Title.ToUpperInvariant());
                else
                {
                    _sb.Append(i == 0 ? "<color=#E8B04A>" : "").Append(def.Title.ToUpperInvariant()).Append(i == 0 ? "</color>" : "");
                    var next = m.LeadNextLine(li);
                    if (next != null) _sb.Append("\n<size=22>").Append(next).Append("</size>");
                }
                row.label.text = _sb.ToString();
                row.label.color = st == LeadStatus.Done ? new Color(0.7f, 0.85f, 0.65f) : st == LeadStatus.Failed ? new Color(0.65f, 0.6f, 0.55f) : Paper;
            }
        }

        private void ShowLead(StoryMatch m, int li)
        {
            var def = m.Leads.Leads[li];
            var st = m.LeadState(li);
            _head.text = def.Title.ToUpperInvariant() + (st == LeadStatus.Done ? "  ·  DONE" : st == LeadStatus.Failed ? "  ·  MISSED" : "");
            _sb.Clear();
            // what the clues you have mean (only those: a note never says more than its clue showed)
            foreach (var n in def.Notes)
                if (m.Progress.Clues.Contains(n.Clue)) _sb.Append("·  ").Append(n.Text).Append('\n');
            _sb.Append("\n<b>What could change</b>\n").Append(def.Change).Append('\n');
            int first = m.Leads.First[li];
            _sb.Append("\n<b>Where and when</b>\n");
            for (int i = 0; i < def.Steps.Count; i++)
            {
                var ss = m.StepStatus(first + i);
                var step = m.Leads.Steps[first + i];
                if (ss == LeadStatus.Done) _sb.Append("<color=#3F6A36>Done: ").Append(step.Def.DoneText).Append("</color>\n");
                else if (ss == LeadStatus.Failed) _sb.Append("<color=#8C2418>Too late: ").Append(step.Def.FailedText).Append("</color>\n");
                else
                {
                    int wi = m.StepWindow(first + i);
                    _sb.Append(step.Def.Text);
                    if (wi >= 0) _sb.Append(" — ").Append(step.Windows[wi].Place).Append(", ").Append(LeadText.When(step.Windows[wi], m.Tick, m.Stage, m.Scenario));
                    if (wi >= 0 && wi + 1 < step.Windows.Length && step.Windows[wi + 1].Room == step.Windows[wi].Room)
                        _sb.Append(" (again ").Append(LeadText.When(step.Windows[wi + 1], m.Tick, m.Stage, m.Scenario)).Append(')');
                    _sb.Append('\n');
                }
            }
            bool people = false;
            foreach (var p in def.People)
            {
                if (p.IfClueAny.Count > 0)
                {
                    bool have = false;
                    foreach (var c in p.IfClueAny) if (m.Progress.Clues.Contains(c)) { have = true; break; }
                    if (!have) continue;
                }
                if (!people) { _sb.Append("\n<b>People</b>\n"); people = true; }
                string name = m.Scenario.HasPerson(p.Person) ? m.Person(p.Person).Def.Name : p.Person;
                _sb.Append(name).Append(p.Role == "help" ? " (may help): " : " (in the way): ").Append(p.Note).Append('\n');
            }
            _body.text = _sb.ToString();
        }
    }
}
